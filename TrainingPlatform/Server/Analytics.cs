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
        public int Id {get;set;}
        public string Module {get;set;}="";
        public int Owner {get;set;}
        public string Title {get;set;}="";
        public DateTime Due {get;set;}
        public List<Settlement> History {get;}=[];
        public bool Passed => History.Any(r=>r.Passed);
    }
    sealed record Settlement(int Id,DateTime Finished,int? Score,bool Passed,int Errors,
        string? Note,DateTime? Reviewed,DateTime? ReviewDue);
    sealed class TaskRow
    {
        public int Id {get;set;}
        public int Owner {get;set;}
        public string Module {get;set;}="";
        public string Title {get;set;}="";
        public DateTime Due {get;set;}
        public int? Attempt {get;set;}
        public DateTime Finished {get;set;}
        public int? Score {get;set;}
        public bool Passed {get;set;}
        public int Errors {get;set;}
        public string? Note {get;set;}
        public DateTime? Reviewed {get;set;}
        public DateTime? ReviewDue {get;set;}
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

    public static void Map(RouteGroupBuilder admin,RouteGroupBuilder mine,Func<MySqlConnection> open,Dictionary<string,string> catalog)
    {
        admin.MapGet("/analytics", (DateOnly? from,DateOnly? to,string? position,int? employee,bool? includeDisabled)
            => Read(from,to,position,employee,includeDisabled));
        mine.MapGet("/evaluation", (HttpRequest request) =>
            Read(null,null,null,((Account)request.HttpContext.Items["account"]!).Id,false));

        async Task<IResult> Read(DateOnly? from,DateOnly? to,string? position,int? employee,bool? includeDisabled)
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
            // 任务按下发日期入选，保留跨期复训。每个任务只算一次，未交卷和中断不算首考。
            var rows=await db.QueryAsync<TaskRow>("""
                SELECT t.id,t.user_id AS Owner,t.module,t.title,t.due,
                  a.id AS Attempt,a.finished,a.score,(a.state='passed') AS Passed,a.errors,
                  c.note,c.reviewed,c.due AS ReviewDue
                FROM assignments t JOIN users u ON u.id=t.user_id
                LEFT JOIN attempts a ON a.assignment_id=t.id AND a.user_id=t.user_id
                  AND a.state IN ('passed','failed')
                LEFT JOIN coaching c ON c.attempt_id=a.id
                WHERE t.withdrawn IS NULL AND (@start IS NULL OR t.issued>=@start)
                  AND (@end IS NULL OR t.issued<=@end) AND
                """ + " " + scope + " ORDER BY t.due,t.id,a.finished,a.id",filter,tx);
            var tasks=rows.GroupBy(r=>r.Id).Select(g=>{
                var first=g.First();
                var task=new Assigned { Id=g.Key,Owner=first.Owner,Module=first.Module,Title=first.Title,Due=first.Due };
                foreach(var r in g)
                    if(r.Attempt is int id)
                        task.History.Add(new(id,r.Finished,r.Score,r.Passed,r.Errors,r.Note,r.Reviewed,r.ReviewDue));
                return task;
            }).ToArray();
            var runs=(await db.QueryAsync<Result>("""
                SELECT a.id,a.user_id AS Owner,a.module,a.finished,a.score,(a.state='passed') AS Passed,
                  a.seconds,a.errors,a.details,r.paper,r.answers
                FROM attempts a JOIN users u ON u.id=a.user_id
                LEFT JOIN theory_runs r ON r.attempt_id=a.id AND a.errors>0
                WHERE a.state IN ('passed','failed') AND a.finished IS NOT NULL
                  AND (@start IS NULL OR a.finished>=@start) AND (@end IS NULL OR a.finished<=@end) AND
                """ + " " + scope + " ORDER BY a.finished,a.id",filter,tx)).ToArray();
            await tx.CommitAsync();
            return Results.Ok(Build(people,tasks,runs,catalog,employee!=null,from,to));
        }
    }

    static decimal? Round(decimal? value)=>value.HasValue
        ? Math.Round(value.Value,1,MidpointRounding.AwayFromZero) : null;

    static object Build(Person[] people,Assigned[] tasks,Result[] runs,Dictionary<string,string> catalog,bool single,
        DateOnly? from,DateOnly? to)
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
            var skills=Evaluate(p.Position,history,catalog);
            return new {
                p.Id,p.Name,p.Number,p.Position,p.Enabled,
                skills,met=skills.Count(s=>s.Status=="已通过"),
                assigned=work.Count(),completed=work.Count(t=>t.Passed),overdue=work.Count(Late),
                upcoming=next?.Title, due=next?.Due.ToString("yyyy-MM-dd"),
                rounds=history.Count(),theory=Round(theory),practice=Round(practice),
                composite=Round((theory+practice)/2m),
                scores=latest.Select(r=>new {r.Module,name=catalog.GetValueOrDefault(r.Module,r.Module),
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
            from,to,progress=Progress(tasks,catalog,today),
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

    // 按岗位匹配课程及对应的专项实操。使用模块自己的通过判定，未计分的实操也可提供证据。
    sealed record Area(string Role,string Name,string[] Modules);
    static readonly Area[] Areas=[
        new("hall","接单与送餐",["TheoryService","CounterOrder","FrontService","DeliveryCheck","DeliveryIncident"]),
        new("hall","前厅清洁",["TheoryHall","CleanHall"]),
        new("kitchen","备汤与出品",["TheoryBroth","ChickenStock","BrothPrep","NoodleServing"]),
        new("kitchen","餐具回收与清洗",["TheoryWash","Dishwashing"]),
        new("kitchen","后厨清洁",["TheoryClose","CleanKitchen"])
    ];
    sealed record Evidence(string Module,string Name,bool? Passed,int? Score,string? Date);
    sealed record Skill(string Name,string Status,Evidence[] Items);

    static Skill[] Evaluate(string position,IEnumerable<Result> history,Dictionary<string,string> catalog)
    {
        var latest=history.GroupBy(r=>r.Module).ToDictionary(g=>g.Key,g=>g.Last());
        return Areas.Where(a=>position=="general" || a.Role==position).Select(a=>{
            var items=a.Modules.Select(m=>{
                var r=latest.GetValueOrDefault(m);
                return new Evidence(m,catalog[m],r?.Passed,r?.Score,r?.Finished.ToString("yyyy-MM-dd HH:mm:ss"));
            }).ToArray();
            var status=items.Any(i=>i.Passed==false)?"需复习":
                items.All(i=>i.Passed==true)?"已通过":"待补测";
            return new Skill(a.Name,status,items);
        }).ToArray();
    }

    static object Progress(Assigned[] tasks,Dictionary<string,string> catalog,DateTime today)
    {
        var items=tasks.Select(t=>{
            var h=t.History;
            var first=h.FirstOrDefault();
            // 通过后再练不抹掉首次达标结果。尚未通过时对比最近的结算。
            var end=h.FirstOrDefault(r=>r.Passed)??h.LastOrDefault();
            var retry=first?.Passed==false;
            var coached=h.Any(r=>r.Reviewed!=null);
            return new {
                t.Id,t.Owner,t.Title,module=catalog.GetValueOrDefault(t.Module,t.Module),
                due=t.Due.ToString("yyyy-MM-dd"),late=!t.Passed && t.Due<today,
                retry,coached,t.Passed,rounds=h.Count,
                first=first?.Score,final=end?.Score,
                change=retry && first!=end ? end?.Score-first?.Score : null,
                history=h.Select(r=>new {
                    r.Id,r.Score,r.Passed,r.Errors,date=r.Finished.ToString("yyyy-MM-dd HH:mm:ss"),
                    r.Note,reviewed=r.Reviewed?.ToString("yyyy-MM-dd HH:mm:ss"),
                    reviewDue=r.ReviewDue?.ToString("yyyy-MM-dd")
                })
            };
        }).ToArray();
        return new {
            items,settled=items.Count(i=>i.rounds>0),firstPass=items.Count(i=>i.Passed&&!i.retry),
            retry=items.Count(i=>i.retry),recovered=items.Count(i=>i.retry&&i.Passed),
            coached=items.Count(i=>i.coached),afterCoach=items.Count(i=>i.coached&&i.Passed),
            pairs=items.Count(i=>i.change.HasValue),change=Round(items.Average(i=>(decimal?)i.change))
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
