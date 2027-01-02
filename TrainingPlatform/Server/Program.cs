using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Dapper;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
// 仅允许本机访问，避免开发用 HTTP 端口暴露给网络。
builder.WebHost.ConfigureKestrel(k => {
    k.Listen(System.Net.IPAddress.Loopback, 5186);
    k.Limits.MaxRequestBodySize = 16384;
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("login", context =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter("local", _ => new()
        {
            PermitLimit = 20, Window = TimeSpan.FromMinutes(1)
        }));
});
var app = builder.Build();
var hasher = new PasswordHasher<string>();
var connection = Environment.GetEnvironmentVariable("PINGGE_DB")
    ?? throw new InvalidOperationException("请通过 TrainingPlatform/Start.ps1 启动本地服务。");
MySqlConnection OpenDb() => new(connection);
var dummy = hasher.HashPassword("", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

await using (var db = OpenDb())
{
    await db.ExecuteAsync(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory,"schema.sql")));
    await CourseStore.Initialize(db);
    await EnsureDemoAccounts(db, hasher);
}
Environment.SetEnvironmentVariable("PINGGE_INITIAL", null);
Environment.SetEnvironmentVariable("PINGGE_DB", null);

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Host.Host is not ("127.0.0.1" or "localhost"))
    {
        ctx.Response.StatusCode = 400;
        return;
    }
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    if (ctx.Request.Path.StartsWithSegments("/api"))
        ctx.Response.Headers.CacheControl = "no-store";
        // 仅逐步实训记录可能超过普通表单的 16 KB。
        if (ctx.Request.Path.Equals("/api/learning/attempts",StringComparison.OrdinalIgnoreCase)
            && ctx.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>() is { IsReadOnly:false } limit)
            limit.MaxRequestBodySize=2*1024*1024;
    try { await next(); }
    catch (MySqlException e) when (!ctx.Response.HasStarted)
    {
        app.Logger.LogWarning("数据库错误编号 {Code}",e.Number);
        ctx.Response.StatusCode = e.Number == 1062 ? 409 : 503;
        await ctx.Response.WriteAsJsonAsync(new {message = e.Number == 1062
            ? "员工编号或账号已存在。" : "数据库暂时不可用，请联系管理员。"});
    }
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();

app.MapGet("/api/health", async () =>
{
    await using var db = OpenDb();
    await db.ExecuteScalarAsync<int>("SELECT 1");
    return Results.Ok(new { status = "ok" });
});

app.MapPost("/api/login", async Task<IResult> (Login data) =>
{
    if (!AccountValid(data.Username) || !PasswordValid(data.Password))
        return InvalidLogin();
    await using var db = OpenDb();
    var row = await db.QuerySingleOrDefaultAsync<Account>("""
        SELECT id,username,name,role,password_hash AS PasswordHash,revision,
            position_code AS Position FROM users WHERE username=@Username AND role=@Role AND enabled=1
        """, new {data.Username, data.Role});
    var valid = hasher.VerifyHashedPassword(data.Username!, row?.PasswordHash ?? dummy, data.Password!);
    if (row == null || valid == PasswordVerificationResult.Failed || row.Role != data.Role)
        return InvalidLogin();
    var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    await db.ExecuteAsync("""
        DELETE FROM sessions WHERE expires_at <= UTC_TIMESTAMP();
        INSERT INTO sessions(token_hash,user_id,revision,expires_at)
        VALUES (@Hash,@Id,@Revision,UTC_TIMESTAMP()+INTERVAL 8 HOUR)
        """, new {Hash=Hash(token),row.Id,row.Revision});
    return Results.Ok(new {token,row.Id,row.Name,row.Role,row.Position,row.Username});
}).RequireRateLimiting("login");

var api = app.MapGroup("/api");
api.AddEndpointFilter(async (context,next) =>
{
    var ctx = context.HttpContext;
    string auth = ctx.Request.Headers.Authorization.ToString();
    if (auth.Length != 71 || !auth.StartsWith("Bearer ",StringComparison.Ordinal))
        return Results.Unauthorized();
    var hash = Hash(auth[7..]);
    await using var db = OpenDb();
    var user = await db.QuerySingleOrDefaultAsync<Account>("""
        SELECT u.id,u.name,u.username,u.role,u.position_code AS Position,u.revision
        FROM sessions s JOIN users u ON u.id=s.user_id
        WHERE token_hash=@hash AND u.enabled=1 AND u.revision=s.revision
        AND expires_at>UTC_TIMESTAMP()
        """,new {hash});
    if (user == null) return Results.Unauthorized();
    ctx.Items["account"]=user;
    ctx.Items["hash"]=hash;
    return await next(context);
});
api.MapGet("/me", (HttpContext c) => {
    var u=(Account)c.Items["account"]!;
    return new {u.Id,u.Username,u.Name,u.Role,u.Position};
});
api.MapPost("/logout", async (HttpContext c) =>
{
    await using var db=OpenDb();
    await db.ExecuteAsync("DELETE FROM sessions WHERE token_hash=@hash",new {hash=c.Items["hash"]});
    return Results.NoContent();
});

