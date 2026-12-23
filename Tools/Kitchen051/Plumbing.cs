using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using System.Linq;
using RestaurantVirtualTraining.Environment.Water;
using RestaurantVirtualTraining.Training.ChickenStock;
public static class Plumbing {
 const string Art="Assets/Art/Kitchen051/";
 static Transform Find(string n)=>Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t=>t.name==n);
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Material Finish(string name,Color color,Texture tex=null){
 var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.color=color;
 if(tex)m.mainTexture=tex;
 AssetDatabase.CreateAsset(m,Art+name+".mat");return m;}
 static void Zone(string name,Vector3 p,Vector3 size){
 var t=Find(name);t.position=p;t.rotation=Quaternion.identity;t.gameObject.layer=6;
 var b=t.GetComponent<BoxCollider>();b.isTrigger=true;b.center=Vector3.zero;b.size=size/t.lossyScale.x;
 }
 static void Set(Object o,string field,object value){
 var so=new SerializedObject(o);so.FindProperty(field).boxedValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
 public static string Run(){
 var scene=SceneManager.GetActiveScene();
 if(scene.isDirty||Application.isPlaying||!scene.name.StartsWith("KitchenFull")||GameObject.Find("WaterJets051"))return "skip";
 var root=new GameObject("WaterJets051");
 var stock=Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
 var boiler=Object.FindAnyObjectByType<WaterFillController>();
 var faucet=Object.FindAnyObjectByType<FaucetWaterInteractable>();
 var water=Finish("Jet",new Color(.53f,.83f,.94f));var glint=Finish("Glint",Color.white);
 foreach(bool soup in new[]{true,false}){
 var go=new GameObject(soup?"Stock jet":"Noodle jet");
 go.transform.parent=root.transform;go.transform.position=soup?V(.5168f,1.009f,-6.6406f):V(.625f,1.139f,-2.53f);
 var jet=go.AddComponent<FaucetJet>();jet.water=water;jet.glint=glint;
 if(soup)jet.stock=stock;else jet.boiler=boiler;
 jet.bottom=soup?.714f:.839f;jet.surface=Find(soup?"StockTankWaterSurface":"TankWaterSurface");
 }
 foreach(var n in new[]{"FaucetWaterStream","StockWaterStream","StockWaterStreamParticles"})Find(n).gameObject.SetActive(false);
 foreach(var o in new Component[]{stock,faucet}){
 var so=new SerializedObject(o);
 foreach(string n in o==stock?new[]{"waterStreamVisual","waterStreamParticles"}:new[]{"faucetWaterStream","streamParticles"})so.FindProperty(n).objectReferenceValue=null;
 so.ApplyModifiedPropertiesWithoutUndo();}
 Set(faucet,"displayName","煮面炉水龙头");
 Set(stock,"waterFillDuration",3.6f);Set(stock,"chickenMoveDuration",.72f);Set(stock,"basketMoveDuration",.66f);
 Set(stock,"cookDuration",8f);Set(stock,"lidMoveDuration",.72f);
 Zone("ChickenLoad_InteractionTrigger",V(.275f,1.034f,-6.91f),V(.32f,.18f,.19f));
 Zone("Faucet_InteractionTrigger",V(.55f,1.041f,-6.69f),V(.155f,.169f,.147f));
 Zone("ControlPanel_InteractionTrigger",V(.148f,.738f,-6.404f),V(.075f,.149f,.51f));
 Zone("StockLid_InteractionTrigger",V(.722f,1.087f,-6.369f),V(.133f,.31f,.39f));
 Zone("StockScoop_InteractionTrigger",V(.375f,.902f,-6.315f),V(.252f,.106f,.225f));
 Find("AromaticsBasket_Root").gameObject.layer=6;
 Find("AromaticsBasket_Root").GetComponent<BoxCollider>().isTrigger=true;
 Find("ChickenStagingPoint").position=Find("ChickenPrepVisualAnchor").position;
 Find("ChickenLoadTarget").position=V(.407f,.779f,-6.287f);
 Find("LadleScoopPose").position=V(.39f,.877f,-6.28f);
 Find("StockPowerIndicator").position=V(.156f,.742f,-6.575f);
 Find("StockHeatIndicator").position=V(.156f,.742f,-6.246f);
 var till=Find("Till");till.Rotate(Vector3.up,180,Space.World);
 var cards=Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(t=>t.name=="Table card").OrderBy(t=>t.position.z).ThenBy(t=>t.position.x).ToArray();
 foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(t=>t.name=="Table number"))t.gameObject.SetActive(false);
 int index=0;
 foreach(var t in cards){
 var q=GameObject.CreatePrimitive(PrimitiveType.Quad);q.name="Table code "+(++index);
 Object.DestroyImmediate(q.GetComponent<Collider>());q.transform.SetParent(root.transform);
 q.transform.position=t.position+Vector3.up*.001f;q.transform.rotation=Quaternion.Euler(90,90,0);q.transform.localScale=V(.143f,.1f,1);
 q.GetComponent<Renderer>().sharedMaterial=Finish("Code"+index,Color.white,AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Table"+index+".png"));
 t.localScale=V(.105f,.001f,.147f);}
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
 return "cards="+cards.Length+" till front="+(-Find("TouchDisplay").forward);
 }
}
