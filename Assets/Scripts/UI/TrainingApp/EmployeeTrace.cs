#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed partial class EmployeeLogin
    {
        int traceEscapeFrame=-1;
        RectTransform review;
        ProcedurePlayer reviewer;

        void BindTracePanel(TrainingAppFlowController flow)
        {
            flow.OnReviewEscape+=()=>{
                if (this && review && (!reviewer || !reviewer.gameObject.activeSelf))
                {
                    traceEscapeFrame=Time.frameCount;
                    CloseTrace();
                }
            };
            var root=transform.parent;
            var result=root.Find("Panel_Result/ResultCard");
            var pause=root.Find("Panel_Pause/PauseCard");
            if (result)
            {
                var button=MakeButton(result,"ReviewResult","操作回溯",0,0,200,Pale,Green,()=>ShowTrace(flow.Trace));
                TrainingView.Place(button.transform,1136,36,208,64);
            }
            if (pause)
            {
                var button=MakeButton(pause,"ReviewPractice","回看操作",0,0,200,Pale,Green,()=>ShowTrace(flow.Trace));
                TrainingView.Place(button.transform,310,44,230,64);
                flow.OnScreenChanged+=screen=>{
                    if (screen==TrainingUiScreen.Pause && button)
                        button.gameObject.SetActive(flow.CurrentMode==TrainingSessionMode.GuidedTraining);
                };
            }
        }

        async void FetchTrace(LearningRow row)
        {
            int current=++version;
            notice.text="正在读取操作记录…";
            using var req=new HttpRequestMessage(HttpMethod.Get,$"learning/records/{row.id}/trace");
            req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",account.token);
            try
            {
                using var res=await Client.SendAsync(req);
                res.EnsureSuccessStatusCode();
                string json=await res.Content.ReadAsStringAsync();
                if (!this || version!=current) return;
                notice.text=ModuleName(row)+"   ·   "+StateText(row.state);
                ShowTrace(JsonUtility.FromJson<PracticeTrace>(json));
            }
            catch (Exception e) when (e is TaskCanceledException or HttpRequestException or ArgumentException)
            {
                if (this && current==version) notice.text="读取失败，请刷新学习档案后重试。";
            }
        }

        void CloseTrace()
        {
            if (!review) return;
            if (reviewer && reviewer.transform.parent==review) reviewer.Close();
            review.gameObject.SetActive(false);
            Destroy(review.gameObject);
            review=null;
            learningFlow.Reviewing=false;
        }

        void ShowTrace(PracticeTrace trace,bool errorsOnly=false,int pageIndex=0)
        {
            if (trace==null) return;
            CloseTrace();
            learningFlow.Reviewing=true;
            reviewer=GetComponentInChildren<ProcedurePlayer>(true);
            review=Box(transform.parent,"TracePanel",0,0,0,0,new Color32(13,45,38,248));
            review.anchorMin=Vector2.zero;
            review.anchorMax=Vector2.one;
            var card=Box(review,"TraceSheet",245,0,1140,808,Color.white);
            var score=Box(review,"Scores",-590,0,470,808,Color.white);
            var grade=Box(score,"Summary",0,246,470,316,Green);
            Label(grade,trace.mode,0,92,390,54,27,Color.white);
            Label(grade,trace.score<0?"未计分":trace.score+" 分",0,0,400,110,70,Color.white);
            Label(grade,$"共 {trace.events.Count} 条记录    ·    {trace.events.Count(e=>e.error)} 次失误",0,-96,414,56,21,Pale);
            for(int j=0;j<Mathf.Min(4,trace.labels.Length);j++)
            {
                int y=26-j*103;
                Label(score,$"{trace.labels[j]}      {trace.earned[j]:0.#} / {trace.possible[j]:0.#}",0,y,412,62,24,Green);
                var bar=Box(score,"Track",0,y-40,376,10,Pale);
                float part=trace.possible[j]>0?Mathf.Clamp01((float)trace.earned[j]/(float)trace.possible[j]):0;
                Box(bar,"Value",Mathf.RoundToInt((part-1)*188),0,Mathf.RoundToInt(376*part),10,part<1?TrainingView.Amber:Green);
            }
            var items=trace.events.Select((e,i)=>(e,i)).Where(pair=>!errorsOnly || pair.e.error).ToArray();
            int mistakes=trace.events.Count(e=>e.error);
            int pages=Math.Max(1,(items.Length+3)/4);
            int first=pageIndex*4;
            void Line(Transform parent,string text,int x,int y,int width,int height,int size,Color color)
            {
                Label(parent,text,x,y,width,height,size,color).alignment=TextAlignmentOptions.MidlineLeft;
            }
            Line(card,$"{trace.mode}    /    操作回溯     ·     {mistakes} 次失误",-126,343,796,58,28,Green);
            MakeButton(card,"FilterTrace",errorsOnly?"查看全部":"只看失误",416,343,204,Pale,Green,()=>ShowTrace(trace,!errorsOnly));
            string scores=trace.score<0 ? "" : $"总分 {trace.score}     "+string.Join("    ",trace.labels.Select((s,i)=>
                $"{s} {trace.earned[i]:0.#}/{trace.possible[i]:0.#}"))+"\n";
            string reason=string.IsNullOrEmpty(trace.blocked)?"":"未达标项  "+trace.blocked;
            Line(card,scores+trace.criteria+reason,0,256,1042,94,20,TrainingView.Muted);
            if (items.Length==0) Label(card,errorsOnly?"本轮暂无失误":"暂无操作步骤",0,0,720,60,26,Green);
            int row=0;
            foreach(var (e,i) in items.Skip(first).Take(4))
            {
                var panel=Box(card,"Action"+i,0,143-121*row++,1044,112,
                    e.error?new Color32(255,245,228,255):TrainingView.Paper);
                string state=e.error ? (e.resolvedBy>0?$"第 {e.resolvedBy} 步纠正":"尚未纠正") : "已记录";
                Line(panel,$"{i+1:00}    {TrainingAppFlowController.FormatTime(e.ms/1000f)}\n{state}",-414,0,186,90,20,Green);
                Line(panel,e.text+(e.error?"\n应当  "+e.expected:""),-10,0,616,101,21,TrainingView.Ink);
                if (reviewer && !string.IsNullOrEmpty(e.lesson))
                    MakeButton(panel,"ReviewStep","相关示范",412,0,176,Pale,Green,()=>reviewer.Review(review,e.lesson,e.chapter));
            }
            if (pageIndex>0) MakeButton(card,"PrevTrace","上一页",-435,-338,158,Pale,Green,()=>ShowTrace(trace,errorsOnly,pageIndex-1));
            Label(card,$"{pageIndex+1} / {pages}",-255,-338,164,60,22,Green);
            if (pageIndex+1<pages) MakeButton(card,"NextTrace","下一页",-74,-338,158,Pale,Green,()=>ShowTrace(trace,errorsOnly,pageIndex+1));
            MakeButton(card,"CloseTrace","返回",416,-338,204,Green,Color.white,CloseTrace);
        }

        [Serializable] sealed class Pending
        {
            public int owner;
            public string username;
            public Attempt attempt;
        }
        string QueuePath
        {
            get
            {
                var root = Path.Combine(Application.persistentDataPath,"PracticeQueue");
                if (server == LocalServer) return root;
                // Preserve the original local queue. Different servers may assign identical employee IDs.
                using var hash = System.Security.Cryptography.SHA256.Create();
                var key = BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(server)));
                return Path.Combine(root,key);
            }
        }
        void SavePending(Attempt attempt)
        {
            try
            {
                Directory.CreateDirectory(QueuePath);
                string path=Path.Combine(QueuePath,attempt.key+".json");
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(new Pending
                    {owner=account.id,username=account.username,attempt=attempt}));
                File.Move(path+".tmp",path);
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("学习档案无法暂存到本机，请在退出前同步。");
            }
        }
        void RestoreQueue()
        {
            if (!Directory.Exists(QueuePath)) return;
            try
            {
                foreach(string path in Directory.GetFiles(QueuePath,"*.json"))
                {
                    try
                    {
                        var data=JsonUtility.FromJson<Pending>(File.ReadAllText(path));
                        if (data?.owner!=account.id || data.username!=account.username ||
                            !Guid.TryParseExact(data.attempt?.key,"N",out _) ||
                            Path.GetFileNameWithoutExtension(path)!=data.attempt.key) continue;
                        unsent[data.attempt.key]=(account.id,data.attempt);
                    }
                    catch(ArgumentException){ Debug.LogWarning("暂存记录格式异常，已跳过。"); }
                }
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("无法读取本机暂存记录。");
            }
        }
        void RemovePending(string key)
        {
            try { File.Delete(Path.Combine(QueuePath,key+".json")); }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("本机暂存记录清理失败，再次同步不会重复计分。");
            }
        }
    }
}
#endif
