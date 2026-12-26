using System.Text.Json;
using System.Text.RegularExpressions;
using Dapper;
using MySqlConnector;

// 只读报表。岗位按当前员工资料归属，任务和学习记录各自使用独立的时间口径。
static class Analytics
{
    sealed class Person
    {
        public int Id {get;set;}
        public string Name {get;set;}="";
        public string Number {get;set;}="";
        public string Position {get;set;}="";
        public bool Enabled {get;set;}
    }
    sealed class Assigned
    {
        public int Owner {get;set;}
        public string Title {get;set;}="";
        public DateTime Due {get;set;}
        public bool Passed {get;set;}
    }
    sealed class Result
    {
        public int Id {get;set;}
        public int Owner {get;set;}
        public string Module {get;set;}="";
        public DateTime Finished {get;set;}
        public int? Score {get;set;}
        public bool Passed {get;set;}
        public int Seconds {get;set;}
        public int Errors {get;set;}
        public string Details {get;set;}="";
        public string? Paper {get;set;}
        public string? Answers {get;set;}
        public string Kind => Module switch {
            "IngredientKnowledge"=>"knowledge",
            _ when Module.StartsWith("Theory",StringComparison.Ordinal)=>"theory",
            _=>"practice"
        };
    }

    public static void Map(RouteGroupBuilder admin,Func<MySqlConnection> open,Dictionary<string,string> catalog)
    {
        admin.MapGet("/analytics", async Task<IResult> (DateOnly? from,DateOnly? to,string? position,
            int? employee,bool? includeDisabled) =>
        {
            if (from>to || from is {Year:<1000} || to is {Year:<1000} ||
                position is not (null or "hall" or "kitchen" or "general") || employee<=0)
                return Results.BadRequest(new {message="请检查统计日期、岗位或员工。"});
            var filter=new {start=from?.ToDateTime(TimeOnly.MinValue),end=to?.ToDateTime(new TimeOnly(23,59,59)),
                position,employee,all=includeDisabled==true};
            await using var db=open();
            await db.OpenAsync();
            await using var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
            const string scope="""
                u.role='employee' AND (@all OR u.enabled=1)
                AND (@position IS NULL OR u.position_code=@position)
                AND (@employee IS NULL OR u.id=@employee)
                """;
            var people=(await db.QueryAsync<Person>("""
                SELECT u.id,u.name,u.number,u.position_code AS Position,u.enabled FROM users u
                WHERE
                """ + " " + scope + " ORDER BY u.number,u.id",filter,tx)).ToArray();
            var tasks=(await db.QueryAsync<Assigned>("""
                SELECT t.user_id AS Owner,t.title,t.due,
                  EXISTS(SELECT 1 FROM attempts a WHERE a.assignment_id=t.id AND a.state='passed') AS Passed
                FROM assignments t JOIN users u ON u.id=t.user_id
                WHERE t.withdrawn IS NULL AND (@start IS NULL OR t.issued>=@start)
                  AND (@end IS NULL OR t.issued<=@end) AND
                """ + " " + scope + " ORDER BY t.due,t.id",filter,tx)).ToArray();
            var runs=(await db.QueryAsync<Result>("""
                SELECT a.id,a.user_id AS Owner,a.module,a.finished,a.score,(a.state='passed') AS Passed,
                  a.seconds,a.errors,a.details,r.paper,r.answers
                FROM attempts a JOIN users u ON u.id=a.user_id
                LEFT JOIN theory_runs r ON r.attempt_id=a.id AND a.errors>0
                WHERE a.state IN ('passed','failed') AND a.finished IS NOT NULL
                  AND (@start IS NULL OR a.finished>=@start) AND (@end IS NULL OR a.finished<=@end) AND
                """ + " " + scope + " ORDER BY a.finished,a.id",filter,tx)).ToArray();
            await tx.CommitAsync();
            return Results.Ok(Build(people,tasks,runs,catalog,employee!=null));
        });
    }

    static decimal? Round(decimal? value)=>value.HasValue
        ? Math.Round(value.Value,1,MidpointRounding.AwayFromZero) : null;

