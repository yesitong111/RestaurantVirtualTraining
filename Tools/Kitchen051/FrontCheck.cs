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
public class FrontCheck {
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

 static void Log(string msg)=>File.AppendAllText("Temp/front.txt",msg+"\n");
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
static IEnumerator Front(TicketDesk d){
    var f=d.flow;
    f.ShowMainMenu();
    f.OnClickStartTraining();
    yield return new WaitForSecondsRealtime(.45f);
    ScreenCapture.CaptureScreenshot("Temp/frontmenu.png");
    yield return new WaitForSecondsRealtime(.3f);
    Click("Btn_Module_FrontService");
    Log("module="+f.CurrentModule);
    yield return new WaitForSeconds(2.6f);
    Shot("walking",2.66f,-4.04f,2.14f,-6.42f,.96f);
    yield return new WaitForSeconds(4.7f);
    Shot("scan",3.46f,-5.18f,2.94f,-4.22f,1.05f);
    yield return new WaitForSeconds(3);
    Log("ordered="+d.State+" "+d.Summary);
    Use("Front ticket",2.17f,-2.61f);
    yield return new WaitForSeconds(4.2f);
    Use("Front ticket",2.17f,-2.61f);
    yield return null;
    Use("Utensil rack",2.24f,-2.82f);
    yield return null;
    Use("Dining bowl",2.24f,-3.05f);
    yield return null;
    Shot("place",2.12f,-3.05f,1.43f,-3.05f,1.08f);
    Use("Dining bowl",2.24f,-3.05f);
    yield return null;
    Use("Table code 4",2.32f,-4.22f);
    yield return new WaitForSeconds(.75f);
    Shot("bite",3.46f,-5.18f,2.99f,-4.22f,1.03f);
    yield return new WaitForSeconds(7);
    Shot("exit",2.63f,-6.92f,2.16f,-5.25f,1.04f);
    yield return new WaitForSeconds(6);
    Log("left="+d.State);
    Use("Dining bowl",2.32f,-4.22f);
    yield return null;
    Use("Dish return",-.85f,1.36f);
    yield return null;
    Shot("return",-.91f,1.36f,-1.92f,1.36f,.86f);
    Use("Table cleanup",2.32f,-4.22f);
    yield return new WaitForSeconds(1.9f);
    Log("result="+f.CurrentScreen+" "+f.LastPassed+" "+f.LastResultSummary);
    Time.timeScale=1;
}
public static string Run(){
    var d=Object.FindAnyObjectByType<TicketDesk>();
    File.WriteAllText("Temp/front.txt","");
    Time.timeScale=2;
    d.flow.StartCoroutine(Front(d));
    return "started";
}
}