var employees = api.MapGroup("/employees");
employees.AddEndpointFilter(async (context, next) =>
{
    if (context.HttpContext.Items["account"] is not Account {Role: "admin"})
        return Results.StatusCode(403);
    return await next(context);
});
employees.MapGet("", async () =>
{
    await using var db=OpenDb();
    return await db.QueryAsync("""
        SELECT id,number,username,name,position_code AS position, enabled,
          DATE_FORMAT(hired,'%Y-%m-%d') AS hired,revision
        FROM users WHERE role='employee' ORDER BY id DESC
        """);
});
employees.MapPost("", (Employee e) => Save(e,null));
employees.MapPut("/{id:int:min(1)}", (int id,Employee e) => Save(e,id));

async Task<IResult> Save(Employee e,int? id)
{
    if (!AccountValid(e.Username) || !Regex.IsMatch(e.Number??"", @"\A[A-Za-z0-9_-]{1,24}\z")
        || string.IsNullOrWhiteSpace(e.Name) || e.Name.Length>40 || e.Name.Any(char.IsControl)
        || e.Hired is {Year: < 1000} || e.Position is not ("hall" or "kitchen" or "general") || e.Enabled == null)
        return Results.BadRequest(new {message="请检查工号、姓名、账号、岗位和状态。"});
    if ((id==null || !string.IsNullOrEmpty(e.Password)) && !PasswordValid(e.Password))
        return Results.BadRequest(new {message="密码需为 6 至 64 个字符，不能全为空白。"});
    var args = new {id,e.Username,e.Number,Name=e.Name.Trim(),e.Position,
        e.Enabled,e.Revision,Hired=e.Hired?.ToDateTime(TimeOnly.MinValue),
        Hash=string.IsNullOrEmpty(e.Password)? null:hasher.HashPassword(e.Username!,e.Password)};
    await using var db=OpenDb();
    if (id==null)
    {
        var created=await db.ExecuteScalarAsync<int>("""
            INSERT INTO users(number,username,name,password_hash,role,position_code,hired,enabled)
            VALUES (@Number,@Username,@Name,@Hash,'employee',@Position,@Hired,@Enabled);
            SELECT LAST_INSERT_ID()
            """,args);
        return Results.Created($"/api/employees/{created}",new {id=created});
    }
    // 以版本号防止两个管理员窗口相互覆盖。编辑后旧会话立即失效。
    var changed=await db.ExecuteAsync("""
        UPDATE users SET username=@Username,number=@Number,name=@Name,
          position_code=@Position,enabled=@Enabled,hired=@Hired,
          password_hash=COALESCE(@Hash,password_hash),revision=revision+1
        WHERE id=@id AND role='employee' AND revision=@Revision
        """,args);
    return changed==1 ? Results.NoContent() : Results.Conflict(new {message="记录已变更或不存在，请刷新后重试。"});
}

static bool AccountValid(string? name)=>Regex.IsMatch(name??"", @"\A[A-Za-z0-9_.-]{3,32}\z");
static bool PasswordValid(string? p)=>p is {Length:>=6 and <=64} && !string.IsNullOrWhiteSpace(p);

const string DemoUsername = "test";
const string DemoPassword = "123456";

