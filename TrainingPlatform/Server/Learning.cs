using Dapper;
using MySqlConnector;

static class Learning
{
    // 键与 Unity TrainingModuleId 对应。网页同样从此处读取模块目录。
    static readonly Dictionary<string,string> Modules = new()
    {
        ["IngredientKnowledge"]="食材与设备认知", ["ChickenStock"]="鸡汤熬制",
        ["BrothPrep"]="汤底调制", ["NoodleServing"]="米线煮制与装碗",
        ["CounterOrder"]="吧台点餐", ["FrontService"]="前厅服务",
        ["Dishwashing"]="餐具清洗", ["CleanHall"]="前厅打扫",
        ["CleanKitchen"]="后厨打扫", ["CloseStore"]="打烊综合联训",
        ["FullWorkflow"]="全流程联训", ["StationAssessment"]="岗位考核",
        ["DeliveryCheck"]="单项考核 · 核单送餐", ["DeliveryIncident"]="突发考核 · 错票处置"
    };

    record Issue(string? Title,string? Module,string? Instructions,DateOnly Due,int[]? Employees);
    record Launch(string Module,int AssignmentId);
    record Coaching(int AttemptId,string? Note,DateOnly Due);
    record Attempt(string? Key,int AssignmentId,string? Module,string? State,int Seconds,
        int Errors,int Score,string? Summary,string? Details,PracticeSnapshot[]? Traces=null);

    static Account Current(HttpContext context) => (Account)context.Items["account"]!;
    static IResult Invalid(string message) => Results.BadRequest(new {message});

