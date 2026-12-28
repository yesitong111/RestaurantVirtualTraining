#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // 课堂只占用主菜单中的学习面板，不启动或重置三维训练会话。
    public sealed partial class EmployeeLogin
    {
        [Serializable] private class CourseInfo
        {
            public string module="", name="", goal="";
            public int steps=0, questions=0, pass=0;
        }
        [Serializable] private class DemoStep
        {
            public string title="", scene="", action="", effect="";
            public string[] path=null;
        }
        [Serializable] private class Question
        {
            public string prompt="", why="";
            public string[] options=null;
            public int correct=-1;
        }
        [Serializable] private class Paper
        {
            public string module="", name="", state="";
            public int id=0, assignmentId=0, revision=0, stepCount=0, pass=0, score=-1;
            public DemoStep[] steps=null;
            public Question[] questions=null;
            public int[] answers=null;
        }
        [Serializable] private class StartCourse { public string module; public int assignmentId; }
        [Serializable] private class PaperId { public int id=0; }
        [Serializable] private class Command { public string action; public int revision,index,choice; }
        [Serializable] private class Message { public string message=""; }

        private CourseInfo[] courses=Array.Empty<CourseInfo>();
        private Paper paper;
        private static readonly Color Amber = new Color32(153,71,22,255);

        private void ShowCourses()
        {
            ClearContent();
            notice.text="岗位课堂   ·   自主学习单独记档。完成指定任务请从“培训任务”进入。";
            int i=0;
            foreach (var c in courses)
            {
                var line=Box(content,"CourseRow",0,203-i++*100,886,90,Pale);
                Label(line,c.name+"    /    "+c.steps+" 步示范    "+c.questions+" 道题    "+c.pass+" 分通过",
                    -90,18,650,40,22,Green).alignment=TextAlignmentOptions.MidlineLeft;
                Label(line,c.goal,-90,-19,650,40,19,Green).alignment=TextAlignmentOptions.MidlineLeft;
                MakeButton(line,c.module,"自主学习",342,0,156,Green,Color.white,()=>BeginCourse(c.module,0));
            }
            if (courses.Length==0) notice.text="课程目录不可用，请确认后台已升级。";
        }

        private void BeginCourse(string module,int task) =>
            OpenTheory(0,new StartCourse {module=module,assignmentId=task},null,ResumePaper);

        private void ReadPaper(int id) => OpenTheory(id,null,null,ResumePaper);

        private void SaveChoice(string action,Action after,int index=-1,int choice=-1) =>
            OpenTheory(paper.id,null,new Command {action=action,revision=paper.revision,index=index,choice=choice},after);

        private async Task<string> TheoryRequest(int id,string json)
        {
            using var request=new HttpRequestMessage(json==null ? HttpMethod.Get : HttpMethod.Post,
                "learning/theory"+(id==0?"":"/"+id));
            request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",account.token);
            if (json!=null) request.Content=new StringContent(json,Encoding.UTF8,"application/json");
            using var response=await Client.SendAsync(request);
            string data=await response.Content.ReadAsStringAsync();
            if (response.StatusCode==HttpStatusCode.Unauthorized) throw new UnauthorizedAccessException();
            if (!response.IsSuccessStatusCode)
            {
                string message=data.StartsWith("{") ? JsonUtility.FromJson<Message>(data)?.message : null;
                throw new InvalidOperationException(string.IsNullOrEmpty(message)?"课程暂不可用，请刷新后重试。":message);
            }
            return data;
        }

        private async void OpenTheory(int id,StartCourse start,Command command,Action after)
        {
            var current=++version;
            ClearContent();
            notice.text=command==null?"正在读取课程…":"正在保存…";
            try
            {
                if (start!=null)
                {
                    var data=await TheoryRequest(0,JsonUtility.ToJson(start));
                    if (!this || current!=version) return;
                    id=JsonUtility.FromJson<PaperId>(data)?.id??0;
                    if (id<1) throw new HttpRequestException();
                }
                var json=await TheoryRequest(id,command==null?null:JsonUtility.ToJson(command));
                if (!this || current!=version) return;
                paper=JsonUtility.FromJson<Paper>(json);
                if (paper?.questions==null || paper.steps==null || paper.answers==null) throw new HttpRequestException();
                after();
            }
            catch (UnauthorizedAccessException)
            {
                if (!this || current!=version) return;
                account=null;
                ShowLearningEntry();
                entry.text=LoginCaption;
                Open();
                hint.text="登录已过期，请重新登录后继续学习。";
            }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException ||
                                      e is InvalidOperationException || e is ArgumentException)
            {
                if (!this || current!=version) return;
                notice.text=e is InvalidOperationException ? e.Message : "暂时无法确认进度，请恢复连接后重新读取。";
                MakeButton(content,"ReadAgain","重新读取",0,0,250,Green,Color.white,()=>
                {
                    if (id>0) ReadPaper(id);
                    else if (start!=null) BeginCourse(start.module,start.assignmentId);
                });
            }
        }

        private void ResumePaper()
        {
            if (paper.state!="started") { ShowGrade(); return; }
            if (paper.stepCount<paper.steps.Length) { ShowDemo(paper.stepCount); return; }
            int first=Array.IndexOf(paper.answers,-1);
            if (first<0) ConfirmPaper();
            else ShowQuestion(first);
        }

        private void Banner(string title)
        {
            ClearContent();
            string source=paper.assignmentId==0?"自主":"任务 #"+paper.assignmentId;
            notice.text=source+"   /   "+paper.name+"   /   "+title;
        }

        private void ShowDemo(int index,bool revealed=false)
        {
            var steps=paper.steps;
            Banner("操作示范   "+(index+1)+" / "+steps.Length);
            var step=steps[index];
            for (int i=0;i<steps.Length;i++)
            {
                int x=-330+i*220;
                var strip=Box(content,"Stage",x,206,208,62,i==index?Green:Pale);
                Label(strip,$"{i+1}  {steps[i].title}",0,0,204,54,21,i==index?Color.white:Green);
            }
            Label(content,step.scene,0,124,868,80,24,Green);
            if (step.path?.Length==3)
            {
                for (int i=0;i<3;i++)
                {
                    int x=(i-1)*304;
                    var node=Box(content,"Action"+i,x,42,250,58,Pale);
                    Label(node,step.path[i],0,0,242,56,21,Green);
                    if (i<2) Box(content,"Connector",x+152,42,54,4,Green);
                }
                if (revealed)
                {
                    var marker=Box(content,"Progress",0,7,250,7,Amber);
                    StartCoroutine(TracePath(marker));
                }
            }
            if (!revealed)
            {
                Label(content,"点击下方操作，查看这一步的结果",0,-45,810,48,20,Green);
                MakeButton(content,"Demonstrate",step.action,0,-108,820,Green,Color.white,()=>
                {
                    if (paper.stepCount>index) ShowDemo(index,true);
                    else SaveChoice("advance",()=>ShowDemo(index,true));
                });
            }
            else
            {
                Label(content,step.effect,0,-80,830,130,23,Green);
                bool last=index+1==steps.Length;
                MakeButton(content,"NextStep",last?"进入考核":"下一步",285,-198,242,Green,Color.white,()=>
                {
                    if (last) ResumePaper();
                    else ShowDemo(index+1);
                });
            }
            if (index>0) MakeButton(content,"PrevStep","上一步",-285,-198,242,Pale,Green,()=>ShowDemo(index-1,true));
        }

        private static System.Collections.IEnumerator TracePath(RectTransform marker)
        {
            for (int i=0;i<3;i++)
            {
                float start=Time.unscaledTime;
                do
                {
                    if (!marker || !marker.gameObject.activeInHierarchy) yield break;
                    float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-start)/.28f);
                    marker.anchoredPosition=new Vector2(304*(i==0?-1:i-2+t),7);
                    yield return null;
                } while (Time.unscaledTime-start<.64f);
            }
        }

        private void ShowQuestion(int index)
        {
            Banner($"单选题   {index+1} / {paper.questions.Length}    已答 {paper.answers.Count(a=>a>=0)} 题");
            var q=paper.questions[index];
            Label(content,q.prompt,0,181,854,124,26,Green);
            Options(q,paper.answers[index],choice=>SaveChoice("answer",()=>ShowQuestion(index),index,choice));
            bool last=index==paper.questions.Length-1;
            MakeButton(content,"PrevQuestion",index==0?"回看示范":"上一题",-290,-202,234,Pale,Green,()=>
            {
                if (index==0) ShowDemo(0,true);
                else ShowQuestion(index-1);
            });
            if (paper.answers[index]>=0)
                MakeButton(content,"NextQuestion",last?"检查答卷":"下一题",290,-202,234,Green,Color.white,()=>
                {
                    if (last) ConfirmPaper();
                    else ShowQuestion(index+1);
                });
        }

        private void Options(Question q,int selected,Action<int> choose)
        {
            for (int i=0;i<q.options.Length;i++)
            {
                int choice=i;
                MakeButton(content,"Option"+i,$"{(char)('A'+i)}     {q.options[i]}",0,65-i*84,836,
                    i==selected?Green:Pale,i==selected?Color.white:Green,()=>choose(choice));
            }
        }

        private void ConfirmPaper()
        {
            Banner("检查答卷");
            Label(content,$"通过线 {paper.pass} 分   ·   点击题号可修改，交卷后保留本轮成绩。",0,144,850,108,24,Green);
            for (int i=0;i<paper.answers.Length;i++)
            {
                int index=i;
                string answer=paper.answers[i]<0?"未答":((char)('A'+paper.answers[i])).ToString();
                MakeButton(content,"Check"+i,$"{i+1}   {answer}",(i-2)*167,26,150,Pale,Green,()=>ShowQuestion(index));
            }
            if (paper.answers.All(a=>a>=0))
                MakeButton(content,"SubmitPaper","确认交卷",0,-136,300,Green,Color.white,()=>SaveChoice("submit",ShowGrade));
        }

        private int[] Wrong() => Enumerable.Range(0,paper.questions.Length)
            .Where(i=>paper.answers[i]!=paper.questions[i].correct).ToArray();

        private void ShowGrade()
        {
            Banner("理论考核报告");
            int errors=Wrong().Length;
            string verdict=paper.state=="passed"?"已通过":"待复训";
            Label(content,paper.score+" 分   ·   "+verdict,0,157,800,96,42,paper.state=="passed"?Green:Amber);
            Label(content,$"已完成 {paper.stepCount} 步示范   /   答对 {paper.answers.Length-errors} 题   /   错题 {errors} 道   /   通过线 {paper.pass} 分",
                0,55,860,62,23,Green);
            var feedback = history ? rows?.FirstOrDefault(r=>r.id==paper.id)?.feedback : null;
            var report = Label(content,string.IsNullOrEmpty(feedback)
                ? "本轮已存入学习档案。错题重练不更改成绩，重新考核会另存一轮。"
                : "复训指导   "+feedback,0,-46,864,132,21,Green);
            report.enableAutoSizing = true;
            report.fontSizeMin = 17;
            report.fontSizeMax = 21;
            if (errors>0) MakeButton(content,"ReviewWrong","错题重练",-292,-172,252,Green,Color.white,()=>Review(0));
            MakeButton(content,"AllAnswers","逐题解析",0,-172,252,Pale,Green,()=>Explain(0,false));
            MakeButton(content,"Retake","重新考核",292,-172,252,Pale,Green,()=>BeginCourse(paper.module,paper.assignmentId));
        }

        private void Review(int position)
        {
            var wrong=Wrong();
            Banner($"错题重练   {position+1} / {wrong.Length}");
            var q=paper.questions[wrong[position]];
            Label(content,q.prompt,0,181,854,124,26,Green);
            Options(q,-1,choice=>Explain(position,true,choice));
            MakeButton(content,"BackToGrade","返回报告",0,-204,240,Pale,Green,ShowGrade);
        }

        private void Explain(int position,bool retry,int chosen=-1)
        {
            int index=retry?Wrong()[position]:position;
            int count=retry?Wrong().Length:paper.questions.Length;
            var q=paper.questions[index];
            Banner((retry?(chosen==q.correct?"本次答对":"再想一想"):"逐题解析")+$"   {position+1} / {count}");
            Label(content,q.prompt,0,177,854,120,25,Green);
            int selected=retry?chosen:paper.answers[index];
            Label(content,(retry?"重练选择   ":"原作答   ")+q.options[selected],0,81,850,65,22,selected==q.correct?Green:Amber);
            Label(content,"正确答案   "+q.options[q.correct],0,14,850,65,23,Green);
            var box=Box(content,"Why",0,-77,846,96,Pale);
            Label(box,q.why,0,0,810,92,22,Green);
            MakeButton(content,"BackToGrade","返回报告",-280,-206,240,Pale,Green,ShowGrade);
            if (retry && chosen!=q.correct) MakeButton(content,"RetryWrong","再练一次",0,-206,226,Pale,Green,()=>Review(position));
            if (position+1<count)
                MakeButton(content,"NextExplain","下一题",280,-206,240,Green,Color.white,()=>
                {
                    if (retry) Review(position+1);
                    else Explain(position+1,false);
                });
        }
    }
}
#endif
