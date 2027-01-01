using UnityEngine;
using UnityEngine.UI;
using System.IO;
void Click(string id)=>GameObject.Find(id).GetComponent<Button>().onClick.Invoke();
if (!GameObject.Find("DemoSeek")) Click("OpenDemos");
var seek=GameObject.Find("DemoSeek").GetComponent<Slider>();
var cam=GameObject.Find("ProcedureCamera").GetComponent<Camera>();
var rt=cam.targetTexture;
var prior=RenderTexture.active;
var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
try{
    foreach (var id in new[]{"Serve","Place","Order","Wipe","Sort","Clear","Wash","Stock","Basket"}){
        Click("Demo"+id);
        Click("DemoPlay");
        var dir="G:/pg102/final/"+id;
        Directory.CreateDirectory(dir);
        for (int j=0;j<540;j++){
            seek.value=j/30f;
            cam.Render();
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
            File.WriteAllBytes(dir+"/"+j.ToString("000")+".jpg",tex.EncodeToJPG(92));
        }
    }
} finally {RenderTexture.active=prior;Object.DestroyImmediate(tex);}
return "Captured";