    public static void Map(RouteGroupBuilder api,Func<MySqlConnection> open)
    {
        // 普通实操上报仍只接受原模块。理论考试单独由服务端判分。
        var catalog = new Dictionary<string,string>(Modules);
        foreach (var course in Courses.All) catalog.Add(course.Module, "理论 · "+course.Name);
        var admin=api.MapGroup("/training");
        admin.AddEndpointFilter(async (ctx,next) => Current(ctx.HttpContext).Role=="admin"
            ? await next(ctx) : Results.StatusCode(403));

        CourseStore.Map(admin,open);
        admin.MapGet("/assignments", async () => Results.Ok(new {
            modules=catalog, courses=await CourseStore.Current(open), items=await Tasks(open,null)
        }));
        admin.MapPost("/assignments", async Task<IResult>(HttpContext ctx,Issue request) =>
        {
            if (request.Employees is not {Length:>0 and <=500} || request.Module==null ||
                !catalog.ContainsKey(request.Module) || string.IsNullOrWhiteSpace(request.Title) ||
                request.Title.Length>60 || request.Title.Any(char.IsControl) ||
                request.Instructions?.Length>200 || request.Due<DateOnly.FromDateTime(DateTime.Today))
                return Invalid("请选择有效员工、模块和截止日期，标题限 60 字，说明限 200 字。");

            var ids=request.Employees.Distinct().Order().ToArray();
            await using var db=open();
            await db.OpenAsync();
            await using var tx=await db.BeginTransactionAsync();
            var valid=await db.QueryAsync<int>("""
                SELECT id FROM users WHERE id IN @ids AND role='employee' AND enabled=1 FOR UPDATE
                """,new {ids},tx);
            if (valid.Count()!=ids.Length) return Invalid("包含已停用或不存在的员工，请刷新后重新选择。");
            await db.ExecuteAsync("""
                INSERT INTO assignments(user_id,issued_by,module,title,instructions,due,issued)
                VALUES (@id,@issuer,@Module,@title,@note,@due,NOW())
                """,ids.Select(id=>new { id,issuer=Current(ctx).Id,request.Module,
                    title=request.Title.Trim(),note=request.Instructions?.Trim()??"",
                    due=request.Due.ToDateTime(TimeOnly.MinValue)}),tx);
            await tx.CommitAsync();
            return Results.Ok(new {count=ids.Length});
        });
        // 在原任务上安排复训，保留历史成绩和原截止日期。与结算共用任务行锁。
        admin.MapPost("/assignments/{id:int:min(1)}/coach", async Task<IResult>(HttpContext ctx,int id,Coaching input) =>
        {
            if (input.AttemptId<1 || string.IsNullOrWhiteSpace(input.Note) || input.Note.Length>160 ||
                input.Note.Any(char.IsControl) || input.Due<DateOnly.FromDateTime(DateTime.Today))
                return Invalid("请填写复训截止日期和 160 字以内的指导意见。");
            await using var db=open();
            await db.OpenAsync();
            await using var tx=await db.BeginTransactionAsync();
            var args=new {id,input.AttemptId,note=input.Note.Trim(),reviewer=Current(ctx).Id,
                due=input.Due.ToDateTime(TimeOnly.MinValue)};
            var available=await db.QuerySingleOrDefaultAsync<int?>("""
                SELECT t.id FROM assignments t JOIN users u ON t.user_id=u.id
                WHERE t.id=@id AND t.withdrawn IS NULL AND u.enabled=1 FOR UPDATE
                """,args,tx);
            if (available==null) return Results.Conflict(new {message="员工已停用或任务不可用。"});
            var count=await db.ExecuteAsync("""
                INSERT INTO coaching(attempt_id,reviewed_by,note,previous_due,due,reviewed)
                SELECT a.id,@reviewer,@note,t.due,@due,NOW()
                FROM attempts a JOIN assignments t ON a.assignment_id=t.id
                LEFT JOIN coaching c ON c.attempt_id=a.id
                WHERE t.id=@id AND a.id=@AttemptId AND a.state='failed' AND c.attempt_id IS NULL
                  AND NOT EXISTS (SELECT 1 FROM attempts b WHERE b.assignment_id=t.id
                                  AND (b.id>a.id OR b.state IN ('passed','started')))
                """,args,tx);
            if (count!=1) return Results.Conflict(new {message="记录已更新或已安排过复训，请刷新后查看。"});
            await db.ExecuteAsync("UPDATE assignments SET due=@due WHERE id=@id",args,tx);
            await tx.CommitAsync();
            return Results.NoContent();
        });
        admin.MapPost("/assignments/{id:int:min(1)}/withdraw", async Task<IResult>(int id) =>
        {
            await using var db=open();
            await db.OpenAsync();
            await using var tx=await db.BeginTransactionAsync();
            var changed=await db.ExecuteAsync("""
                UPDATE assignments SET withdrawn=NOW() WHERE id=@id AND withdrawn IS NULL
                AND NOT EXISTS (SELECT 1 FROM attempts WHERE assignment_id=@id AND state='passed')
                """,new {id},tx);
            if (changed!=1) return Results.Conflict(new {message="任务已通过、已撤回或不存在。"});
            await db.ExecuteAsync("""
                UPDATE attempts a JOIN theory_runs r ON r.attempt_id=a.id
                SET a.state='interrupted',a.finished=NOW(),a.summary=CONCAT(a.summary,' · 任务已撤回')
                WHERE a.assignment_id=@id AND a.state='started'
                """,new {id},tx);
            await tx.CommitAsync();
            return Results.NoContent();
        });
        admin.MapGet("/employees/{id:int:min(1)}", async (int id)=> Results.Ok(new {
            assignments=await Tasks(open,id), records=await Records(open,id)
        }));

        var mine=api.MapGroup("/learning");
        mine.AddEndpointFilter(async (ctx,next) => Current(ctx.HttpContext).Role=="employee"
            ? await next(ctx) : Results.StatusCode(403));
        admin.MapGet("/records/{id:int:min(1)}/trace", (int id)=>PracticeSnapshot.Read(open,id,null));
        mine.MapGet("/records/{id:int:min(1)}/trace", (int id,HttpContext c)=>PracticeSnapshot.Read(open,id,Current(c).Id));
        Analytics.Map(admin,mine,open,catalog);
        // 同机网页和 Unity 不交换登录凭据。短期选择仅用于定位模块，接收时按本人实时任务复核。
        var launches = new System.Collections.Concurrent.ConcurrentDictionary<int,(Launch item,DateTime expires,int revision)>();
        mine.MapPost("/launch", async Task<IResult> (HttpContext c, Launch item) =>
        {
            var user=Current(c);
            if (item.AssignmentId==0 && item.Module=="") {
                launches.TryRemove(user.Id,out _);
                return Results.NoContent();
            }
            if (item.Module==null || !Modules.ContainsKey(item.Module) || item.AssignmentId<0)
                return Invalid("请选择有效的三维实训模块。");
            if (item.AssignmentId>0)
            {
                await using var db=open();
                if (await db.ExecuteScalarAsync<int>("""
                    SELECT COUNT(*) FROM assignments WHERE id=@AssignmentId AND user_id=@Id
                      AND module=@Module AND withdrawn IS NULL
                    """,new {item.AssignmentId,user.Id,item.Module})!=1)
                    return Results.Conflict(new {message="任务已撤回或不可用，请刷新列表。"});
            }
            launches[user.Id]=(item,DateTime.UtcNow.AddMinutes(15),user.Revision);
            return Results.NoContent();
        });
        mine.MapGet("/assignments", async (HttpContext c) =>
        {
            var user=Current(c);
            var items=await Tasks(open,user.Id);
            Launch? launch=null;
            if (launches.TryGetValue(user.Id,out var selected) && selected.expires>DateTime.UtcNow &&
                selected.revision==user.Revision && (selected.item.AssignmentId==0 ||
                items.Any(t=>t.id==selected.item.AssignmentId && t.module==selected.item.Module && t.state!="withdrawn")))
                launch=selected.item;
            return Results.Ok(new {items,courses=await Theory.Catalog(open),modules=Modules,launch});
        });
        mine.MapGet("/records", async (HttpRequest request) =>
            Results.Ok(new {items=await Records(open,Current(request.HttpContext).Id),courses=await Theory.Catalog(open)}));
        Theory.Map(mine,open);
        mine.MapPost("/attempts", (HttpContext c,Attempt a)=> Save(open,Current(c).Id,a));
    }

