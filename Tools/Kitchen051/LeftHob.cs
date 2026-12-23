using UnityEngine;
using UnityEditor;
using System.Linq;
using RestaurantVirtualTraining.Training.BrothPreparation;
public class LeftHob {
 const string Dir="Assets/Art/Kitchen051/";
 static Transform T(string name)=>Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t=>t.name==name);
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Material Mat(string name,string shader,Color color){
    var m=new Material(Shader.Find(shader));m.color=color;
    AssetDatabase.CreateAsset(m,Dir+name+".mat"); return m;
 }
 public static string Run(){
    var pot=Object.FindAnyObjectByType<BrothPotVisualController>();
    if(Application.isPlaying||!pot||pot.transfer)return "skip";
    var stock=Mat("ClearStock","Kitchen/Simmer",new Color(.95f,.67f,.24f,.73f));
    var stream=Mat("Pour","Universal Render Pipeline/Particles/Unlit",Color.white);
    var transfer=pot.gameObject.AddComponent<SoupTransfer>();
    pot.transfer=transfer;transfer.ribbon=stream;
    var station=T("BrothPot_Station");
    var home=V(.316f,.89038f,-4.685f);
    station.position=home;
    var pan=new GameObject("Saucepan").transform;
    pan.position=home;pan.SetParent(station,true);
    transfer.pan=pan;
    var model=T("BrothPot_Model");model.SetParent(pan,true);
    var bottom=T("Stock pot base");bottom.SetParent(pan,true);bottom.position=home+Vector3.up*.0045f;
    pan.localScale=Vector3.one*.72f;
    pan.rotation=Quaternion.Euler(0,0,1.19f);
    T("LadlePourPose").position=home+V(0,.217f,-.084f);
    T("BrothPot_PourTrigger").position=home+Vector3.up*.068f;
    T("Induction_InteractTrigger").position=V(.078f,.818f,-4.685f);
    var op=new SerializedObject(pot);
    var names=new[]{"greensVisual","tomatoVisual","beefVisual","porkVisual","chickenVisual"};
    transfer.toppings=names.Select(n=>((GameObject)op.FindProperty(n).objectReferenceValue).transform).ToArray();
    var offsets=new[]{V(0,.066f,0),V(-.019f,.071f,.021f),V(-.021f,.067f,-.029f),V(-.016f,.067f,-.031f),V(-.02f,.068f,-.03f)};
    for(int i=0;i<names.Length;i++){
        var food=transfer.toppings[i];food.position=home+offsets[i];food.localScale*=i==0?.78f:.74f;
    }
    T("Soup surface").position=home+Vector3.up*.072f;
    foreach(var n in new[]{"FX_Steam","FX_Bubbles"}){
        var ps=(ParticleSystem)op.FindProperty(n=="FX_Steam"?"steamParticles":"bubbleParticles").objectReferenceValue;
        if(ps){ps.transform.position=home+Vector3.up*.071f;var shape=ps.shape;shape.radius=.06f;}
    }
    transfer.ladle=T("LadleVisualRoot");transfer.spoonLiquid=T("LadleLiquid");
    transfer.surface=T("BrothLiquidSurface");
    var bowl=Object.Instantiate(transfer.surface,T("ServingBowl_Root"));bowl.name="Bowl soup";transfer.bowlSurface=bowl;
    foreach(var t in new[]{transfer.surface,bowl,T("StockTankWaterSurface"),transfer.spoonLiquid}){
        var r=t.GetComponent<Renderer>();r.enabled=true;r.sharedMaterial=stock;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        EditorUtility.SetDirty(r);
    }
    bowl.position=V(.42f,.912f,-3.58f);bowl.gameObject.SetActive(false);
    EditorUtility.SetDirty(pot);EditorUtility.SetDirty(transfer);
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(station.gameObject.scene);
    return pan.position+" "+transfer.surface.name+" "+stock.shader.isSupported+" "+string.Join(" ",transfer.toppings.Select(t=>t.name));
 }
}
