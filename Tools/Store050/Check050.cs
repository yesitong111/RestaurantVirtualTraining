using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
public static class Check050{
    static readonly string[] Tests={"ChickenStockFlowAutoTestV2","BrothFlowAutoTest","NoodleFlowAutoTest","OrderCompletionAutoTest"};
    public static string Geometry(){
        Physics.SyncTransforms();
        var problems=new HashSet<string>();
        var route=new[]{new Vector3(1.96f,0,-9.83f),new Vector3(1.96f,0,-8.14f),new Vector3(2.13f,0,-7.57f),
            new Vector3(2.13f,0,-1.42f),new Vector3(-.72f,0,-1.42f),new Vector3(-.72f,0,-6.63f),
            new Vector3(-.72f,0,1.65f),new Vector3(.21f,0,1.65f)};
        int samples=0;
        for(int i=1;i<route.Length;i++){
            int n=Mathf.CeilToInt(Vector3.Distance(route[i-1],route[i])/.05f);
            for(int j=0;j<=n;j++){
                var p=Vector3.Lerp(route[i-1],route[i],(float)j/n);samples++;
                foreach(var c in Physics.OverlapCapsule(p+Vector3.up*.39f,p+Vector3.up*1.59f,.30f,~0,QueryTriggerInteraction.Ignore))
                    if(c.name!="Player")problems.Add(c.name);
                if(!Physics.Raycast(p+Vector3.up*.14f,Vector3.down,.21f,~0,QueryTriggerInteraction.Ignore))problems.Add("floor gap "+p);
            }
        }
        var screen=GameObject.Find("TouchDisplay").transform;
        var from=new Vector3(2.12f,1.57f,-2.23f);
        var hit=Physics.Raycast(from,screen.position-from,out var target,1.5f,~0,QueryTriggerInteraction.Collide)?target.collider.name:"miss";
        var missing=GameObject.Find("Store_V050").GetComponentsInChildren<MeshRenderer>().Count(r=>!r.GetComponent<MeshFilter>().sharedMesh||r.sharedMaterials.Any(m=>!m||!m.shader.isSupported));
        return "samples="+samples+" obstacles="+string.Join(",",problems.Take(8))+" cashier ray="+hit+" missing meshes/materials="+missing;
    }
    public static string PlayTests(){
        if(!Application.isPlaying)return "Needs Play Mode";
        var hosts=Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
        var units=Tests.Select(n=>hosts.FirstOrDefault(m=>m&&m.GetType().Name==n)).ToArray();
        var info=string.Join(", ",units.Select((u,i)=>Tests[i]+"="+(u?u.gameObject.activeInHierarchy.ToString():"absent")));
        if(units.All(t=>t&&t.gameObject.activeInHierarchy)){
            File.WriteAllText("Temp/tests050.txt","");
            units[0].StartCoroutine(Sequence(units));
        }
        return info;
    }
    static IEnumerator Sequence(MonoBehaviour[] units){
        foreach(var u in units){
            var t=u.GetType();
            File.AppendAllText("Temp/tests050.txt",t.Name+" started\n");
            yield return (IEnumerator)(t.GetMethod("RunAll")??t.GetMethod("RunFlow")).Invoke(u,null);
            File.AppendAllText("Temp/tests050.txt",t.Name+" passed="+t.GetProperty("LastPassed").GetValue(u)+"\n"+t.GetProperty("LastReport").GetValue(u)+"\n");
            yield return null;
        }
    }
}