    static async Task<IEnumerable<dynamic>> Tasks(Func<MySqlConnection> open,int? owner)
    {
        await using var db=open();
        return await db.QueryAsync("""
            SELECT t.id,t.user_id AS userId,u.name,u.number,t.module,t.title,t.instructions,
              DATE_FORMAT(t.due,'%Y-%m-%d') AS due, DATE_FORMAT(t.issued,'%Y-%m-%d %H:%i') AS issued,
              IF(t.due<CURDATE() AND t.withdrawn IS NULL AND p.passed IS NULL,1,0) AS overdue,
              COALESCE(p.total,0) AS attempts,COALESCE(a.id,0) AS latestAttempt,
              COALESCE(c.note,'') AS feedback,
              CASE WHEN t.withdrawn IS NOT NULL THEN 'withdrawn'
                   WHEN p.passed IS NOT NULL THEN 'passed'
                   ELSE COALESCE(a.state,'pending') END AS state
            FROM assignments t JOIN users u ON u.id=t.user_id
            LEFT JOIN (SELECT assignment_id,MAX(id) AS latest,COUNT(*) AS total,
                        MAX(CASE WHEN state='passed' THEN id END) AS passed
                       FROM attempts WHERE assignment_id IS NOT NULL
                       AND (@owner IS NULL OR user_id=@owner) GROUP BY assignment_id) p ON p.assignment_id=t.id
            LEFT JOIN attempts a ON a.id=p.latest
            LEFT JOIN coaching c ON c.attempt_id=(SELECT MAX(r.id) FROM attempts r
                JOIN coaching h ON r.id=h.attempt_id WHERE r.assignment_id=t.id)
            WHERE (@owner IS NULL OR t.user_id=@owner)
            ORDER BY t.withdrawn IS NOT NULL,p.passed IS NOT NULL,t.due,t.id DESC
            """,new {owner});
    }

