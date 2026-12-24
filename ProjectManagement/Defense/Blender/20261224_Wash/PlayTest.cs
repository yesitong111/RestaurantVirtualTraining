using UnityEngine;
using System.Collections;
using System.Linq;
using RestaurantVirtualTraining.UI.TrainingApp;
using RestaurantVirtualTraining.Interaction;
using Phase = RestaurantVirtualTraining.UI.TrainingApp.TicketDesk.Phase;

var desk=UnityEngine.Object.FindAnyObjectByType<TicketDesk>();
var app=desk.flow;
var guide=desk.GetComponent<StepGuide>();
var wash=desk.Wash;
var path="Temp/Wash-"+app.CurrentModule+".txt";
System.IO.File.WriteAllText(path,"");
void Log(string s) => System.IO.File.AppendAllText(path,s+"\n");
IEnumerator Test()
{
    float start=Time.time;
    float originalScale=Time.timeScale;
    Time.timeScale=6;
    int misses=0;
    bool inject=app.WashOnly;
    bool wrong=false, cold=false, paused=false;
    while(app.IsSessionActive && Time.time-start<240)
    {
        yield return new WaitForSeconds(.17f);
        if (!app.IsSessionActive) break;
        var key=guide.TargetName;
        if (key==null) continue;
        var target=GameObject.Find(key);
        if (!target) continue;
        var action=target.GetComponent<IInteractable>();
        if(action==null || !action.CanInteract()) continue;
        if (action is WashTarget)
        {
            if (wash.Guide.key != key) continue;
            if (inject && !wrong && key=="Wash Basket")
            {
                GameObject.Find("Wash Right").GetComponent<WashTarget>().Interact();
                Log("Wrong position: "+app.SessionErrorCount+" "+wash.Hint);
                wrong=true;
            }
            if (inject && !cold && key=="Wash Cabinet")
            {
                GameObject.Find("Wash Cold").GetComponent<WashTarget>().Interact();
                Log("Wrong appliance: "+app.SessionErrorCount+" "+wash.Hint);
                cold=true;
            }
            var p=target.GetComponent<Collider>().bounds.center;
            var eye=new Vector3(p.x>1.4f?2.38f:.26f,1.61f,p.z);
            var hits=Physics.RaycastAll(eye,p-eye,2.5f,1<<6,QueryTriggerInteraction.Collide).OrderBy(h=>h.distance);
            var first=hits.Select(h=>h.collider.GetComponentInParent<IInteractable>()).FirstOrDefault(t=>t!=null&&t.CanInteract());
            if(first!=action) { misses++; Log("RAY MISS "+key+" "+first?.GetTargetName()); }
        }
        Log(desk.State+" "+key+" "+desk.Next);
        action.Interact();
        if(!paused && key=="Wash Right")
        {
            app.PauseSession();
            var hint=wash.Hint;
            yield return new WaitForSecondsRealtime(.23f);
            Log("Pause stable: "+(app.IsPaused && hint==wash.Hint && !action.CanInteract()));
            app.ResumeSession();
            paused=true;
        }
    }
    Time.timeScale=originalScale;
    Log("Result "+app.CurrentScreen+" "+desk.State+" "+app.LastPassed+" "+app.SessionErrorCount+" "+wash.Report+" "+app.GetProgress01());
    bool passed=app.CurrentScreen==TrainingUiScreen.Result && app.LastPassed && wash.Progress==1 && desk.State==Phase.Collected &&
        misses==0 && paused && app.SessionErrorCount==(inject?2:0) && (inject || desk.Shift.Completed==3);
    Log(passed?"PASS":"FAIL");
}
desk.StartCoroutine(Test());
