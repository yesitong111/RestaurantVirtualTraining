using UnityEngine;
using System.Linq;
using System.Collections;
using System.IO;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Environment.Water;
using RestaurantVirtualTraining.Interaction;
public class Walk {
 static void Log(string msg)=>File.AppendAllText("Temp/walk051.txt",msg+"\n");
 static bool Use(string name,float x,float z){
    var t=GameObject.Find(name);if(!t){Log("missing "+name);return false;}
    var col=t.GetComponent<Collider>();
    var p=new Vector3(x,1.64f,z);
    Physics.SyncTransforms();
    foreach(var hit in Physics.RaycastAll(p,col.bounds.center-p,2.8f,64,QueryTriggerInteraction.Collide).OrderBy(h=>h.distance)){
        var target=hit.collider.GetComponentInParent<IInteractable>();
        if(target==null||!target.CanInteract())continue;
        Log(name+" -> "+hit.collider.name+" "+target.GetInteractionPrompt());
        if(hit.collider!=col)return false;
        target.Interact();return true;
    }
    Log("blocked "+name);return false;
 }
 static IEnumerator RunSteps(ChickenStockPreparationControllerV2 s){
    var b=Object.FindAnyObjectByType<BrothPreparationController>();
    var fill=Object.FindAnyObjectByType<WaterFillController>();fill.SetWaterProgressImmediate(0);
    s.ResetTraining();b.TrySelectOrderIndex(1);
    yield return null;
    Use("FaucetInteractZone",-.55f,-2.53f);yield return new WaitForSeconds(.6f);
    Log("Noodle "+fill.FillProgress);Use("FaucetInteractZone",-.55f,-2.53f);
    var water=fill.FillProgress;yield return new WaitForSeconds(.25f);
    if(water!=fill.FillProgress||water<=0)Log("failed stop");
    Use("FaucetInteractZone",-.55f,-2.53f);
    foreach(var n in new[]{"Faucet_InteractionTrigger","ChickenLoad_InteractionTrigger","SpiceTin","Ginger","Garlic","Scallions","SpiceTin","SpiceTin","ControlPanel_InteractionTrigger","ControlPanel_InteractionTrigger","ControlPanel_InteractionTrigger","StockLid_InteractionTrigger"}){
        if(!Use(n,-.45f,-6.71f))break;
        yield return new WaitForSeconds(n.StartsWith("Faucet")?4:n.StartsWith("Control")&&s.IsBusy?10:1);
        Log(s.State+" "+s.GetStepHintText()+" closed="+s.IsLidClosed);
    }
    if(!s.IsStockReady){Log("failed stock");yield break;}
    foreach(var n in new[]{"Ladle_InteractionTrigger","StockScoop_InteractionTrigger","BrothPot_PourTrigger","Bin Spicy","Bin Tomato","VineTomato","Tomato_WorkbenchBoard","Tomato_WorkbenchBoard","Tomato_GarnishContainer","SharedToppings_Trigger","BeefRolls","Induction_InteractTrigger"}){
        bool prep=n.StartsWith("Tomato")||n=="VineTomato"||n.StartsWith("Shared");
        if(!Use(n,prep?-1.04f:-.56f,prep?-3.94f:n.StartsWith("Stock")?-6.34f:-5.2f))break;
        yield return new WaitForSeconds(n=="Bin Tomato"?2.23f:n.StartsWith("Induction")?4.5f:1.19f);
        Log(b.State+" "+b.GetStepHintText());
    }
    Log("end "+b.State+" "+fill.CurrentState);
 }
 public static string Run(){
    if(!Application.isPlaying)return "play first";
    File.WriteAllText("Temp/walk051.txt","");
    var s=Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
    Time.timeScale=3;s.StartCoroutine(RunSteps(s));return "started";
 }
}
