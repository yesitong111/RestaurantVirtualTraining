using System.Text.Json;
using Dapper;
using MySqlConnector;

sealed record PracticeEntry(int Ms,string Code,string Text,string Expected,string Lesson,int Chapter,bool Error,int ResolvedBy);

sealed record PracticeSnapshot(string Mode,string Rule,string Criteria,int Score,int ExamMs,
    string[] Labels,float[] Earned,float[] Possible,PracticeEntry[] Events,
    string? Blocked=null,float Threshold=0,float RawScore=0)
{
    public string Serialize()=>JsonSerializer.Serialize(this,JsonSerializerOptions.Web);

    public static async Task<IResult> Read(Func<MySqlConnection> open,int id,int? owner)
    {
        await using var db=open();
        var json=await db.QuerySingleOrDefaultAsync<string>("""
            SELECT p.snapshot FROM practice_traces p JOIN attempts a ON a.id=p.attempt_id
            WHERE a.id=@id AND (@owner IS NULL OR a.user_id=@owner)
            """,new {id,owner});
        return json==null ? Results.NotFound() : Results.Text(json,"application/json");
    }

    public bool Valid(string module,string state,int points,int errors,int seconds)
    {
        if (state=="started" || Score!=points || Blocked?.Length>256 || Mode is not ("岗位练习" or "岗位考核")
            || Rule is not ("delivery-v1" or "clean-v1" or "station-v1" or "practice-v1")
            || Criteria is not {Length:>0 and <=512} || Events==null || Labels==null ||
            Earned==null || Possible==null || Labels.Length>8 ||
            Labels.Length!=Earned.Length || Earned.Length!=Possible.Length) return false;
        if (Labels.Any(x=>x is not {Length:>0 and <=24}) ||
            Possible.Concat(Earned).Any(x=>!float.IsFinite(x) || x<0 || x>100)) return false;
        int elapsed=0;
        for (int i=0;i<Events.Length;i++)
        {
            var e=Events[i];
            if (e==null || e.Ms<elapsed || e.Ms>604800000 || e.Code is not {Length:>0 and <=80}
                || e.Text is not {Length:>0 and <=512} || e.Expected is not {Length:<=512}
                || e.Error==string.IsNullOrWhiteSpace(e.Expected) || e.Chapter is <0 or >2
                || e.Lesson is not ("" or "Stock" or "Order" or "Wash" or "Sort" or "Basket" or "Wipe" or "Serve"))
                return false;
            elapsed=e.Ms;
            if (e.ResolvedBy!=0 && (!e.Error || e.ResolvedBy<=i+1 || e.ResolvedBy>Events.Length
                || Events[e.ResolvedBy-1] is not {Error:false} fix || fix.Code!=e.Code)) return false;
        }
        if (state=="interrupted") return Score==-1 && Labels.Length==0;
        if (module is "DeliveryCheck" or "DeliveryIncident")
            return ValidDelivery(module=="DeliveryIncident",state,errors,seconds);
        if (module is "CleanHall" or "CleanKitchen" or "CloseStore")
            return Rule=="clean-v1" && Score==Math.Max(0,100-5L*errors) && (state=="passed")== (Score>=80)
                && Earned.SequenceEqual(new float[]{Score}) && Possible.SequenceEqual(new float[]{100});
        if (Score<0) return Rule=="practice-v1" && Labels.Length==0;
        if (module is not ("StationAssessment" or "FullWorkflow") || Rule!="station-v1" || Labels.Length!=5)
            return false;
        for(int i=0;i<Labels.Length;i++)
            if (Earned[i]>Possible[i])
                return false;
        return Math.Abs(Possible.Sum()-100)<0.001 && Math.Abs(Earned.Sum()-RawScore)<0.001 &&
            Threshold is >=0 and <=100 && MathF.Round(RawScore)==Score &&
            (state=="passed")== (RawScore>=Threshold && string.IsNullOrEmpty(Blocked));
    }

    // 按已完成的核单、退回、配餐和交付顺序复算。备餐不计入限时。
    bool ValidDelivery(bool incident,string state,int errors,int seconds)
    {
        int limit=incident?180000:120000;
        if (Rule!="delivery-v1" || ExamMs<0 || ExamMs>limit || ExamMs/1000!=seconds ||
            Events.Count(x=>x.Error)!=errors || !Possible.SequenceEqual(new float[]{50,35,15})) return false;
        string[] path=incident
            ? ["ticket","check","ticket","check","cutlery","spoon","pickup","deliver"]
            : ["ticket","check","cutlery","spoon","pickup","deliver"];
        int steps=0;
        bool running=false;
        foreach(var e in Events)
        {
            if (e.Error) continue;
            if (!running) { running=e.Code=="exam.start"; continue; }
            if (steps==path.Length || path[steps++]!=e.Code) return false;
        }
        bool delivered=steps==path.Length;
        if (!running || (!delivered && ExamMs!=limit)) return false;
        float progress=(float)steps/path.Length;
        float[] expected=[MathF.Round(50*progress),Math.Max(0,MathF.Round(35*progress)-10*errors),
            delivered?MathF.Round(15*Math.Clamp(2-2f*ExamMs/limit,0,1)):0];
        return Earned.SequenceEqual(expected) && Score==expected.Sum() && (state=="passed")== (delivered && Score>=80);
    }
}
