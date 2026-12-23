using UnityEngine;
using System.IO;
public static class Close051 {
public static string Run(){
 Shot("tools",-.35f,-5.341f,.31f,-5.342f,.97f);
 Shot("raw",-.315f,-6.849f,.31f,-6.82f,1.022f);
 Shot("cashier",1.68f,-2.26f,1.13f,-2.23f,1.23f);
 Shot("thermal",.171f,-4.48f,.43f,-4.47f,1.422f);
 Shot("meat",.072f,-5.438f,.57f,-5.41f,1.24f);
 Shot("order",-.472f,-4.885f,.46f,-4.886f,1.402f);
 Shot("chicken",-.24f,-6.40f,.45f,-6.41f,.86f);
 Shot("noodle",-.08f,-2.55f,.52f,-2.53f,.90f);
 Shot("broth",-.32f,-5.06f,.41f,-5.11f,1.21f);
 Shot("board",-1.12f,-3.7f,-1.9f,-3.75f,1.01f);
 return "done";
}static void Shot(string name,float x,float z,float tx,float tz,float ty){
 var go=new GameObject("AuditCamera");var c=go.AddComponent<Camera>();
 c.transform.position=new Vector3(x,1.53f,z);c.transform.LookAt(new Vector3(tx,ty,tz));
 c.fieldOfView=52;c.nearClipPlane=.025f;
 var rt=RenderTexture.GetTemporary(768,432,24);var old=RenderTexture.active;
 var tex=new Texture2D(768,432,TextureFormat.RGB24,false);
 try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,768,432),0,0);
 File.WriteAllBytes("Temp/"+name+"051.jpg",tex.EncodeToJPG(92));}
 finally{RenderTexture.active=old;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);}
}
}




