using UnityEngine;
using System.Collections;
using System.Linq;
using RestaurantVirtualTraining.UI.TrainingApp;
using RestaurantVirtualTraining.Interaction;
var d=Object.FindAnyObjectByType<TicketDesk>();
var a=d.flow;
var g=d.GetComponent<StepGuide>();
var c=d.Closing;
var path="Temp/AcceptanceCleaning.txt";
var cases="Temp/AcceptanceCleaning.tsv";
System.IO.File.WriteAllText(cases,"");
void Log(string s)=>System.IO.File.AppendAllText(path,s+"\n");
IEnumerator Check()
{
    Time.timeScale=7;
    foreach(var module in new[]{TrainingModuleId.CleanHall,TrainingModuleId.CleanKitchen,TrainingModuleId.CloseStore})
    {
        void CheckCase(string name,string expected,string actual,bool ok)
        {
            string verdict=ok?"PASS":"FAIL";
            System.IO.File.AppendAllText(cases,$"虚拟实操\t{module}\t{name}\t{expected}\t{actual}\t{verdict}\n");
            if(!ok) Log("FAIL "+name);
        }
        a.ShowMainMenu();
        a.OnClickStartTraining();
        void Tap(string key)=>GameObject.Find("Btn_Module_"+key).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Tap("Cleaning");
        Tap(module==TrainingModuleId.CleanHall?"CounterOrder":module==TrainingModuleId.CleanKitchen?"FrontService":"Dishwashing");
        CheckCase("选择区域","进入对应清洁模块",a.CurrentModule.ToString(),a.CurrentModule==module);
        yield return null;
        var start=Time.time;
        Log(module.ToString()+" "+c.Count);
        c.Next.Interact();
        yield return new WaitForSeconds(.24f);
        a.RestartSession();
        yield return null;
        CheckCase("重新开始","清零操作与进度",c.Count,c.Progress==0 && a.SessionErrorCount==0);
        var wrong=Object.FindObjectsByType<CleanTarget>().FirstOrDefault(t=>t.GetTargetName().Contains("拖把")&&t.CanInteract());
        if(wrong)wrong.Interact();
        CheckCase("提前拿拖把","记录一次错误且进度不变",c.Count,wrong && a.SessionErrorCount==1 && c.Progress==0);
        a.PauseSession();
        CheckCase("暂停","禁止操作下一工位",c.Next.CanInteract()?"可操作":"已锁定",!c.Next.CanInteract());
        a.ResumeSession();
        yield return null;
        bool inspected=false;
        while(a.IsSessionActive && Time.time-start<260){
            yield return new WaitForSeconds(.135f);
            if(!c.Next||!c.Next.CanInteract())continue;
            yield return null;
            var t=c.Next;
            if(g.TargetName!=t.name){Log("FAIL marker "+g.TargetName+" vs "+t.name);break;}
            if(!inspected && c.Hint=="取大漏勺"){
                var rear=Object.FindObjectsByType<CleanTarget>().Single(o=>o.GetTargetName().Contains("后槽"));
                rear.Interact();yield return new WaitForSeconds(1.66f);
                if(g.TargetName!=rear.name)Log("FAIL rear lift");
                rear.Interact();yield return new WaitForSeconds(1.66f);
                if(g.TargetName!=t.name)Log("FAIL rear return");
                inspected=true;
            }
            var p=t.GetComponent<Collider>().bounds.center;
            var x=p.x>1.39f?2.25f:p.x< -1.6f?-1.41f:p.x<-.15f?-.58f:p.z< -2?-.52f:.33f;
            if(p.z< -8.7f)x=1.98f;
            var standing=new Vector3(x,1.65f,p.z+(p.z>2?-.88f:.24f));
            var hit=Physics.RaycastAll(standing,p-standing,2.5f,1<<6,QueryTriggerInteraction.Collide)
                .OrderBy(h=>h.distance).Select(h=>h.collider.GetComponent<CleanTarget>()).FirstOrDefault(o=>o&&o.CanInteract());
            Log((hit==t?"OK":"MISS "+(hit?hit.name:"none"))+" "+c.Hint+" "+p);
            if(hit!=t)break;
            hit.Interact();
        }
        CheckCase("清洁结算","完成所有步骤并通过",c.Count+" "+a.LastPassed,a.LastPassed && c.Progress==1);
        Log((a.LastPassed && c.Progress==1?"PASS ":"FAIL ")+a.LastResultSummary);
    }
    Time.timeScale=1;
    Log("END");
}
System.IO.File.WriteAllText(path,"");
g.StartCoroutine(Check());
