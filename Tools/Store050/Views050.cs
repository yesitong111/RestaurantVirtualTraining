using UnityEngine;
using System.IO;
using System.Linq;
public static class Views050 {
public static string Run(){
 Physics.SyncTransforms();
 File.WriteAllLines("Temp/cols050.txt",Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude).Where(c=>c.enabled && !c.isTrigger).Select(c=>c.name+" "+c.bounds.center.ToString("F2")+" "+c.bounds.size.ToString("F2")));
 Shot("staff",.25f,-1.87f,1.13f,-2.28f,1.21f); Shot("front",1.1f,-13.2f,1.1f,-8.4f,1.55f);
 Shot("hall",2.13f,-8.14f,2.24f,-3,1.26f);
 Shot("pos",3.36f,-2.02f,1.4f,-3.12f,1.41f);
 Shot("wash",-.45f,-.5f,-.3f,2.55f,1.2f);
 Shot("cook",-.77f,-1.69f,-.6f,-5.7f,1.16f);
 Shot("back",-.54f,-5.74f,-2,-3.62f,1.2f);
 return "done";
}
static void Shot(string name,float x,float z,float tx,float tz,float ty){
 var go=new GameObject("AuditCamera");var c=go.AddComponent<Camera>();
 c.transform.position=new Vector3(x,1.57f,z);c.transform.LookAt(new Vector3(tx,ty,tz));
 c.fieldOfView=64;c.nearClipPlane=.025f;
 var rt=RenderTexture.GetTemporary(960,540,24);var old=RenderTexture.active;
 var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
 try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,960,540),0,0);
 File.WriteAllBytes("Temp/"+name+"050.jpg",tex.EncodeToJPG(92));}
 finally{RenderTexture.active=old;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);}
}
}

