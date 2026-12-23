using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.BrothPreparation;

public static class Station {
 const string Dir="Assets/Art/Kitchen051/";
 static Transform area;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Transform T(string name)=>Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t=>t.name==name);
 static Material M(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Store050/"+name+".mat");
 static void Set(Object o,string field,object val){
    var so=new SerializedObject(o);var p=so.FindProperty(field);
    if(p.propertyType==SerializedPropertyType.ObjectReference)p.objectReferenceValue=(Object)val;else p.boxedValue=val;
    so.ApplyModifiedPropertiesWithoutUndo();
 }
 static void Trigger(Transform t,Vector3 size,Vector3 offset=default){
    t.gameObject.layer=6;if(!t.TryGetComponent<BoxCollider>(out var b))b=t.gameObject.AddComponent<BoxCollider>();
    b.size=size;b.center=offset;b.isTrigger=true;b.enabled=true;
 }
 static Transform Node(string n,Vector3 pos){
    var g=new GameObject(n).transform;g.parent=area;g.position=pos;return g;
 }
 static Transform Food(string n,Vector3 pos,Transform parent=null){
    var t=Node(n,pos);if(parent)t.parent=parent;
    t.gameObject.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+n+".asset");
    t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=finishes[n];return t;
 }
 static Transform Cube(string n,Vector3 p,Vector3 size,Material m,Transform parent=null,PrimitiveType type=PrimitiveType.Cube){
    var go=GameObject.CreatePrimitive(type);Object.DestroyImmediate(go.GetComponent<Collider>());
    go.name=n;go.transform.parent=parent?parent:area;go.transform.position=p;go.transform.localScale=size;
    go.GetComponent<Renderer>().sharedMaterial=m;return go.transform;
 }
 static void DisableChildren(Transform t){foreach(Transform c in t)c.gameObject.SetActive(false);}
 static void Stock(){
    var stock=Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
    var hen=T("WholeChicken_Blockout_01");
    DisableChildren(hen);
    var prep=V(.277f,1.016f,-6.916f);
    foreach(var t in new[]{hen,T("ChickenStagingPoint"),T("ChickenPrepVisualAnchor")})t.SetPositionAndRotation(prep,Quaternion.identity);
    T("ChickenLoadTarget").SetPositionAndRotation(V(.437f,.772f,-6.302f),Quaternion.Euler(0,90,0));
    Food("Hen",prep,hen).localRotation=Quaternion.Euler(0,90,0);
    var cooked=T("Visual_CookedChickenChunks");DisableChildren(cooked);
    foreach(var f in cooked.GetComponents<YeBrothFollowVisual>())f.enabled=false;
    cooked.SetPositionAndRotation(V(.42f,.833f,-6.295f),Quaternion.identity);
    Food("ChickenPieces",cooked.position,cooked).localScale=Vector3.one*1.44f;
    var basket=T("AromaticsBasket_Root");
    basket.GetComponent<ChickenStockBasketInteractableV2>().enabled=false;
    basket.GetComponent<BoxCollider>().enabled=false;
    foreach(Transform c in basket)if(c.name!="AromaticsIngredientSet_Blockout")c.gameObject.SetActive(false);
    DisableChildren(T("AromaticsIngredientSet_Blockout"));
    var tin=Food("SpiceTin",basket.position,basket);
    var lift=T("BasketLiftTarget");lift.position=V(.535f,.944f,-6.91f);
    T("BasketRestAnchor").position=V(.378f,.746f,-6.547f);
    var lid=Food("TinLid",tin.position+V(.068f,.068f,0),tin);
    var box=tin.gameObject.AddComponent<Infuser>();box.box=box;box.stock=stock;box.hinge=lid;box.container=tin;
    stock.infuser=box;EditorUtility.SetDirty(stock);
    Trigger(tin,V(.148f,.11f,.143f),V(0,.046f,0));
    Cube("Spice shelf",V(.445f,.966f,-7.015f),V(.512f,.017f,.086f),M("Inox"));
    for(int i=0;i<3;i++){
        var p=V(.19f+.118f*i,.993f,-7.009f);
        var food=Food(new[]{"Ginger","Garlic","Scallions"}[i],p);
        var add=food.gameObject.AddComponent<Infuser>();add.box=box;add.part=(Infuser.Part)(1+i);
        Trigger(food,V(.086f,.066f,.086f));
        if(i==0)box.ginger=food;else if(i==1)box.garlic=food;else box.scallion=food;
    }
    T("Stock prep ledge").localScale=V(.68f,.036f,.225f);
    T("StockWaterStreamParticles").gameObject.SetActive(false);
    T("StockLid_InteractionTrigger").position=V(.685f,1.063f,-6.39f);
    Set(stock,"lidClosedLocalEuler",V(0,-89,0));
 }
 static void Sauce(BrothPreparationController broth,Vector3 center){
    var pose=Node("Soup surface",center);
    for(int i=0;i<3;i++){
        var key=new[]{"Original","Tomato","Spicy"}[i];
        T("SeasoningPack_"+key).gameObject.SetActive(false);
        T("Visual_SeasoningPack_"+key+"_Sachet").gameObject.SetActive(false);
        var p=V(.564f,1.263f,-4.8f-.153f*i);
        var item=Node("Bin "+key,p);
        var g=item.gameObject.AddComponent<SachetMotion>();
        g.broth=broth;g.flavor=(BrothFlavorType)i;g.pot=pose;g.label=new[]{"土鸡汤料包","番茄料包","麻辣火锅料包"}[i];
        Trigger(item,V(.073f,.155f,.117f));
        g.packet=Food("Pouch",p);
        var color=new[]{"Amber","Red","Stock"}[i];
        var label=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        label.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Label"+i+".png");
        AssetDatabase.CreateAsset(label,Dir+"Bag"+i+".mat");
        var print=Cube("Print",p+V(-.0124f,0,0),V(.088f,.116f,1),label,g.packet,PrimitiveType.Quad);
        print.rotation=Quaternion.Euler(0,90,0);
        g.seal=Cube("Tear",p+V(0,.079f,0),V(.009f,.014f,.103f),M(color),g.packet);
        g.pour=Cube("Pour",p,Vector3.one*.01f,Mat("Flavor"+i,new[]{"CB8C3A","B22C15","842D17"}[i]),null,PrimitiveType.Cylinder);
        g.pour.gameObject.SetActive(false);
    }
 }
 static Transform Slices(Vector3 p){
    var group=Node("Two slices",p);
    Food("RoundSlice",p+V(-.024f,0,0),group);
    Food("RoundSlice",p+V(.019f,.009f,.005f),group);
    return group;
 }
 static void Kitchen(){
    var broth=Object.FindAnyObjectByType<BrothPreparationController>();
    Set(broth,"heatDurationSeconds",4f);
    var pot=broth.PotVisual;
    var station=T("BrothPot_Station");
    station.position=V(.268f,.897f,-5.554f);
    var center=station.position+Vector3.up*.098f;
    Sauce(broth,center);
    var pour=T("BrothPot_PourTrigger");pour.position=center;Trigger(pour,V(.19f,.115f,.19f));
    var induction=T("Induction_InteractTrigger");induction.position=V(.077f,.83f,-5.55f);Trigger(induction,V(.27f,.125f,.083f));
    T("LadlePourPose").position=center+Vector3.up*.16f;
    var ladle=T("BrothLadle_Station");ladle.position=V(.238f,1.103f,-5.248f);
    T("LadleRestAnchor").position=ladle.position;
    T("Ladle_InteractionTrigger").position=ladle.position;Trigger(T("Ladle_InteractionTrigger"),V(.126f,.247f,.12f));
    var hold=T("LadleHoldAnchor");hold.parent=T("PlayerCamera");hold.localPosition=V(.196f,-.159f,.426f);
    hold.localRotation=Quaternion.Euler(14,12,22);
    var garnish=Food("Garnishes",center);
    var tomatoes=Slices(center+V(-.021f,.005f,.028f));tomatoes.localScale=Vector3.one*.79f;
    foreach(string field in new[]{"greensVisual","tomatoVisual","quailEggVisual","woodEarVisual","beefVisual","porkVisual","chickenVisual"}){
        var prev=(GameObject)new SerializedObject(pot).FindProperty(field).objectReferenceValue;
        if(prev)prev.SetActive(false);
        Set(pot,field,null);
    }
    Set(pot,"greensVisual",garnish.gameObject);Set(pot,"tomatoVisual",tomatoes.gameObject);
    garnish.gameObject.SetActive(false);tomatoes.gameObject.SetActive(false);
    for(int i=0;i<3;i++){
        string model=new[]{"BeefRolls","Luncheon","ChickenPieces"}[i];
        var meat=Food(model,center+V(0,.026f,-.006f));meat.gameObject.SetActive(false);
        Set(pot,new[]{"beefVisual","porkVisual","chickenVisual"}[i],meat.gameObject);
        var choice=Object.FindObjectsByType<BrothMeatChoiceInteractable>(FindObjectsInactive.Include).First(m=>m.name=="Meat_"+new[]{"Beef","Pork","Chicken"}[i]);
        choice.gameObject.SetActive(false);
        var p=V(.569f,1.232f,-5.263f-i*.152f);
        var src=Food(model,p);src.rotation=Quaternion.Euler(0,90,0);Trigger(src,V(.116f,.095f,.116f));
        src.gameObject.AddComponent<BrothMeatChoiceInteractable>().Configure(broth,(BrothMeatType)i,new[]{"一份肥牛卷","两片午餐肉","土鸡块"}[i]);
    }
    var d=broth.TomatoDicing;
    d.WholeVisual.SetActive(false);d.DicedVisual.SetActive(false);
    var rest=Node("Fresh tomato",V(-1.759f,.971f,-4.245f));
    var board=Node("Slicing",V(-1.803f,.991f,-3.945f));
    var bin=Node("Garnish pan",V(-1.801f,.998f,-3.569f));
    var grip=Node("Tomato grip",Vector3.zero);grip.parent=T("PlayerCamera");grip.localPosition=V(.138f,-.154f,.39f);
    Cube("Cutting board",board.position-Vector3.up*.018f,V(.325f,.036f,.364f),M("Ivory"));
    Cube("Tray",bin.position-Vector3.up*.013f,V(.30f,.024f,.286f),M("Inox"));
    var veg=Food("Garnishes",bin.position+V(0,0,-.064f));
    T("SharedToppings_Visual").gameObject.SetActive(false);
    var trig=T("SharedToppings_Trigger");trig.position=bin.position;Trigger(trig,V(.275f,.12f,.25f));
    var whole=Food("VineTomato",rest.position);
    Trigger(whole,V(.114f,.108f,.112f),Vector3.up*.048f);
    whole.gameObject.AddComponent<TomatoDicingInteractable>().Configure(d,broth,TomatoDicingInteractable.StationRole.WholeTomato,"鲜番茄");
    foreach(bool isBoard in new[]{true,false}){
        var t=T(isBoard?"Tomato_WorkbenchBoard":"Tomato_GarnishContainer");
        t.position=isBoard?board.position:bin.position;Trigger(t,V(.275f,.119f,.25f));
    }
    var slices=Slices(rest.position);slices.gameObject.SetActive(false);
    d.knife=Food("ChefKnife",board.position);d.knife.gameObject.SetActive(false);
    d.Configure(whole.gameObject,slices.gameObject,rest,grip,board,bin,broth);EditorUtility.SetDirty(d);
    var display=area.gameObject.AddComponent<TrayVisual>();display.broth=broth;display.vegetables=veg.gameObject;display.tomato=slices.gameObject;
 }
 public static string Run(){
    var sc=SceneManager.GetActiveScene();
    if(sc.isDirty||Application.isPlaying||!sc.name.StartsWith("KitchenFull")||GameObject.Find("Ingredients051"))return "skip";
    Import();area=new GameObject("Ingredients051").transform;
    Stock();Kitchen();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(sc);
    return "ready";
 }
     #pragma warning disable CS0649 // Fields populated from Blender via JSON
    [System.Serializable] class Kit { public Item[] items; }
    [System.Serializable] class Item { public string name; public float[] vertices; public Group[] groups; }
    [System.Serializable] class Group { public string material,color; public int[] indices; }
    #pragma warning restore CS0649
    static Dictionary<string,Material> mats=new Dictionary<string,Material>();
    static Dictionary<string,Material[]> finishes=new Dictionary<string,Material[]>();
    static Material Mat(string name,string hex,float metal=0,float gloss=.27f,string tex=null,bool graphic=false,int crop=-1) {
        if(mats.TryGetValue(name,out var got))return got;
        string path=Dir+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader=Shader.Find(graphic?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit");
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        m.SetColor("_BaseColor",color);
        if(!graphic){m.SetFloat("_Smoothness",gloss);m.SetFloat("_Metallic",metal);}
        if(tex!=null){
            m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+tex);
            if(!m.mainTexture)throw new System.Exception(tex);
            if(crop>=0){m.mainTextureScale=new Vector2(.487f,.482f);m.mainTextureOffset=new Vector2(.006f+crop%2*.5f,.009f+(1-crop/2)*.5f);}
        }
        EditorUtility.SetDirty(m);
        return mats[name]=m;
    }
    static void Import(){
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var kit=Newtonsoft.Json.JsonConvert.DeserializeObject<Kit>(File.ReadAllText("Temp/food051.json"));
        foreach(var it in kit.items){
            string path=Dir+it.name+".asset";
            var me=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!me){me=new Mesh();me.name=it.name;AssetDatabase.CreateAsset(me,path);}
            me.Clear();me.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            var verts=new Vector3[it.vertices.Length/3];
            for(int i=0;i<verts.Length;i++)verts[i]=V(it.vertices[3*i],it.vertices[3*i+1],it.vertices[3*i+2]);
            me.vertices=verts;me.subMeshCount=it.groups.Length;
            var set=new List<Material>();
            for(int i=0;i<it.groups.Length;i++){
                var g=it.groups[i];me.SetTriangles(g.indices,i);
                float metal=g.material=="Inox"?.62f:g.material=="Chrome"?.8f:0;
                float gloss=metal>0?.48f:g.material=="Glass"?.83f:g.material=="Ceramic"?.56f:.26f;
                set.Add(Mat(g.material,g.color,metal,gloss));
            }
            me.RecalculateNormals();me.RecalculateBounds();EditorUtility.SetDirty(me);finishes[it.name]=set.ToArray();
        }
    }
}


