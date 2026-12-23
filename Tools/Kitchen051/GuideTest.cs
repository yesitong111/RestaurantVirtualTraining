using UnityEngine;
using System.Collections;
using System.IO;
using RestaurantVirtualTraining.UI.TrainingApp;
using RestaurantVirtualTraining.Player;
using RestaurantVirtualTraining.Interaction;
public class GuideTest {
 static void Log(string s)=>File.AppendAllText("Temp/Guide.txt",s+"\n");
 static IEnumerator Check(StepGuide g,string target,string shot=null){
    yield return new WaitForSecondsRealtime(.27f);
    Log((g.TargetName==target?"PASS ":"FAIL ")+target+" observed="+g.TargetName);
    if(shot!=null){
        ScreenCapture.CaptureScreenshot("Temp/"+shot+".png");
        yield return new WaitForSecondsRealtime(.35f);
    }
 }
 static IEnumerator Steps(StepGuide g){
    var f=g.GetComponent<TrainingAppFlowController>();
    var d=f.GetComponent<TicketDesk>();
    var b=d.broth;
    f.ShowMainMenu();
    f.OnClickStartTraining();f.OnSelectModule(TrainingModuleId.BrothPrep);f.OnSelectOrderIndex(1);
    var player=Object.FindAnyObjectByType<FirstPersonController>();
    var cam=Camera.main.transform;
    player.enabled=false;
    d.stock.DebugForceStockReady();
    yield return Check(g,"Ladle_InteractionTrigger");
    b.TryPickupLadle();b.TryScoopStock();b.TryPourStock();
    yield return Check(g,"Bin Tomato");
    b.TrySelectSeasoning(b.ActiveOrder.RequiredFlavor);
    cam.position=new Vector3(2.16f,1.59f,-3.5f);
    cam.LookAt(new Vector3(2.08f,1.25f,-1.38f));
    yield return Check(g,"VineTomato","Route");
    cam.position=new Vector3(-.84f,1.59f,-4.22f);
    var target=GameObject.Find("VineTomato").GetComponent<Collider>().bounds.center;
    cam.LookAt(cam.position+Vector3.right);
    yield return Check(g,"VineTomato","Behind");
    cam.LookAt(target+Vector3.forward*.2f);
    yield return Check(g,"VineTomato","Near");
    cam.LookAt(target);
    yield return Check(g,"VineTomato","Aim");
    Log("aim="+Object.FindAnyObjectByType<InteractionController>().CurrentTarget?.GetTargetName());
    b.TomatoDicing.TryPickupWhole();
    yield return new WaitForSeconds(.65f);
    yield return Check(g,"Tomato_WorkbenchBoard","Board");
    b.TomatoDicing.TryPlaceOnWorkbench();yield return new WaitForSeconds(.65f);
    yield return Check(g,"Tomato_WorkbenchBoard");
    b.TomatoDicing.TryStartDicing();yield return new WaitForSeconds(2);
    yield return Check(g,"Tomato_GarnishContainer");
    b.TomatoDicing.TryMoveDicedToGarnishContainer();yield return new WaitForSeconds(.65f);
    yield return Check(g,"SharedToppings_Trigger");
    b.TryAddSharedToppings();yield return Check(g,"BeefRolls");
    f.PauseSession();yield return Check(g,null);
    f.ResumeSession();yield return Check(g,"BeefRolls");
    player.enabled=true;
    f.ShowMainMenu();f.OnClickStationAssessment();f.OnSelectModule(TrainingModuleId.FullWorkflow);
    yield return Check(g,null);
    f.ShowMainMenu();Log("done");
 }
 public static string Run(){
   var g=Object.FindAnyObjectByType<StepGuide>();
   if(!g)return "missing";
   File.WriteAllText("Temp/Guide.txt","");
   g.StartCoroutine(Steps(g));return "started";
 }
}
