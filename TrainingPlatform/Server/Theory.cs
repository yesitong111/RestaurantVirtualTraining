using System.Text.Json;
using Dapper;
using MySqlConnector;

static class Theory
{
    public static async Task<object[]> Catalog(Func<MySqlConnection> open)
    {
        var courses = await CourseStore.Current(open);
        return courses.Select(c => (object)new {
            c.Module, c.Name, c.Goal, c.Pass, steps=c.Steps.Length, questions=c.Questions.Length
        }).ToArray();
    }

    record Begin(string? Module, int AssignmentId);
    record Change(string? Action, int Revision, int? Index, int? Choice);
    class Run
    {
        public int Id {get;set;}
        public int AssignmentId {get;set;}
        public int Revision {get;set;}
        public int StepCount {get;set;}
        public string Paper {get;set;}="";
        public string Answers {get;set;}="";
        public string State {get;set;}="";
        public int Score {get;set;}
    }

    static int Owner(HttpContext ctx) => ((Account)ctx.Items["account"]!).Id;
    static IResult Conflict(string message)=>Results.Conflict(new {message});

    public static void Map(RouteGroupBuilder mine,Func<MySqlConnection> open)
    {
        mine.MapPost("/theory", (HttpContext c,Begin b)=>Start(open,Owner(c),b));
        mine.MapGet("/theory/{id:int:min(1)}", (HttpContext c,int id)=>ReadOrChange(open,Owner(c),id,null));
        mine.MapPost("/theory/{id:int:min(1)}", (HttpContext c,int id,Change change)=>ReadOrChange(open,Owner(c),id,change));
    }

    static async Task<IResult> Start(Func<MySqlConnection> open,int owner,Begin b)
    {
        var course=(await CourseStore.Current(open)).FirstOrDefault(c=>c.Module==b.Module);
        if (course==null || b.AssignmentId<0) return Results.BadRequest();
        await using var db=open();
        await db.OpenAsync();
        await using var tx=await db.BeginTransactionAsync();
        // 同一员工并发打开同一任务时，共用一份尚未交卷的进度。
        await db.ExecuteScalarAsync<int>("SELECT id FROM users WHERE id=@owner FOR UPDATE",new {owner},tx);
        var args=new {owner,b.Module,b.AssignmentId};
        if (b.AssignmentId!=0 && await db.ExecuteScalarAsync<int?>("""
            SELECT id FROM assignments WHERE id=@AssignmentId AND user_id=@owner
            AND module=@Module AND withdrawn IS NULL FOR UPDATE
            """,args,tx)==null) return Conflict("任务已撤回或不可用，请刷新任务列表。");

        var id=await db.ExecuteScalarAsync<int?>("""
            SELECT id FROM attempts WHERE user_id=@owner AND module=@Module
            AND COALESCE(assignment_id,0)=@AssignmentId AND state='started' LIMIT 1 FOR UPDATE
            """,args,tx);
        if (id==null)
        {
            var paper=Courses.MakePaper(course);
            id=await db.ExecuteScalarAsync<int>("""
                INSERT INTO attempts(user_id,client_key,assignment_id,module,state,started,summary,details)
                VALUES (@owner,@key,NULLIF(@AssignmentId,0),@Module,'started',NOW(),@summary,'');
                SELECT LAST_INSERT_ID()
                """,new {owner,key=Guid.NewGuid().ToString("N"),b.AssignmentId,b.Module,
                    summary=$"操作示范 0/{paper.Steps.Length}"},tx);
            await db.ExecuteAsync("""
                INSERT INTO theory_runs(attempt_id,paper,answers,updated) VALUES (@id,@paper,@answers,NOW())
                """,new {id,paper=JsonSerializer.Serialize(paper),
                    answers=JsonSerializer.Serialize(Enumerable.Repeat(-1,paper.Questions.Length))},tx);
        }
        await tx.CommitAsync();
        return Results.Ok(new {id});
    }

