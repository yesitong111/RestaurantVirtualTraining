using System.Linq;
using UnityEngine;
using RestaurantVirtualTraining.UI.TrainingApp;
using System.Reflection;
var g=new DiningGuest(Object.FindAnyObjectByType<TicketDesk>(),Object.Instantiate(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t=>t.name=="QR phone")),new GameObject("Test noodles").transform);
object Get(string n)=>typeof(DiningGuest).GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(g);
var actor=(Transform)Get("actor");
var phone=(Transform)Get("phone");
actor.gameObject.SetActive(true);
var sk=actor.GetComponentInChildren<SkinnedMeshRenderer>();
var mesh=new Mesh();
var sticks=Object.Instantiate(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t=>t.name=="Paired chopsticks"));
sticks.gameObject.SetActive(true);
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
var log=new System.Text.StringBuilder();
foreach(int num in Enumerable.Range(1,9)){
    var table=Object.FindObjectsByType<TicketPoint>(FindObjectsInactive.Include).First(t=>t.table==num && t.kind==TicketPoint.Kind.Customer).transform.position;
    g.Enter(table,num,true).MoveNext();
    actor.position=(Vector3)Get("seat");
    actor.rotation=Quaternion.LookRotation((Vector3)Get("forward"));
    var box=Object.FindObjectsByType<Renderer>().First(t=>t.name=="table-square-2_2"&& Vector3.Distance(t.bounds.center,table)<.08f).bounds;
    var pad=Object.FindObjectsByType<Renderer>().Where(t=>t.name=="SeatPad_V051").OrderBy(t=>Vector3.Distance(t.bounds.center,actor.position)).First().bounds;
    var path=(System.Collections.Generic.List<Vector3>)Get("path");
    var motion=typeof(DiningGuest).GetMethod("SeatPose",flags);
    int tableHits=0,padHits=0;
    float bottom=1f;
    foreach(bool rising in new[]{false,true}){
        var outside=Quaternion.LookRotation((path.Last()-path[path.Count-2])*(rising?-1:1));
        for(int frame=0;frame<=40;frame++){
            motion.Invoke(g,new object[]{rising?1-frame/40f:frame/40f,outside});
            sk.BakeMesh(mesh,true);
            foreach(var local in mesh.vertices){
                var v=sk.transform.TransformPoint(local);
                bottom=Mathf.Min(bottom,v.y);
                if(box.Contains(v))tableHits++;
                if(pad.Contains(v))padHits++;
            }
        }
    }
    log.AppendLine($"Seat {num} table {tableHits} stool {padHits} min height {bottom:F4}");
    actor.position=(Vector3)Get("seat");
    actor.rotation=Quaternion.LookRotation((Vector3)Get("forward"));
    phone.gameObject.SetActive(true);
    phone.localScale=Vector3.one;
    for(int i=0;i<=61;i++){
        bool eating=i>20;
        phone.gameObject.SetActive(!eating);
        sticks.gameObject.SetActive(eating);
        if(eating)
            g.Eat((i-21)*.05f,sticks,table-(Vector3)Get("forward")*(num==9?.12f:.19f));
        else typeof(DiningGuest).GetMethod("Pose",flags).Invoke(g,new object[]{1f,i*.05f,0f});
        sk.BakeMesh(mesh,true);
        var verts=mesh.vertices.Select(v=>sk.transform.TransformPoint(v)).ToArray();
        var b=new Bounds(verts[0],Vector3.zero);
        foreach(var v in verts)b.Encapsulate(v);
        if((i==20||i==27||i==44) && num==4){
            var lens=new GameObject("GuestCheck").AddComponent<Camera>();
            var rt=new RenderTexture(800,840,24);
            lens.targetTexture=rt;
            lens.transform.position=actor.position+(i==20?new Vector3(.53f,1.2f,1.50f):new Vector3(1.12f,1.33f,-1.18f));
            lens.transform.LookAt(actor.position+new Vector3(.13f,.84f,0));
            lens.nearClipPlane=.05f;
            // Multiple poses per frame. Render the current baked vertices instead of the first cached skin.
            var snapshot=new GameObject("Pose").AddComponent<MeshFilter>();
            snapshot.transform.SetPositionAndRotation(sk.transform.position,sk.transform.rotation);
            snapshot.sharedMesh=mesh;
            snapshot.gameObject.AddComponent<MeshRenderer>().sharedMaterial=sk.sharedMaterial;
            sk.enabled=false;
            lens.Render();
            sk.enabled=true;
            Object.DestroyImmediate(snapshot.gameObject);
            var prev=RenderTexture.active;
            RenderTexture.active=rt;
            var shot=new Texture2D(800,840,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,800,840),0,0);
            System.IO.File.WriteAllBytes("G:/pg102/Guest"+i+".png",shot.EncodeToPNG());
            RenderTexture.active=prev;
            Object.DestroyImmediate(lens.gameObject);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(shot);
        }
        if(eating)log.AppendLine($"{num} eat {(i-21)*.05f} table hits {verts.Count(v=>box.Contains(v))} pad hits {verts.Count(v=>pad.Contains(v))}");
        else log.AppendLine($"{num} scan {i*.05f} bounds {b.center:F3} {b.size:F3} table hits {verts.Count(v=>box.Contains(v))} pad hits {verts.Count(v=>pad.Contains(v))} device hits {verts.Count(v=>Mathf.Abs(phone.InverseTransformPoint(v).x)<.038f&&Mathf.Abs(phone.InverseTransformPoint(v).y)<.074f&&Mathf.Abs(phone.InverseTransformPoint(v).z)<.009f)} phone {phone.position:F3}");
    }
}
Object.DestroyImmediate(sticks.gameObject);Object.DestroyImmediate(actor.gameObject);Object.DestroyImmediate(phone.gameObject);Object.DestroyImmediate(((Transform)Get("noodles")).gameObject);Object.DestroyImmediate(mesh);g.Dispose();
return log.ToString();
