using UnityEngine;
using System.Linq;
using System.IO;
using UnityEditor;
public static class Survey050{
public static string Run(){
var lines=new System.Collections.Generic.List<string>();
foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude)){
var rr=t.GetComponentsInChildren<Renderer>().Where(x=>x.enabled&&x is MeshRenderer).ToArray();
if(rr.Length==0)continue;
var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);
var mat=rr[0].sharedMaterial;
lines.Add(string.Join("/",t.GetComponentsInParent<Transform>().Reverse().Select(q=>q.name))+"|"+b.center.ToString("F2")+" "+b.size.ToString("F2")+" "+(mat?mat.name:"")+" "+rr.Length);}
File.WriteAllLines("Temp/survey050.txt",lines);
return string.Join("\n",Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Take(14).Select(l=>l.name+" "+l.type+" "+l.intensity+" "+l.transform.position));}}
