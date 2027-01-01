using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;

// One local library shared with the Windows player. Only the server writes it.
static class StoreVideos
{
    const long MaxBytes = 256L * 1024 * 1024;
    static readonly string Root = Environment.GetEnvironmentVariable("PINGGE_VIDEO_ROOT")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PinggeTraining","Videos");
    static readonly string Index = Path.Combine(Root,"catalog.json");
    static readonly object Gate = new();
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    record Film(string Id, string Lesson, string Title, double Seconds, long Bytes,
        DateTimeOffset Added, bool Published=false, double Second=0, double Third=0);
    record Library(int Revision, Film[] Items);
    record Edit(int Revision, string Action, string? Title, double Second, double Third);
    static bool Admin(HttpContext c) => c.Items["account"] is Account { Role: "admin" };
    static IResult Invalid(string message) => Results.BadRequest(new { message });
    static IResult Stale() => Results.Conflict(new {message="视频库已改变，请刷新列表再操作。"});
    static string Video(string id) => Path.Combine(Root,Guid.ParseExact(id,"N").ToString("N")+".mp4");
    static Library Read() => !File.Exists(Index) ? new(0,[]) :
        JsonSerializer.Deserialize<Library>(File.ReadAllBytes(Index),Json) ?? throw new InvalidDataException();
    static IResult Save(int revision, Film[] items)
    {
        var temp=Index+".tmp";
        File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(new Library(revision+1,items),Json));
        File.Move(temp,Index,true);
        return Results.NoContent();
    }

    public static void Map(RouteGroupBuilder api)
    {
        var lessons=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Lessons.json")))
            .RootElement.GetProperty("lessons").EnumerateArray().Select(l=>new {
                id=l.GetProperty("id").GetString(), title=l.GetProperty("title").GetString(),
                film=l.TryGetProperty("film",out var flag) && flag.GetBoolean(),
                group=l.GetProperty("group").GetString(),
                steps=l.GetProperty("steps").EnumerateArray().Select(s=>s.GetProperty("label").GetString()).ToArray()
            }).ToArray();
        bool Active(Film f) => lessons.Any(l=>l.id==f.Lesson);
        var routes=api.MapGroup("/videos");
        routes.AddEndpointFilter(async (ctx,next)=>{
            if(!HttpMethods.IsGet(ctx.HttpContext.Request.Method) && !Admin(ctx.HttpContext))
                return Results.StatusCode(403);
            try {return await next(ctx);}
            catch (Exception e) when(e is IOException or JsonException or UnauthorizedAccessException)
            {
                return Results.Json(new { message="无法读写视频库。请关闭占用文件的播放器，检查本机存储后重试。" },statusCode:503);
            }
        });
        routes.MapGet("",(HttpContext c)=>{
            lock(Gate){
                var db=Read();
                var items=db.Items.Where(x=>Admin(c)||(x.Published && Active(x))).ToArray();
                return Results.Ok(new {lessons,db.Revision,items});
            }
        });
        routes.MapGet("/{id}",IResult (string id,HttpContext c)=>{
            lock(Gate){
                if (!Read().Items.Any(x=>x.Id==id && (Admin(c)||(x.Published && Active(x)))) || !File.Exists(Video(id)))
                    return Results.NotFound();
                var stream=new FileStream(Video(id),FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
                return Results.Stream(stream,"video/mp4",enableRangeProcessing:true);
            }
        });
        routes.MapPost("/{lesson}",async Task<IResult> (string lesson, int revision, HttpContext c)=>{
            // Keep the platform's 16 KiB default on all other routes.
            var limit=c.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if(limit is {IsReadOnly:false}) limit.MaxRequestBodySize=MaxBytes;
            var info=lessons.FirstOrDefault(l=>l.id==lesson);
            if (info?.film!=true) return Invalid("请从重点实拍课程中选择。");
            var request=c.Request;
            if (request.ContentLength is not long bytes || bytes is <=0 or >MaxBytes || request.ContentType!="video/mp4")
                return Invalid("请选择不超过 256 MB 的 MP4 文件。");
            var id=Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(Root);
            var path=Video(id);
            bool kept=false;
            try {
                double seconds;
                await using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,true)){
                    await request.Body.CopyToAsync(file,c.RequestAborted);
                    if (file.Length!=bytes || !Mp4Info.TryRead(file,out seconds))
                        return Invalid("无法识别视频。请导出完整的 H.264 MP4，声音选 AAC 或无声。");
                }
                lock(Gate){
                    var db=Read();
                    if (revision!=db.Revision) return Stale();
                    var draft=new Film(id,lesson,info.title!,seconds,bytes,DateTimeOffset.Now);
                    var response=Save(revision,[draft,..db.Items]);
                    kept=true;
                    return response;
                }
            } finally { if(!kept) File.Delete(path); }
        });
        routes.MapPut("/{id}",IResult (string id, Edit edit)=>{
            lock(Gate){
                var db=Read();
                if (edit.Revision!=db.Revision) return Stale();
                var item=db.Items.FirstOrDefault(x=>x.Id==id);
                if (item==null) return Results.NotFound();
                var items=db.Items;
                switch(edit.Action){
                    case "edit":
                        var title=edit.Title?.Trim();
                        if (string.IsNullOrEmpty(title) || title.Length>32 || title.Any(char.IsControl) ||
                            title.Contains('<') || title.Contains('>')) return Invalid("请填写 1 至 32 字的视频名称。");
                        if ((edit.Second!=0 || edit.Third!=0) &&
                            !(0<edit.Second && edit.Second<edit.Third && edit.Third<item.Seconds))
                            return Invalid("两个起始时间需按顺序落在片长内，或同时填零。");
                        items=items.Select(x=>x==item?x with {Title=title,Second=edit.Second,Third=edit.Third}:x).ToArray();
                        break;
                    case "publish":
                        if(!Active(item)) return Invalid("课程已停用，请保留为存档。");
                        if(!File.Exists(Video(id))) return Invalid("视频文件已丢失，请重新导入。");
                        items=items.Select(x=>x.Lesson==item.Lesson?x with {Published=x==item}:x).ToArray();
                        break;
                    case "hide":
                        items=items.Select(x=>x==item?x with {Published=false}:x).ToArray();
                        break;
                    case "delete":
                        if(item.Published) return Invalid("请先下架视频。");
                        var path=Video(id);
                        if(File.Exists(path)) File.Move(path,path+".removed",true);
                        try {Save(db.Revision,items.Where(x=>x!=item).ToArray());}
                        catch {
                            if(File.Exists(path+".removed")) File.Move(path+".removed",path);
                            throw;
                        }
                        File.Delete(path+".removed");
                        return Results.NoContent();
                    default: return Invalid("未知操作。");
                }
                return Save(db.Revision,items);
            }
        });
    }
}
