#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed partial class EmployeeLogin
    {
        [Serializable] private class Attempt
        {
            public string key, module, state, summary = "", details = "";
            public PracticeTrace[] traces = Array.Empty<PracticeTrace>();
            public int assignmentId, seconds, errors, score = -1;
        }

        [Serializable] private class LearningRow
        {
            public int id = 0, seconds = 0, errors = 0, score = -1, overdue = 0, traced = 0;
            public string module = "", state = "", title = "", instructions = "", due = "";
            public string started = "", summary = "", details = "", feedback = "";
        }

        [Serializable] private class WebSelection
        {
            public int assignmentId = 0;
            public string module = "";
        }
        [Serializable] private class LearningList
        {
            public WebSelection launch = null;
            public LearningRow[] items = null;
            public CourseInfo[] courses = null;
        }
        private TrainingAppFlowController learningFlow;
        private CognitionPanelController cognition;
        private LearningRow selection;
        private Attempt activeAttempt;
        private float startedAt;
        private readonly Dictionary<string,(int owner,Attempt value)> unsent = new();
        private readonly HashSet<string> sending = new();
        private readonly HashSet<int> withdrawn = new();

        private Button learningEntry;
        private GameObject learningPanel;
        private RectTransform content;
        private TMP_Text notice, deskTitle;
        private LearningRow[] rows;
        private int page, version;
        private bool history;
        private const int PageSize = 4;

        private void BindLearning(TrainingAppFlowController flow)
        {
            learningFlow = flow;
            Application.quitting += SaveInterrupted;
            BindTracePanel(flow);
            flow.OnSessionStarted += StartAttempt;
            flow.OnSessionRestarting += Interrupt;
            flow.OnScreenChanged += ScreenChanged;
            learningEntry = MakeButton(transform,"MyLearning","登录并进入实训　→",0,0,320,Green,Color.white,()=>{if(account==null) Open(); else Load(false);});
            var rect = (RectTransform)learningEntry.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-342,-36);
            learningEntry.gameObject.SetActive(true);
            var layer = Box(transform,"LearningPanel",0,0,0,0,new Color32(10,39,33,237));
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            learningPanel = layer.gameObject;
            var card = Box(layer,"LearningCard",366,-36,960,718,Color.white);
            var feature = Box(layer,"Workstation",-493,-36,704,718,Green);
            TrainingView.Preview(feature,"Station",0,0,704,423);
            Label(feature,"门店岗位实训",0,-127,612,78,38,Color.white).alignment=TextAlignmentOptions.MidlineLeft;
            Label(feature,"网页端发送的任务，请在「网页实训」中接收。",0,-195,612,64,23,Color.white).alignment=TextAlignmentOptions.MidlineLeft;
            MakeButton(feature,"DeskDemo","标准演示",-182,-278,248,TrainingView.Amber,TrainingView.Ink,
                ()=>GetComponentInChildren<ProcedurePlayer>(true)?.Open(null));
            MakeButton(feature,"DeskPractice","自由练习",104,-278,248,Pale,Green,()=>{CloseLearning();flow.OnClickStartTraining();});
            deskTitle=Label(layer,"",0,395,1688,86,40,Color.white);
            deskTitle.alignment=TextAlignmentOptions.MidlineLeft;
            MakeButton(card,"MyTasks","培训任务",-364,298,168,Green,Color.white,()=>Load(false));
            MakeButton(card,"MyRecords","学习档案",-182,298,168,Pale,Green,()=>Load(true));
            MakeButton(card,"MyCourses","岗位课堂",0,298,168,Pale,Green,()=>Load(false,true));
            MakeButton(card,"WebTraining","网页实训",182,298,168,Green,Color.white,()=>Load(false,false,true));
            MakeButton(card,"CloseLearning","返回主菜单",364,298,168,Pale,Green,CloseLearning);
            notice = Label(card,"",0,216,892,68,21,Green);
            content = Box(card,"Contents",0,-78,898,502,Color.clear);
            learningPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            Client?.Dispose();
            Application.quitting -= SaveInterrupted;
            if (!learningFlow) return;
            learningFlow.OnSessionStarted -= StartAttempt;
            learningFlow.OnSessionRestarting -= Interrupt;
            learningFlow.OnScreenChanged -= ScreenChanged;
        }

        private void ShowLearningEntry()
        {
            CloseLearning();
            learningEntry.GetComponentInChildren<TMP_Text>().text = account == null ? "登录并进入实训　→" : "我的学习　→";
            if (account != null) { RestoreQueue(); RetryPending(); }
        }

        private string LoginCaption => unsent.Count > 0 ? "员工登录 · 待同步" : "员工登录";

        private void ScreenChanged(TrainingUiScreen screen)
        {
            CloseTrace();
            if (account == null) return;
            switch (screen)
            {
                case TrainingUiScreen.IngredientKnowledge:
                    cognition = FindAnyObjectByType<CognitionPanelController>();
                    StartAttempt();
                    break;
                case TrainingUiScreen.Result:
                    Finish(learningFlow.LastPassed ? "passed" : "failed", learningFlow.LastResultSummary);
                    break;
                case TrainingUiScreen.MainMenu:
                case TrainingUiScreen.AssessmentSelect:
                case TrainingUiScreen.ModuleSelect:
                    Interrupt();
                    selection = null;
                    RetryPending();
                    break;
            }
        }

        private void SaveInterrupted()
        {
            // 主菜单组件在实训期间隐藏，通过退出事件保存未完成的实操。
            if (activeAttempt!=null && activeAttempt.module!=nameof(TrainingModuleId.IngredientKnowledge))
                Finish("interrupted","退出客户端，本轮实操尚未完成。");
        }

        private void StartAttempt()
        {
            if (account == null || learningFlow.CurrentMode == TrainingSessionMode.FreePlay) return;
            string module = learningFlow.CurrentModule.ToString();
            if (module != selection?.module) selection = null;
            startedAt = Time.time;
            activeAttempt = new Attempt { key=Guid.NewGuid().ToString("N"), module=module,
                assignmentId=selection?.id ?? 0, state="started" };
            _ = Upload(account, activeAttempt, false);
        }

        private void Interrupt()
        {
            if (activeAttempt == null) return;
            if (activeAttempt.module == nameof(TrainingModuleId.IngredientKnowledge) && cognition)
            {
                bool all = cognition.EntryCount > 0 && cognition.ViewedCount == cognition.EntryCount;
                Finish(all ? "passed" : "interrupted", $"已浏览 {cognition.ViewedCount}/{cognition.EntryCount} 项食材与设备。");
                return;
            }
            Finish("interrupted","本轮在结算前结束。");
        }

        private static string Limit(string value,int max)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.Length <= max) return value;
            return value.Substring(0,char.IsHighSurrogate(value[max-2]) ? max-2 : max-1) + "…";
        }

        private void Finish(string state,string summary)
        {
            var a = activeAttempt;
            if (a == null || account == null) return;
            activeAttempt = null;
            a.state = state;
            a.seconds = Mathf.Max(0,Mathf.FloorToInt(Time.time-startedAt));
            if (learningFlow.IsDeliveryExam && learningFlow.Exam != null)
                a.seconds = Mathf.FloorToInt(learningFlow.Exam.Elapsed*1000)/1000;
            a.summary = Limit(summary,1600);
            if (a.module != nameof(TrainingModuleId.IngredientKnowledge))
            {
                a.errors = learningFlow.SessionErrorCount;
                var trace=learningFlow.Trace;
                if (trace!=null)
                {
                    a.traces=new[]{trace};
                    a.score=trace.score;
                    if (trace.activeSeconds>=0) a.seconds=trace.activeSeconds;
                }
                var log = new List<string>();
                var shared = learningFlow.SharedOrderSession;
                if (shared && shared.ErrorLog != null) log.AddRange(shared.ErrorLog);
                if (a.module is "BrothPrep" or "FullWorkflow" or "StationAssessment" or "NoodleServing"
                    && learningFlow.BrothErrorLog != null) log.AddRange(learningFlow.BrothErrorLog);
                a.details = Limit(string.Join("\n",log.Select(RelativeTime)),1200);
                if (learningFlow.IsDeliveryExam && learningFlow.Exam != null)
                    a.details = Limit(learningFlow.Exam.Details,1200);
                if (trace!=null)
                {
                    var errors=trace.events.Where(e=>e.error).ToArray();
                    a.errors=Math.Max(a.errors,errors.Length);
                    if (errors.Length>0)
                        a.details=Limit(string.Join("\n",errors.Select(e=>
                            $"[{TrainingAppFlowController.FormatTime(e.ms/1000f)}] {e.text}")),1200);
                }
            }
            SavePending(a);
            unsent[a.key] = (account.id,a);
            RetryPending();
        }

        private string RelativeTime(string line)
        {
            if (string.IsNullOrEmpty(line)) return "";
            // 原始日志中的时间来自游戏启动时钟，转换为本轮内的时间。
            int end = line.IndexOf(']');
            if (line[0]!='[' || end<2 || !float.TryParse(line.Substring(1,end-1),
                NumberStyles.Float,CultureInfo.CurrentCulture,out float time)) return line;
            return "["+TrainingAppFlowController.FormatTime(Mathf.Max(0,time-startedAt))+line.Substring(end);
        }

        private void RetryPending()
        {
            if (account == null) return;
            foreach (var item in unsent.Values.ToArray())
                if (item.owner == account.id && sending.Add(item.value.key)) _ = Upload(account,item.value,true);
            UpdateSyncLabel();
        }

        private void UpdateSyncLabel()
        {
            if (account == null) { entry.text = LoginCaption; return; }
            bool pendingSync = unsent.Values.Any(x=>x.owner==account.id);
            learningEntry.GetComponentInChildren<TMP_Text>().text = pendingSync ? "我的学习 · 待同步" : "我的学习";
        }

        private async Task Upload(Account owner, Attempt data, bool final)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post,"learning/attempts");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",owner.token);
            request.Content = new StringContent(JsonUtility.ToJson(data),Encoding.UTF8,"application/json");
            var client = Client;
            try
            {
                using var res = await client.SendAsync(request);
                if (!this || client != Client) return;
                if (res.StatusCode == HttpStatusCode.Conflict) withdrawn.Add(data.assignmentId);
                if (final && (res.IsSuccessStatusCode || res.StatusCode == HttpStatusCode.Conflict))
                {
                    unsent.Remove(data.key);
                    RemovePending(data.key);
                }
            }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException || e is ObjectDisposedException) { }
            finally
            {
                if (final && this && client == Client) { sending.Remove(data.key); UpdateSyncLabel(); }
            }
        }

        private void CloseLearning()
        {
            CloseTrace();
            version++;
            if (learningPanel) learningPanel.SetActive(false);
            rows = null;
            paper = null;
            ClearContent();
        }

        private void ClearContent()
        {
            if (!content) return;
            foreach (Transform t in content) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
        }

        private async void Load(bool records, bool classroom=false, bool web=false)
        {
            if (account == null) return;
            int current = ++version;
            deskTitle.text=account.name+"的实训工作台";
            learningPanel.transform.SetAsLastSibling();
            learningPanel.SetActive(true);
            string active = records ? "MyRecords" : classroom ? "MyCourses" : web ? "WebTraining" : "MyTasks";
            foreach (var key in new[] { "MyTasks", "MyRecords", "MyCourses", "WebTraining" })
            {
                var tab = content.parent.Find(key);
                tab.GetComponent<Image>().color = key == active ? Green : Pale;
                tab.GetComponentInChildren<TMP_Text>().color = key == active ? Color.white : Green;
            }
            ClearContent();
            notice.text = "正在同步学习记录…";
            history = records;
            page = 0;
            RetryPending();
            while (sending.Count > 0 && current == version) await Task.Delay(60);
            if (!this || current != version) return;
            using var request = new HttpRequestMessage(HttpMethod.Get,records ? "learning/records" : "learning/assignments");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",account.token);
            try
            {
                using var res = await Client.SendAsync(request);
                var json = await res.Content.ReadAsStringAsync();
                if (!this || current != version) return;
                if (res.StatusCode == HttpStatusCode.Unauthorized)
                {
                    account = null;
                    ShowLearningEntry();
                    entry.text = LoginCaption;
                    Open();
                    hint.text = "登录已失效，请重新登录后同步。";
                    return;
                }
                res.EnsureSuccessStatusCode();
                var list = JsonUtility.FromJson<LearningList>(json);
                rows = list?.items;
                courses = list?.courses ?? Array.Empty<CourseInfo>();
                if (rows == null) throw new HttpRequestException();
                if (web)
                {
                    var choice=list.launch;
                    if (choice==null || string.IsNullOrEmpty(choice.module))
                    {
                        notice.text="暂未收到实训。请在网页用同一员工账号发送，15 分钟内点击“网页实训”。";
                        return;
                    }
                    var task=choice.assignmentId==0 ? new LearningRow { module=choice.module, title="网页自主实训",state="pending" }
                        : rows.FirstOrDefault(r=>r.id==choice.assignmentId && r.module==choice.module && r.state!="withdrawn");
                    if (task!=null) ShowRow(task);
                    else notice.text="该任务已不可用，请刷新网页。";
                }
                else if (classroom) ShowCourses();
                else RenderPage();
            }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException || e is ArgumentException)
            {
                if (this && current == version) notice.text = "服务未连接，请检查后台后再点上方标签重试。";
            }
        }

        private static string StateText(string state) => state switch
        {
            "passed"=>"已通过", "failed"=>"待复训", "interrupted"=>"已中断",
            "started"=>"已开始", "withdrawn"=>"已撤回", _=>"待学习"
        };

        private string ModuleName(LearningRow row) =>
            courses.FirstOrDefault(c=>c.module==row.module)?.name ??
            (Enum.TryParse(row.module,out TrainingModuleId module) ? learningFlow.GetModuleDisplayName(module) : row.module);

        private static string Stats(LearningRow row) => row.state=="started" ? "尚未结算" :
            $"用时 {TrainingAppFlowController.FormatTime(row.seconds)}   错误 {row.errors} 次   "+
            (row.score<0 ? "未计分" : $"{row.score} 分");

        private void RenderPage()
        {
            version++;
            ClearContent();
            int pages = Mathf.Max(1,(rows.Length+PageSize-1)/PageSize);
            notice.text = (history ? "学习档案" : "培训任务")+$"   ·   共 {rows.Length} 条";
            if (unsent.Values.Any(x=>x.owner==account.id)) notice.text += "   ·   记录待同步，请在退出前重试";
            if (rows.Any(r=>r.state=="withdrawn" && withdrawn.Contains(r.id))) notice.text += "   ·   有任务已撤回，未能提交";
            if (rows.Length == 0) Label(content,history?"暂无学习记录":"暂无培训任务",0,40,800,80,28,Green);
            int i=0;
            foreach (var row in rows.Skip(page*PageSize).Take(PageSize))
            {
                var line = Box(content,"LearningRow",0,194-109*i++,886,99,Pale);
                var title = Label(line,ModuleName(row)+"   ·   "+row.title,-93,21,650,41,24,Green);
                title.alignment = TextAlignmentOptions.MidlineLeft;
                title.textWrappingMode = TextWrappingModes.NoWrap;
                var info = history ? row.started+"   "+Stats(row) : "截止 "+row.due+(row.overdue==1?"（已逾期）":"");
                var actionText = !string.IsNullOrEmpty(row.feedback) ? "查看指导" : history ? "明细" : "查看";
                Label(line,StateText(row.state)+"   "+info,-93,-21,650,40,19,Green).alignment = TextAlignmentOptions.MidlineLeft;
                MakeButton(line,"View"+row.id,actionText,340,0,156,Green,Color.white,()=>ShowRow(row));
            }
            if (page>0) MakeButton(content,"Previous","上一页",-202,-218,170,Pale,Green,()=>{page--; RenderPage();});
            Label(content,$"{page+1} / {pages}",0,-218,180,60,22,Green);
            if (page+1<pages) MakeButton(content,"Next","下一页",202,-218,170,Pale,Green,()=>{page++; RenderPage();});
        }

        private void ShowRow(LearningRow row)
        {
            version++;
            ClearContent();
            notice.text = ModuleName(row)+"   ·   "+StateText(row.state);
            var course = courses.FirstOrDefault(c=>c.module==row.module);
            if (course!=null && history && row.state!="interrupted") { ReadPaper(row.id); return; }
            var demo = GetComponentInChildren<ProcedurePlayer>(true);
            bool preview = !history && row.state!="withdrawn" && demo && demo.Supports(row.module);
            Label(content,row.title,preview?-104:0,199,preview?634:860,90,26,Green);
            string text = history ? row.started+"   "+Stats(row)+"\n"+row.summary+"\n"+row.details :
                (row.id==0?"自主练习不抵扣指定任务。":"截止 "+row.due)+"\n"+Regex.Replace(row.instructions,@"\s+"," ")+"\n"+(course!=null ?
                    $"完成 {course.steps} 步示范，再答 {course.questions} 道题。{course.pass} 分通过，可中途续学。" : row.module=="IngredientKnowledge"?
                    "浏览两个分类下的全部条目，返回主菜单后记为通过。":
                    row.module is "DeliveryIncident" or "DeliveryCheck" ?
                    $"出餐后限时 {(row.module=="DeliveryIncident"?180:120)} 秒。核对两联，异常先退回，复核后送餐。\n步骤 50 分，规范 35 分，时效 15 分。按时送达且达到 80 分通过。":
                    "按原模块标准结算，通过后完成任务。");
            if (!string.IsNullOrEmpty(row.feedback)) text = "复训指导   " + row.feedback + "\n\n" + text;
            var body = Label(content,text,0,14,840,286,21,Green);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.overflowMode = TextOverflowModes.Page;
            body.ForceMeshUpdate();
            int count = body.textInfo.pageCount;
            if (count>1)
            {
                var counter = Label(content,"1 / "+count,0,-198,90,60,20,Green);
                void Turn(int delta)
                {
                    body.pageToDisplay = Mathf.Clamp(body.pageToDisplay+delta,1,count);
                    counter.text = body.pageToDisplay+" / "+count;
                }
                MakeButton(content,"PrevDetail","上页",-105,-198,108,Pale,Green,()=>Turn(-1));
                MakeButton(content,"NextDetail","下页",105,-198,108,Pale,Green,()=>Turn(1));
            }
            MakeButton(content,"BackToList","返回列表",-310,-198,238,Pale,Green,RenderPage);
            if (history && row.traced==1)
                MakeButton(content,"ViewHistory","操作回溯",310,-198,238,Green,Color.white,()=>FetchTrace(row));
            if (preview)
                MakeButton(content,"WatchDemo","操作演示",328,199,182,Pale,Green,
                    ()=>demo.Open(row.module));
            if (course!=null && row.state!="withdrawn")
                MakeButton(content,"LaunchTask",row.state=="started"?"继续学习":"开始学习",310,-198,238,Green,Color.white,
                    ()=>BeginCourse(course.module,row.id));
            if (!history && row.state!="withdrawn" && Enum.TryParse(row.module,out TrainingModuleId module))
                MakeButton(content,"LaunchTask",row.state=="passed"?"再次练习":"开始训练",310,-198,238,Green,Color.white,()=>
                {
                    CloseLearning();
                    if (module==TrainingModuleId.StationAssessment) learningFlow.OnClickStationAssessment();
                    else learningFlow.OnClickStartTraining();
                    selection = row;
                    learningFlow.OnSelectModule(module);
                });
        }
    }
}
#endif
