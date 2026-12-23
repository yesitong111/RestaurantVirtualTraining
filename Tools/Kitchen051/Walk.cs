using RestaurantVirtualTraining.UI.TrainingApp;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;
using UnityEngine.UI;
using UnityEngine;
using System.Linq;
using System.Collections;
using System.IO;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Environment.Water;
using RestaurantVirtualTraining.Interaction;
public class Walk {
static void Shot(string name,float x,float z,float tx,float tz,float ty){
 var go=new GameObject("AuditCamera");var c=go.AddComponent<Camera>();
 c.transform.position=new Vector3(x,1.53f,z);c.transform.LookAt(new Vector3(tx,ty,tz));
 c.fieldOfView=52;c.nearClipPlane=.025f;
 var rt=RenderTexture.GetTemporary(768,432,24);var old=RenderTexture.active;
 var tex=new Texture2D(768,432,TextureFormat.RGB24,false);
 try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,768,432),0,0);
 File.WriteAllBytes("Temp/"+name+"051.jpg",tex.EncodeToJPG(92));}
 finally{RenderTexture.active=old;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);}
}

 static void Log(string msg)=>File.AppendAllText("Temp/walk051.txt",msg+"\n");
 static bool Use(string name,float x,float z){
    var guide=Object.FindAnyObjectByType<StepGuide>();
    if(guide) Log("guide="+guide.TargetName+" next="+name);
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
 static void Click(string n){
    var g=GameObject.Find(n);
    if(!g){Log("missing button "+n);return;}
    g.GetComponent<Button>().onClick.Invoke();
 }
 static IEnumerator RunSteps(ChickenStockPreparationControllerV2 s){
    var b=Object.FindAnyObjectByType<BrothPreparationController>();
    var fill=Object.FindAnyObjectByType<WaterFillController>();fill.SetWaterProgressImmediate(0);
    var d=Object.FindAnyObjectByType<TicketDesk>();
    var f=d.flow;f.ShowMainMenu();Click("Btn_StartTraining");Click("Btn_Module_FullWorkflow");
    Log("Opening "+d.State+" order="+f.CurrentOrder+" earlyTicket="+d.CanUse(TicketPoint.Kind.Customer)+" earlyLadle="+b.TryPickupLadle());
    if(d.State!=TicketDesk.Phase.Waiting)yield break;
    yield return null;
    Shot("start",-.65f,-5.09f,.31f,-5.09f,1.07f);Shot("prep",-.315f,-6.849f,.31f,-6.82f,1.022f);
    Use("FaucetInteractZone",-.55f,-2.53f);yield return new WaitForSeconds(.6f);
    Log("Noodle "+fill.FillProgress);Use("FaucetInteractZone",-.55f,-2.53f);
    var water=fill.FillProgress;yield return new WaitForSeconds(.25f);
    if(water!=fill.FillProgress||water<=0)Log("failed stop");
    Use("FaucetInteractZone",-.55f,-2.53f);
    foreach(var n in new[]{"Faucet_InteractionTrigger","ChickenLoad_InteractionTrigger","ChickenLoad_InteractionTrigger","SpiceTin","Ginger","Garlic","Scallions","SpiceTin","SpiceTin","ControlPanel_InteractionTrigger","ControlPanel_InteractionTrigger","ControlPanel_InteractionTrigger","StockLid_InteractionTrigger"}){
        if(!Use(n,-.45f,-6.71f))break;
        yield return new WaitForSeconds(n.StartsWith("Faucet")?4:n.StartsWith("Chicken")?1.8f:n.StartsWith("Control")&&s.IsBusy?10:1);
        if(n.StartsWith("Faucet")) Shot("water",-.24f,-6.40f,.45f,-6.41f,.86f);
        if(n.StartsWith("StockLid")) Shot("soup",-.24f,-6.40f,.45f,-6.41f,.86f);
        if(s.TrayClosed==false && s.State==ChickenStockStateV2.WaterFilled)Shot("open",-.315f,-6.849f,.31f,-6.82f,1.022f);
        Log(s.State+" "+s.GetStepHintText()+" closed="+s.IsLidClosed);
    }
    if(!s.IsStockReady){Log("failed stock");yield break;}
    Use("TouchDisplay",2.14f,-2.23f);
    Log("POS "+d.State+" "+d.title.text);d.destination.onClick.Invoke();
    Log("POS "+d.title.text);Click("Btn_Order_Back");
    Log("cancel "+d.State+" stock="+s.IsStockReady);
    Use("Table code 4",2.32f,-4.23f);
    Click("Btn_Order_1");
    f.OnSelectOrderIndex(2);
    for (float t=0;t<20 && d.State!=TicketDesk.Phase.Printed;t+=Time.deltaTime) yield return null;
    Log("issued "+d.State+" "+d.Summary+" both="+(d.front.gameObject.activeSelf&&d.kitchen.gameObject.activeSelf)+" stock="+s.IsStockReady+" earlyLadle="+b.TryPickupLadle());
    Use("Front ticket",.04f,-2.61f);
    Use("Kitchen ticket",-.55f,-4.45f);Log("take "+d.State);yield return null;
    Use("Ticket rail",-.53f,-5.43f);Log("hang "+d.State);yield return null;
    foreach(var n in new[]{"Ladle_InteractionTrigger","StockScoop_InteractionTrigger","BrothPot_PourTrigger","Bin Tomato","VineTomato","Tomato_WorkbenchBoard","Tomato_WorkbenchBoard","Tomato_GarnishContainer","SharedToppings_Trigger","BeefRolls","Induction_InteractTrigger"}){
        bool prep=n.StartsWith("Tomato")||n=="VineTomato"||n.StartsWith("Shared");
        if(!Use(n,prep?-1.04f:-.56f,prep?-3.94f:n.StartsWith("Stock")?-6.34f:-5.2f))break;
        if(n.Contains("Scoop")){yield return new WaitForSeconds(.56f);Shot("scoop",-.24f,-6.40f,.45f,-6.41f,.86f);}
        if(n.Contains("Pour")){yield return new WaitForSeconds(.89f);Shot("pour",-.146f,-4.682f,.31f,-4.68f,1.014f);}
        yield return new WaitForSeconds(n=="Bin Tomato"?2.23f:n.StartsWith("Induction")?4.5f:n.Contains("Scoop")||n.Contains("Pour")?2.1f:1.19f);
        Log(b.State+" "+b.GetStepHintText());
    }
    Shot("flavor",-.136f,-4.68f,.316f,-4.68f,.961f);
    Log("end "+b.State+" "+fill.CurrentState);
    if(b.State!=BrothPreparationState.BrothReady)yield break;
    var c=Object.FindAnyObjectByType<NoodleBasketCookingController>();
    var v=Object.FindAnyObjectByType<NoodleServingController>();
    for(int i=0;i<5 && !c.IsNoodleReady;i++){
        Log("basket guide="+Object.FindAnyObjectByType<StepGuide>().TargetName);
        c.HandleCustomInteract();
        yield return new WaitForSeconds(1.7f);
        float stop=Time.time+30;
        while((!c.Basket.IsStationary()||c.CookState==NoodleBasketCookingController.NoodleCookState.Cooking)&&Time.time<stop)yield return null;
        Log("noodles "+c.CookState+" "+c.Basket.CurrentState);
    }
    Log("guide before bowl="+Object.FindAnyObjectByType<StepGuide>().TargetName);
    Log("serve="+v.StartServing());yield return new WaitForSeconds(5f);
    Log("noodles only: awaiting soup="+v.CanPourSoup+" served="+v.HasServedInBowl+" tracker="+f.OrderTracker.CanDeclareOrderCompleted);
    Use("ServingInteractZone",-.47f,-3.59f);
    yield return new WaitForSeconds(2.20f);
    Shot("finish",.012f,-3.28f,.42f,-3.65f,1.02f);
    Log("during pour: served="+v.HasServedInBowl+" tracker="+f.OrderTracker.CanDeclareOrderCompleted);
    yield return new WaitForSeconds(3.5f);
    Shot("meal",.18f,-3.58f,.42f,-3.58f,.91f);
    Log("pickup="+d.State+" tracker="+f.OrderTracker.CanDeclareOrderCompleted);
    Use("BowlCopy 0",2.22f,-3.05f);
    yield return null;
    Use("CounterCopy 0",2.22f,-3.475f);
    yield return null;
    Use("Utensil rack",2.24f,-2.82f);
    yield return null;
    Use("Dining bowl",2.24f,-3.05f);
    yield return null;
    Shot("set",2.12f,-3.05f,1.43f,-3.05f,1.08f);
    Use("Dining bowl",2.24f,-3.05f);
    yield return null;
    int before=f.SessionErrorCount;
    Use("Table code 5",2.32f,-3.05f);
    Log($"wrong table retained={d.State==TicketDesk.Phase.Deliver} penalty={f.SessionErrorCount-before}");
    f.RequestFinishFromHud();
    yield return null;
    Use("Table code 4",2.32f,-4.22f);
    yield return new WaitForSeconds(.3f);
    Shot("dining",2.56f,-4.22f,3.16f,-4.22f,.86f);
    Log("eating="+d.State);
    for (float t=0;t<25 && d.State!=TicketDesk.Phase.Clear;t+=Time.deltaTime) yield return null;
    Use("Dining bowl",2.32f,-4.22f);
    yield return null;
    Use("Dish return",-.85f,1.36f);
    yield return null;
    Shot("sink",-.91f,1.36f,-1.92f,1.36f,.86f);
    Use("Table cleanup",2.32f,-4.22f);
    yield return new WaitForSeconds(1.9f);
    Log("receipt "+f.CurrentScreen+" "+f.LastPassed+" "+f.LastResultSummary);
    if(!f.LastPassed)yield break;
    f.RestartSession();yield return null;
    Log("retry "+d.State+" stock="+s.IsStockReady+" served="+v.HasServedInBowl+" kitchen="+d.kitchen.gameObject.activeSelf);
    s.DebugForceStockReady();yield return null;
    Use("TouchDisplay",2.14f,-2.23f);Click("Btn_Order_2");yield return new WaitForSeconds(1.2f);
    Log("POS "+d.State+" "+d.Summary+" front="+d.frontText.text+" kitchen="+d.kitchenText.text);
 }
 public static string Run(){
    if(!Application.isPlaying)return "play first";
    File.WriteAllText("Temp/walk051.txt","");
    var s=Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
    Time.timeScale=3;s.StartCoroutine(RunSteps(s));return "started";
 }
}