    static async Task<IEnumerable<dynamic>> Records(Func<MySqlConnection> open,int owner)
    {
        await using var db=open();
        return await db.QueryAsync("""
            SELECT a.id,a.module,COALESCE(a.assignment_id,0) AS assignmentId,COALESCE(t.title,'自主学习') AS title,
              DATE_FORMAT(a.started,'%Y-%m-%d %H:%i:%s') AS started,
              DATE_FORMAT(a.finished,'%Y-%m-%d %H:%i:%s') AS finished,
              a.seconds,a.errors,COALESCE(a.score,-1) AS score,a.state,a.summary,a.details,
              EXISTS(SELECT 1 FROM practice_traces p WHERE p.attempt_id=a.id) AS traced,
              COALESCE(c.note,'') AS feedback,DATE_FORMAT(c.due,'%Y-%m-%d') AS reviewDue,
              DATE_FORMAT(c.reviewed,'%Y-%m-%d %H:%i') AS reviewed
            FROM attempts a LEFT JOIN assignments t ON t.id=a.assignment_id
            LEFT JOIN coaching c ON c.attempt_id=a.id
            WHERE a.user_id=@owner ORDER BY a.id DESC
            """,new {owner});
    }

    static async Task<IResult> Save(Func<MySqlConnection> open,int owner,Attempt a)
    {
        if (!Guid.TryParseExact(a.Key,"N",out _) || a.Module==null || !Modules.ContainsKey(a.Module) ||
            a.AssignmentId<0 || a.State is not ("started" or "passed" or "failed" or "interrupted") ||
            a.Seconds is <0 or >604800 || a.Errors<0 || a.Score is <-1 or >100 ||
            a.Summary?.Length>1600 || a.Details?.Length>1200)
            return Invalid("学习记录格式错误。");
        var trace=a.Traces?.FirstOrDefault();
        if (a.Traces is {Length:>0} && (a.Traces.Length!=1 || trace==null ||
            !trace.Valid(a.Module,a.State,a.Score,a.Errors,a.Seconds)))
            return Invalid("操作过程与成绩不一致。");

        await using var db=open();
        await db.OpenAsync();
        await using var tx=await db.BeginTransactionAsync();
        var args=new {owner,a.Key,a.Module,a.AssignmentId,a.State,a.Seconds,a.Errors,
            score=a.State is "passed" or "failed" ? a.Score : -1,
            summary=a.Summary??"", details=a.Details??""};
        if (a.AssignmentId!=0)
        {
            var task=await db.QuerySingleOrDefaultAsync<int?>("""
                SELECT id FROM assignments WHERE id=@AssignmentId AND user_id=@owner
                AND module=@Module AND withdrawn IS NULL FOR UPDATE
                """,args,tx);
            if (task==null) return Results.Conflict(new {message="任务不可用，请刷新列表。"});
        }
        // 同一轮使用固定键。允许先收到结算，晚到的开始通知和重复结算均不覆盖终态。
        await db.ExecuteAsync("""
            INSERT INTO attempts(user_id,client_key,assignment_id,module,state,started,summary,details)
            VALUES (@owner,@Key,NULLIF(@AssignmentId,0),@Module,'started',NOW(),'','')
            ON DUPLICATE KEY UPDATE id=id
            """,args,tx);
        var match=await db.ExecuteScalarAsync<int>("""
            SELECT COUNT(*) FROM attempts WHERE user_id=@owner AND client_key=@Key
            AND module=@Module AND COALESCE(assignment_id,0)=@AssignmentId
            """,args,tx);
        if (match==0) return Results.Conflict();
        if (a.State!="started")
        {
            var updated=await db.ExecuteAsync("""
                UPDATE attempts SET state=@State,finished=NOW(),seconds=@Seconds,errors=@Errors,
                    score=NULLIF(@score,-1),summary=@summary,details=@details
                WHERE user_id=@owner AND client_key=@Key AND state='started'
                """,args,tx);
            if (updated==1 && trace!=null)
                await db.ExecuteAsync("""
                    INSERT INTO practice_traces(attempt_id,rule_version,snapshot)
                    SELECT id,@Rule,@Snapshot FROM attempts WHERE user_id=@owner AND client_key=@Key
                    """,new {owner,a.Key,trace.Rule,Snapshot=trace.Serialize()},tx);
        }
        await tx.CommitAsync();
        return Results.NoContent();
    }
}