    static object Build(Person[] people,Assigned[] tasks,Result[] runs,Dictionary<string,string> catalog,bool single)
    {
        var today=DateTime.Today;
        var byPerson=tasks.ToLookup(t=>t.Owner);
        var results=runs.ToLookup(r=>r.Owner);
        bool Late(Assigned t)=>!t.Passed && t.Due<today;
        var profiles=people.Select(p=>{
            var work=byPerson[p.Id];
            var history=results[p.Id];
            // 先取每个模块最近一次有分数的结算，避免重复尝试改变某门课的权重。
            var latest=history.Where(r=>r.Score.HasValue && r.Kind!="knowledge")
                .GroupBy(r=>r.Module).Select(g=>g.Last()).ToArray();
            decimal? Average(string kind)=>latest.Where(r=>r.Kind==kind).Average(r=>(decimal?)r.Score);
            var theory=Average("theory");
            var practice=Average("practice");
            var next=work.FirstOrDefault(t=>!t.Passed);
            return new {
                p.Id,p.Name,p.Number,p.Position,p.Enabled,
                assigned=work.Count(),completed=work.Count(t=>t.Passed),overdue=work.Count(Late),
                upcoming=next?.Title, due=next?.Due.ToString("yyyy-MM-dd"),
                rounds=history.Count(),theory=Round(theory),practice=Round(practice),
                composite=Round((theory+practice)/2m),
                scores=latest.Select(r=>new {name=catalog.GetValueOrDefault(r.Module,r.Module),
                    date=r.Finished.ToString("yyyy-MM-dd HH:mm:ss"),r.Kind,r.Score,r.Passed})
            };
        }).ToArray();
        var byRole=profiles.GroupBy(p=>p.Position).Select(g=>new {
            position=g.Key,staff=g.Count(),assigned=g.Sum(p=>p.assigned),
            completed=g.Sum(p=>p.completed),overdue=g.Sum(p=>p.overdue)
        });
        var scored=runs.Where(r=>r.Score.HasValue && r.Kind!="knowledge").ToArray();
        var daily=scored.GroupBy(r=>r.Finished.Date).Select(g=>new {
            date=g.Key.ToString("yyyy-MM-dd"),
            theory=Round(g.Where(r=>r.Kind=="theory").Average(r=>(decimal?)r.Score)),
            practice=Round(g.Where(r=>r.Kind=="practice").Average(r=>(decimal?)r.Score))
        });
        var timeline=single ? scored.Select(r=>new {
            r.Id,date=r.Finished.ToString("yyyy-MM-dd HH:mm:ss"),name=catalog.GetValueOrDefault(r.Module,r.Module),
            r.Kind,r.Score,r.Passed
        }) : null;
        var errors=runs.Where(r=>r.Errors>0).SelectMany(r=>Problems(r).Select(text=>new {
            r.Owner,r.Module,r.Kind,text
        })).GroupBy(x=>(x.Module,x.Kind,x.text)).Select(g=>new {
            name=catalog.GetValueOrDefault(g.Key.Module,g.Key.Module),g.Key.Kind,g.Key.text,
            count=g.Count(),employees=g.Select(x=>x.Owner).Distinct().ToArray()
        }).OrderByDescending(x=>x.count).ThenBy(x=>x.name).ThenBy(x=>x.text).ToArray();

        return new {
            generated=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),profiles,byRole,daily,timeline,errors,
            summary=new {
                staff=people.Length,participants=profiles.Count(p=>p.rounds>0),
                assigned=tasks.Length,completed=tasks.Count(t=>t.Passed),overdue=tasks.Count(Late),
                rounds=runs.Length,passed=runs.Count(r=>r.Passed),seconds=runs.Sum(r=>(long)r.Seconds),
                scored=scored.Length,assessed=profiles.Count(p=>p.composite.HasValue),
                composite=Round(profiles.Average(p=>p.composite)),
                errors=runs.Sum(r=>(long)r.Errors),classified=errors.Sum(x=>x.count)
            }
        };
    }

    // 错题按当时的试卷快照归类，题序、选项顺序变化不影响题干统计。
    static IEnumerable<string> Problems(Result r)
    {
        if (r.Kind=="theory")
        {
            if (r.Paper==null || r.Answers==null) return [];
            var questions=JsonSerializer.Deserialize<Course>(r.Paper)!.Questions;
            var answers=JsonSerializer.Deserialize<int[]>(r.Answers)!;
            return questions.Zip(answers).Where(pair=>pair.First.Correct!=pair.Second)
                .Select(pair=>pair.First.Prompt).Take(r.Errors);
        }
        // 去掉每条提示前的时钟、可变桌号和票号。只有次数而没有提示的错误不推断原因。
        return r.Details.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)
            .Select(line=>Regex.Replace(line,@"^\[[\d.:,]+\]\s*","").Trim())
            .Select(line=>line.StartsWith("票号不符，请找 ",StringComparison.Ordinal) ? "票号不符，请核对票号与桌号" :
                line.StartsWith("这是 ",StringComparison.Ordinal) && line.Contains("桌，请送到") ? "送餐桌号不符，请核对目标桌号" :
                Regex.Replace(line,@"\d+\s*桌","指定桌"))
            .Where(line=>line.Length>0 && !line.EndsWith('…')).Take(r.Errors);
    }
}
