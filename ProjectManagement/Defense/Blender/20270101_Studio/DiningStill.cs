// Run in a front service session, alongside the original POS PlayTest coroutine.
using UnityEngine;
using System.Collections;
using System.Linq;
using RestaurantVirtualTraining.UI.TrainingApp;
var desk=Object.FindAnyObjectByType<TicketDesk>();
IEnumerator Photograph()
{
    float start=Time.time;
    var seen=new System.Collections.Generic.HashSet<int>();
    while(Time.time<start+170 && desk.flow.IsSessionActive && seen.Count<3)
    {
        yield return null;
        if(desk.State!=TicketDesk.Phase.Deliver || seen.Contains(desk.Table)) continue;
        var number=desk.Table;
        var table=desk.Shift.Current.Service.TablePosition;
        seen.Add(number);
        var forward=number==9?Vector3.left:number>=7?Vector3.forward:Vector3.right;
        var right=Vector3.Cross(Vector3.up,forward);
        for(int i=0;i<2;i++){
            yield return new WaitForSeconds(i==0?.67f:.59f);
            var camera=new GameObject("Dining still").AddComponent<Camera>();
            var rt=new RenderTexture(1440,900,24);
            camera.targetTexture=rt;
            camera.transform.position=table+forward*.31f+right*.95f+Vector3.up*.54f;
            camera.transform.LookAt(table-forward*.26f+Vector3.up*.32f);
            camera.fieldOfView=76;
            camera.nearClipPlane=.03f;
            camera.Render();
            var prior=RenderTexture.active;
            RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            System.IO.File.WriteAllBytes("G:/pg102/Wide"+number+"-"+i+".jpg",tex.EncodeToJPG(94));
            RenderTexture.active=prior;
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
desk.StartCoroutine(Photograph());