    static async Task<IResult> ReadOrChange(Func<MySqlConnection> open,int owner,int id,Change? change)
    {
        await using var db=open();
        await db.OpenAsync();
        await using var tx=await db.BeginTransactionAsync();
        // 与撤回流程保持相同加锁顺序，先锁任务再锁作答记录。
        await db.ExecuteScalarAsync<int?>("""
            SELECT id FROM assignments WHERE id=(SELECT assignment_id FROM attempts
                WHERE id=@id AND user_id=@owner) FOR UPDATE
            """,new {id,owner},tx);
        var run=await db.QuerySingleOrDefaultAsync<Run>("""
            SELECT a.id,COALESCE(a.assignment_id,0) AssignmentId,a.state,COALESCE(a.score,-1) Score,
              r.paper,r.answers,r.step_count StepCount,r.revision
            FROM attempts a JOIN theory_runs r ON a.id=r.attempt_id
            WHERE a.id=@id AND a.user_id=@owner FOR UPDATE
            """,new {id,owner},tx);
        if (run==null) return Results.NotFound();
        if (run.State=="interrupted") return Conflict("任务已撤回，请返回任务列表。");
        var paper=JsonSerializer.Deserialize<Course>(run.Paper)!;
        var questions=paper.Questions;
        var answers=JsonSerializer.Deserialize<int[]>(run.Answers)!;
        if (run.State=="started")
        {
            if (change!=null)
            {
                if (change.Revision!=run.Revision) return Conflict("进度已更新，请重新打开课程。");
                bool ready=run.StepCount==paper.Steps.Length;
                switch (change.Action)
                {
                    case "advance" when !ready:
                        run.StepCount++;
                        break;
                    case "answer" when ready && change.Index is int index && change.Choice is int choice &&
                        index>=0 && index<questions.Length && choice>=0 && choice<questions[index].Options.Length:
                        answers[index]=choice;
                        break;
                    case "submit" when ready && answers.All(x=>x>=0):
                        break;
                    default: return Results.BadRequest(new {message="请按顺序完成示范并答完全部题目。"});
                }
                var count=answers.Count(x=>x>=0);
                string summary=$"操作示范 {run.StepCount}/{paper.Steps.Length} · 已答 {count}/{questions.Length}";
                string details="";
                int errors=0;
                if (change.Action=="submit")
                {
                    var mistakes=questions.Select((q,i)=>(q,i)).Where(x=>x.q.Correct!=answers[x.i]).ToList();
                    errors=mistakes.Count;
                    run.Score=(questions.Length-errors)*100/questions.Length;
                    run.State=run.Score>=paper.Pass?"passed":"failed";
                    summary+=$"\n答对 {count-errors} 题 · 得分 {run.Score} · 通过线 {paper.Pass} 分";
                    details=string.Join("\n\n",mistakes.Select(x=>
                        $"{x.i+1}. {x.q.Prompt}\n作答：{x.q.Options[answers[x.i]]}\n正解：{x.q.Options[x.q.Correct]}\n{x.q.Why}"));
                }
                run.Revision++;
                // 两次学习操作间最多计入五分钟，避免隔夜续学造成大量挂机时长。
                await db.ExecuteAsync("""
                    UPDATE attempts a JOIN theory_runs r ON a.id=r.attempt_id SET
                      a.seconds=a.seconds+GREATEST(0,LEAST(300,TIMESTAMPDIFF(SECOND,r.updated,NOW()))),
                      a.summary=@summary,a.details=@details,a.errors=@errors,a.state=@State,
                      a.score=NULLIF(@Score,-1),a.finished=IF(@State='started',NULL,NOW())
                    WHERE a.id=@id;
                    UPDATE theory_runs SET answers=@answers,step_count=@StepCount,
                      revision=@Revision,updated=NOW() WHERE attempt_id=@id
                    """,new {id,summary,details,errors,run.State,run.Score,run.StepCount,run.Revision,
                        answers=JsonSerializer.Serialize(answers)},tx);
            }
        }
        else if (change!=null && change.Action!="submit") return Conflict("本轮已交卷，请查看档案。");
        await tx.CommitAsync();
        bool graded=run.State!="started";
        return Results.Ok(new {
            id,run.Revision,run.AssignmentId,run.StepCount,run.State,run.Score,
            paper.Name,paper.Module,paper.Goal,paper.Pass,paper.Steps,answers,
            questions=questions.Select(q=>new {q.Prompt,q.Options, correct=graded?q.Correct:-1,why=graded?q.Why:""})
        });
    }
}