async Task EnsureDemoAccounts(MySqlConnection db, PasswordHasher<string> hasher)
{
    var usernameIndex = await db.ExecuteScalarAsync<string?>("""
        SELECT INDEX_NAME FROM information_schema.statistics
        WHERE table_schema=DATABASE() AND table_name='users' AND column_name='username'
          AND non_unique=0 AND INDEX_NAME<>'uk_users_username_role'
        LIMIT 1
        """);
    try
    {
        if (!string.IsNullOrEmpty(usernameIndex))
            await db.ExecuteAsync($"ALTER TABLE users DROP INDEX `{usernameIndex}`");
        var pairIndex = await db.ExecuteScalarAsync<int>("""
            SELECT COUNT(*) FROM information_schema.statistics
            WHERE table_schema=DATABASE() AND table_name='users' AND index_name='uk_users_username_role'
            """);
        if (pairIndex == 0)
            await db.ExecuteAsync("ALTER TABLE users ADD UNIQUE KEY uk_users_username_role (username, role)");
    }
    catch (MySqlException e) when (e.Number is 1142 or 1227)
    {
        usernameIndex = await db.ExecuteScalarAsync<string?>("""
            SELECT INDEX_NAME FROM information_schema.statistics
            WHERE table_schema=DATABASE() AND table_name='users' AND column_name='username'
              AND non_unique=0 AND INDEX_NAME<>'uk_users_username_role'
            LIMIT 1
            """);
        var pairReady = await db.ExecuteScalarAsync<int>("""
            SELECT COUNT(*) FROM information_schema.statistics
            WHERE table_schema=DATABASE() AND table_name='users' AND index_name='uk_users_username_role'
            """);
        if (!string.IsNullOrEmpty(usernameIndex) || pairReady == 0)
            throw new InvalidOperationException("请通过 TrainingPlatform/Start.ps1 启动，以便完成本机账号表迁移。");
    }

    var hash = hasher.HashPassword(DemoUsername, DemoPassword);
    var admin = await db.QuerySingleOrDefaultAsync<Account>("""
        SELECT id,username,name,role,password_hash AS PasswordHash,revision,
            position_code AS Position FROM users WHERE role='admin' ORDER BY id LIMIT 1
        """);
    if (admin == null)
    {
        await db.ExecuteAsync("""
            INSERT INTO users(username,name,password_hash,role)
            VALUES (@DemoUsername,'门店管理员',@hash,'admin')
            """, new {DemoUsername, hash});
    }
    else if (admin.Username != DemoUsername
        || hasher.VerifyHashedPassword(admin.Username, admin.PasswordHash, DemoPassword) == PasswordVerificationResult.Failed)
    {
        await db.ExecuteAsync("""
            UPDATE users SET username=@DemoUsername, password_hash=@hash, revision=revision+1
            WHERE id=@Id AND role='admin'
            """, new {DemoUsername, hash, admin.Id});
        await db.ExecuteAsync("DELETE FROM sessions WHERE user_id=@Id", new {admin.Id});
    }

    var employee = await db.QuerySingleOrDefaultAsync<Account>("""
        SELECT id,username,name,role,password_hash AS PasswordHash,revision,
            position_code AS Position FROM users WHERE role='employee' AND username=@DemoUsername
        """, new {DemoUsername});
    if (employee == null)
    {
        var numberTaken = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM users WHERE number=@DemoUsername", new {DemoUsername});
        await db.ExecuteAsync("""
            INSERT INTO users(number,username,name,password_hash,role,position_code,enabled)
            VALUES (@Number,@DemoUsername,'演示员工',@hash,'employee','general',1)
            """, new {Number = numberTaken == 0 ? DemoUsername : "test01", DemoUsername, hash});
    }
    else if (!employee.Username.Equals(DemoUsername, StringComparison.Ordinal)
        || hasher.VerifyHashedPassword(employee.Username, employee.PasswordHash, DemoPassword) == PasswordVerificationResult.Failed)
    {
        await db.ExecuteAsync("""
            UPDATE users SET password_hash=@hash, enabled=1, revision=revision+1
            WHERE id=@Id AND role='employee'
            """, new {hash, employee.Id});
        await db.ExecuteAsync("DELETE FROM sessions WHERE user_id=@Id", new {employee.Id});
    }
    else
    {
        await db.ExecuteAsync("UPDATE users SET enabled=1 WHERE id=@Id AND enabled=0", new {employee.Id});
    }
}
static byte[] Hash(string token)=>SHA256.HashData(Encoding.UTF8.GetBytes(token));
static IResult InvalidLogin()=>Results.Json(new {message="账号、密码或登录身份不匹配，或账号已停用。"},statusCode:401);
Learning.Map(api, OpenDb);
StoreVideos.Map(api);
app.Run();

record Login(string? Username,string? Password,string? Role);
record Employee(string? Number,string? Username,string? Name,string? Position,DateOnly? Hired,
    string? Password,bool? Enabled,int Revision);
class Account
{
    public int Id {get;set;}
    public int Revision {get;set;}
    public string Name {get;set;}="";
    public string Username {get;set;}="";
    public string Role {get;set;}="";
    public string? Position {get;set;}
    public string PasswordHash {get;set;}="";
}
