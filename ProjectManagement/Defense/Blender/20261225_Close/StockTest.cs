using UnityEngine;
using System.Collections;
using System.Linq;
using RestaurantVirtualTraining.UI.TrainingApp;
using RestaurantVirtualTraining.Interaction;
var d=Object.FindAnyObjectByType<TicketDesk>();
var a=d.flow;
var g=d.GetComponent<StepGuide>();
var path="Temp/KettleTest.txt";
void Log(string s)=>System.IO.File.AppendAllText(path,s+"\n");
IEnumerator Check()
{
    Time.timeScale=4;
    a.ShowMainMenu();a.OnClickStartTraining();a.OnSelectModule(TrainingModuleId.FullWorkflow);
    var start=Time.time;
    string last=null;
    while(Time.time-start<160){
        yield return new WaitForSeconds(.21f);
        string k=g.TargetName;
        if(string.IsNullOrEmpty(k))continue;
        if(k==last)continue;
        if(d.State==TicketDesk.Phase.Waiting&&d.stock.IsStockReady)k="Table code 3";
        if(d.stock.IsCooking || d.stock.IsBusy || d.State==TicketDesk.Phase.Printing || d.State==TicketDesk.Phase.Arriving)continue;
        var go=GameObject.Find(k);
        if(!go)continue;
        var act=go.GetComponentInParent<IInteractable>();
        if(act==null||!act.CanInteract())continue;
        var p=go.GetComponent<Collider>().bounds.center;
        var eye=new Vector3(-.46f,1.625f,Mathf.Clamp(p.z,-6.56f,-4f));
        if(p.x>1.4f)eye=new Vector3(2.26f,1.64f,p.z+.24f);
        var hit=Physics.RaycastAll(eye,p-eye,2.5f,1<<6,QueryTriggerInteraction.Collide)
            .OrderBy(h=>h.distance).Select(h=>h.collider.GetComponentInParent<IInteractable>()).FirstOrDefault(o=>o!=null&&o.CanInteract());
        Log((hit==act?"OK":"MISS "+hit)+" "+d.stock.State+" "+k+" "+act.GetInteractionPrompt()+" "+p);
        if(hit!=act)break;
        hit.Interact();
        if(d.State==TicketDesk.Phase.Selecting)a.OnSelectOrderIndex(0);
        if(k=="BrothPot_PourTrigger"){yield return new WaitForSeconds(4);Log("End "+d.broth.State+" "+d.stock.IsStockReady+" lid "+d.stock.IsLidClosed);break;}
        yield return new WaitForSeconds(.56f);
        if(k=="Faucet_InteractionTrigger"||k=="StockScoop_InteractionTrigger")last=k;
    }
    Time.timeScale=1;
    Log("END "+g.TargetName);
}
System.IO.File.WriteAllText(path,"");
g.StartCoroutine(Check());
