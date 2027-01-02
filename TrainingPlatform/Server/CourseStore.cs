using System.Text.Json;
using Dapper;
using MySqlConnector;

static class CourseStore
{
    // Existing installations keep their published versions and all historical papers.
    public static async Task Initialize(MySqlConnection db)
    {
        foreach (var course in Courses.All)
        {
            await db.ExecuteAsync("""
                INSERT INTO course_versions(module, revision, content)
                VALUES (@Module, 1, @content)
                ON DUPLICATE KEY UPDATE module=module
                """, new { course.Module, content=JsonSerializer.Serialize(course) });
        }
    }

    public static async Task<Course[]> Current(Func<MySqlConnection> open)
    {
        await using var db = open();
        var rows = await db.QueryAsync<string>("""
            SELECT v.content FROM course_versions v
            JOIN (SELECT module, MAX(revision) revision FROM course_versions GROUP BY module) latest
            ON latest.module=v.module AND latest.revision=v.revision
            """);
        var courses = rows.Select(row => JsonSerializer.Deserialize<Course>(row)!).ToDictionary(c => c.Module);
        return Courses.All.Select(c => courses[c.Module]).ToArray();
    }

    public sealed record Edit(int Revision, int Pass, QuizItem[]? Questions);

    public static void Map(RouteGroupBuilder admin, Func<MySqlConnection> open)
    {
        admin.MapPut("/courses/{module}", async Task<IResult> (string module, Edit edit, HttpContext ctx) =>
        {
            var course = (await Current(open)).FirstOrDefault(c => c.Module == module);
            if (course == null) return Results.NotFound();
            if (edit.Revision != course.Revision)
                return Results.Conflict(new { message="课程已更新，请刷新后重新编辑。" });
            if (edit.Pass is <20 or >100 || edit.Pass % 20 != 0 ||
                edit.Questions == null || edit.Questions.Length != course.Questions.Length ||
                edit.Questions.Any(q => !Valid(q)) ||
                edit.Questions.Select(q => q.Prompt.Trim()).Distinct().Count() != edit.Questions.Length)
                return Results.BadRequest(new { message="请检查通过线、重复题目、选项和解析。" });

            var updated = course with {
                Revision = course.Revision + 1,
                Pass = edit.Pass,
                Questions = edit.Questions.Select(q => q with {
                    Prompt=q.Prompt.Trim(), Options=q.Options.Select(o => o.Trim()).ToArray(), Why=q.Why.Trim()
                }).ToArray()
            };
            await using var db = open();
            try
            {
                await db.ExecuteAsync("""
                    INSERT INTO course_versions(module, revision, content, published_by)
                    VALUES (@Module, @Revision, @content, @author)
                    """, new { updated.Module, updated.Revision, content=JsonSerializer.Serialize(updated),
                        author=((Account)ctx.Items["account"]!).Id });
            }
            catch (MySqlException e) when (e.Number == 1062)
            {
                return Results.Conflict(new { message="另一位管理员已发布，请刷新后重新编辑。" });
            }
            return Results.Ok(updated);
        });
    }

    static bool Valid(QuizItem? q)
    {
        static bool Text(string? value, int max) =>
            !string.IsNullOrWhiteSpace(value) && value.Length <= max && !value.Any(char.IsControl);
        return q != null && Text(q.Prompt, 60) && Text(q.Why, 90) &&
            q.Correct is >=0 and <3 && q.Options is { Length:3 } &&
            q.Options.All(o => Text(o, 32)) && q.Options.Select(o => o.Trim()).Distinct().Count() == 3;
    }
}
