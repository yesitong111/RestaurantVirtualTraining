using UnityEngine;
using System.Linq;
using System.Collections.Generic;
using RestaurantVirtualTraining.UI.TrainingApp;
var root=Object.FindAnyObjectByType<TicketDesk>().Closing.Model;
var sb=new System.Text.StringBuilder();
var blocks=new HashSet<string>();
var points=new[]{new Vector3(.478f,0,-.46f),new Vector3(.48f,0,-1.42f),new Vector3(2.253f,0,-1.42f),new Vector3(2.251f,0,-3.52f),new Vector3(2.251f,0,-5.62f),new Vector3(2.14f,0,-7.72f),new Vector3(2.12f,0,-9.55f)};
int count=0;
for(int j=1;j<points.Length;j++){
    int samples=Mathf.CeilToInt((points[j]-points[j-1]).magnitude/.025f);
    for(int i=0;i<=samples;i++){
        var pos=Vector3.Lerp(points[j-1],points[j],i/(float)samples);
        // Includes the turn circle of a bin with two projecting handles.
        var sides=Physics.OverlapCapsule(pos+Vector3.up*.361f,pos+Vector3.up*.37f,.279f,~0,QueryTriggerInteraction.Ignore);
        foreach(var x in sides)if(!x.GetComponent<CharacterController>())blocks.Add(x.name);
        count++;
    }
}
sb.AppendLine("Cart sweep "+count+" samples. Blockers "+blocks.Count+" "+string.Join(", ",blocks));
var covers=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Grate"||t.name=="Grate(Clone)").ToArray();
sb.AppendLine("Gully "+covers.Length+" sections. Pitch "+Mathf.Abs(covers[1].position.z-covers[0].position.z));
foreach(var key in new[]{"Broom","Hall mop","Galley mop","Pan","Wringer","Coil","Reel","Jet","Kettle","Front cover","Rear cover","Spider","Dipper","Spice mesh","Poached hen","Rest"}){
    var t=root.Find(key)??GameObject.Find(key)?.transform;
    if(!t)continue;
    var parts=t.GetComponentsInChildren<Renderer>(true);
    var b=parts[0].bounds;
    foreach(var r in parts)b.Encapsulate(r.bounds);
    sb.AppendLine(key+" "+b.center.ToString("F3")+" "+b.size.ToString("F3"));
}
System.IO.File.WriteAllText("Temp/Geometry.txt",sb.ToString());
return sb.ToString();
