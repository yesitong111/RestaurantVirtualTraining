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
static bool AimAt(string target)
{
    var t = GameObject.Find(target);
    if (!t) { Log("missing "+target); return false; }
    var center = t.GetComponent<Collider>().bounds.center;
    return Use(target, center.x > 2.6f ? center.x-.82f : center.x+.82f,center.z);
}

static IEnumerator Front(TicketDesk d)
{
    var f = d.flow;
    f.ShowMainMenu();
    f.OnClickStartTraining();
    yield return new WaitForSecondsRealtime(.35f);
    Click("Btn_Module_FrontService");
    yield return null;
    var orders = d.Shift.Orders;
    Log("tables="+string.Join(",",orders.Select(o=>o.Table)));
    if (orders.Count != 3 || orders.Select(o=>o.Table).Distinct().Count()!=3) yield break;
    var first = orders[0];
    bool captured=false;
    for(float t=0;t<36 && orders.Any(o=>o.State!=TicketDesk.Phase.Ready);t+=Time.deltaTime)
    {
        if (!captured && first.Service.Guest.Message.Contains("扫描") && GameObject.Find("QR phone") && GameObject.Find("QR phone").transform.localScale.x>.9f)
        {
            captured=true;
            var pos=first.Service.TablePosition;
            Shot("phone",pos.x+.1f,pos.z-.93f,pos.x-.28f,pos.z,1.13f);
        }
        yield return null;
    }
    foreach(var o in orders)
    {
        Log(o.State+" "+o.Summary);
        if(o.State!=TicketDesk.Phase.Ready) yield break;
        foreach(var ticket in new[]{o.Kitchen,o.Front})
            if(!ticket.GetComponentInChildren<TMPro.TMP_Text>().text.Contains(o.Body)) {Log("wrong receipt");yield break;}
    }
    Shot("tickets",2.2f,-3.58f,1.43f,-3.58f,1);
    Shot("detail",1.81f,-3.46f,1.54f,-3.46f,.98f);
    foreach(var o in orders.Reverse().ToArray())
    {
        if(!AimAt(o.Kitchen.name)) yield break;
        yield return null;
        if(o==orders.Last())
        {
            var player=Object.FindAnyObjectByType<RestaurantVirtualTraining.Player.FirstPersonController>();
            player.enabled=false;
            var view=Camera.main.transform;
            var pos=view.position;
            var rot=view.rotation;
            var target=first.Front.GetComponent<Collider>().bounds.center;
            view.position=target+new Vector3(.67f,.59f,0);
            view.LookAt(target);
            yield return new WaitForSecondsRealtime(.35f);
            ScreenCapture.CaptureScreenshot("Temp/compare.png");
            yield return new WaitForSecondsRealtime(.35f);
            view.SetPositionAndRotation(pos,rot);
            player.enabled=true;
            if(!AimAt(first.Front.name) || d.State!=TicketDesk.Phase.Match || f.SessionErrorCount!=1) yield break;
            Log("PASS wrong receipt blocked");
        }
        if(!AimAt(o.Front.name)) yield break;
        yield return null;
        if(!AimAt("Utensil rack")) yield break;
        yield return null;
        string bowl=o.Service.Guide.key;
        if(!AimAt(bowl)) yield break;
        yield return null;
        if(!AimAt(bowl)) yield break;
        yield return null;
        if(o==orders.Last())
        {
            if(!AimAt("Table code "+first.Table) || d.State!=TicketDesk.Phase.Deliver || f.SessionErrorCount!=2) yield break;
            Log("PASS wrong table blocked");
        }
        if(!AimAt("Table code "+o.Table)) yield break;
        yield return new WaitForSeconds(.52f);
        var p=o.Service.TablePosition;
        Shot("food"+o.Kitchen.table,p.x+.53f,p.z-.63f,p.x-.27f,p.z,1.1f);
    }
    Log("simultaneous meals="+orders.Count(o=>o.State==TicketDesk.Phase.Eating));
    for(int i=0;i<orders.Count;i++)
    {
        for(float t=0;t<65 && d.State!=TicketDesk.Phase.Clear;t+=Time.deltaTime) yield return null;
        if(d.State!=TicketDesk.Phase.Clear || !AimAt(d.Dining.Guide.key)) yield break;
        yield return null;
        if(!AimAt("Dish return")) yield break;
        yield return null;
        if(!AimAt(d.Dining.Guide.key)) yield break;
        yield return new WaitForSeconds(2);
    }
    Log("result="+f.CurrentScreen+" "+f.LastPassed+" "+f.LastResultSummary);
    f.RestartSession();
    yield return null;
    Log("restart="+string.Join(",",orders.Select(o=>o.Table+" "+o.Item.DisplayName+" "+o.State)));
    f.ShowMainMenu();
    Time.timeScale=1;
}
public static string Run(){
    var d=Object.FindAnyObjectByType<TicketDesk>();
    File.WriteAllText("Temp/front.txt","");
    Time.timeScale=5;
    d.flow.StartCoroutine(Front(d));
    return "started";
}
}
