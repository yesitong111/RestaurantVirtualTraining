using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using RestaurantVirtualTraining.Training.ChickenStock;
public class Contact {
 static Transform root;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Transform T(string n)=>Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t=>t.name==n);
 static Material M(string n)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Kitchen051/"+n+".mat");
 static Transform Part(string n,Vector3 p,Vector3 size,string mat="Inox",Transform parent=null,PrimitiveType kind=PrimitiveType.Cube){
    var g=GameObject.CreatePrimitive(kind);Object.DestroyImmediate(g.GetComponent<Collider>());g.name=n;
    g.GetComponent<Renderer>().sharedMaterial=M(mat);
    var t=g.transform;t.SetParent(parent?parent:root,false);t.localPosition=p;t.localScale=size;return t;
 }
 static void Seat(Transform t,float y){
    var r=t.GetComponent<Renderer>();t.position+=Vector3.up*(y-r.bounds.min.y);
 }
 static void Dish(Vector3 p,float w,float d,float h){
    Part("Tray base",p+Vector3.up*.004f,V(w,.008f,d));
    foreach(int side in new[]{-1,1}){
        Part("Tray edge",p+V(side*(w-.004f)/2,h/2,0),V(.004f,h,d));
        Part("Tray edge",p+V(0,h/2,side*(d-.004f)/2),V(w,h,.004f));
    }
 }
 static void Bowl(Transform t){
    var points=new List<Vector3>();var faces=new List<int>();
    var rings=new[]{V(0,-.045f,0),V(.019f,-.045f,0),V(.034f,-.039f,0),V(.047f,-.024f,0),V(.052f,-.006f,0),V(.0525f,0,0),V(.050f,.0004f,0),V(.049f,-.006f,0),V(.044f,-.023f,0),V(.032f,-.036f,0),V(.018f,-.042f,0),V(0,-.042f,0)};
    for(int j=0;j<rings.Length;j++)for(int i=0;i<56;i++){
        points.Add(Quaternion.Euler(0,i*360f/56,0)*rings[j]);
        if(j==0)continue;
        int a=(j-1)*56+i,b=(j-1)*56+(i+1)%56;
        faces.AddRange(new[]{a,b,b+56,a,b+56,a+56});
    }
    var mesh=new Mesh{name="LadleCup"};mesh.SetVertices(points);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
    AssetDatabase.CreateAsset(mesh,"Assets/Art/Kitchen051/LadleCup.asset");
    var g=Part("Ladle cup",Vector3.zero,Vector3.one,"Chrome",t);
    g.GetComponent<MeshFilter>().sharedMesh=mesh;
    var a0=V(-.048f,-.012f,0);var end=V(-.322f,.128f,0);
    for(int i=0;i<2;i++){
        var a=Vector3.Lerp(a0,end,i==0?0:.55f);var b=Vector3.Lerp(a0,end,i==0?.59f:1);
        var r=i==0?.014f:.024f;
        var rod=Part("Spoon shaft",(a+b)*.5f,V(r,(a-b).magnitude/2,r),i==0?"Chrome":"ABS",t,PrimitiveType.Cylinder);
        rod.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
    }
 }
 public static string Refine(){
    root=T("Utensil supports");
    if(Application.isPlaying||GameObject.Find("Stock pot base"))return "skip";
    var spoon=Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothLadleController>();
    var stream=Part("Stock ribbon",V(.249f,1.042f,-5.527f),V(.012f,.064f,.012f),"Flavor0",null,PrimitiveType.Cylinder);
    stream.gameObject.SetActive(false);
    var so=new SerializedObject(spoon);so.FindProperty("pourStream").objectReferenceValue=stream.gameObject;
    so.FindProperty("moveDuration").floatValue=.275f;so.ApplyModifiedPropertiesWithoutUndo();
    Part("Stock pot base",V(.268f,.894f,-5.554f),V(.255f,.0045f,.255f),"Inox",null,PrimitiveType.Cylinder);
    foreach(string n in new[]{"BeefRolls","Luncheon","ChickenPieces"}){
        var t=Object.FindObjectsByType<Transform>().First(x=>x.name==n&&x.position.y>1.2f);
        t.localScale*=.78f;t.position+=Vector3.right*(.596f-t.GetComponent<Renderer>().bounds.center.x);Seat(t,1.210f);
    }
    foreach(var p in Object.FindObjectsByType<RestaurantVirtualTraining.Training.BrothPreparation.SachetMotion>()){
        p.packet.position+=Vector3.right*.03f;Seat(p.packet,1.2052f);
        p.transform.position=p.packet.position;
    }
    T("Spoon rest").localScale=V(.015f,.134f,.045f);
    T("LadleHoldAnchor").localRotation=Quaternion.Euler(0,-117,15);
    var tray=T("Ladle cup");return tray.position+" "+T("LadleLiquid").GetComponent<Renderer>().sharedMaterial.color;
 }
 public static string Cover(){
    root=T("Utensil supports");
    if(Application.isPlaying||GameObject.Find("Prep hinge"))return "skip";
    var stock=Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
    var tray=Object.FindObjectsByType<Transform>().Where(t=>t.name=="Tray edge"&&t.position.z< -6);
    foreach(var t in tray){
        var dim=t.localScale;dim.y=.141f;t.localScale=dim;
        t.position=V(t.position.x,.941f+dim.y*.5f,t.position.z);
    }
    var lid=new GameObject("Prep hinge").transform;lid.parent=root;lid.position=V(.293f,1.082f,-6.977f);
    Part("Tray cover",V(0,.003f,.093f),V(.422f,.006f,.19f),"Inox",lid);
    Part("Grip",V(0,.027f,.146f),V(.114f,.012f,.017f),"ABS",lid);
    foreach(int sign in new[]{-1,1}){
        Part("Grip end",V(.05f*sign,.014f,.146f),V(.013f,.021f,.017f),"ABS",lid);
        Part("Steel hinge",V(.153f*sign,0,0),V(.016f,.032f,.016f),"Chrome",lid,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
    }
    var box=Object.FindObjectsByType<Infuser>().First(i=>i.part==Infuser.Part.Lid);
    foreach(var t in new[]{box.ginger,box.garlic,box.scallion,T("Spice shelf")})t.position-=Vector3.forward*.078f;
    foreach(var pin in Object.FindObjectsByType<Transform>().Where(t=>t.name=="Shelf pin"))pin.position-=Vector3.forward*.078f;
    var ledge=T("Stock prep ledge");ledge.position-=Vector3.forward*.046f;ledge.localScale+=Vector3.forward*.092f;
    var so=new SerializedObject(stock);so.FindProperty("prepLid").objectReferenceValue=lid;so.ApplyModifiedPropertiesWithoutUndo();
    var hit=T("ChickenLoad_InteractionTrigger");hit.position=V(.293f,1.033f,-6.884f);
    hit.rotation=Quaternion.identity;hit.GetComponent<BoxCollider>().size=V(.406f,.162f,.184f);
    return box.ginger.position+" "+hit.position;
 }
 public static string Clearance(){
    if(Application.isPlaying)return "skip";
    root=T("Utensil supports");
    var box=Object.FindObjectsByType<Infuser>().First(i=>i.part==Infuser.Part.Lid);
    var delta=V(0,.221f,.126f);
    foreach(var t in new[]{box.ginger,box.garlic,box.scallion,T("Spice shelf")})t.position+=delta;
    foreach(var pin in Object.FindObjectsByType<Transform>().Where(t=>t.name=="Shelf pin")){
        pin.position=V(pin.position.x,1.163f,-7.023f);
        pin.localScale=V(.012f,.444f,.012f);
        Part("Cantilever",V(pin.position.x,1.38f,-6.987f),V(.014f,.015f,.081f));
    }
    var ledge=T("Stock prep ledge");ledge.position=V(.321f,.923f,-6.914f);ledge.localScale=V(.724f,.036f,.247f);
    T("LadleScoopPose").position=V(.402f,.858f,-6.423f);
    T("StockTankWaterSurface").GetComponent<Renderer>().receiveShadows=false;
    return T("Spice shelf").position.ToString();
 }
 public static string Run(){
    if(Application.isPlaying||GameObject.Find("Utensil supports"))return "skip";
    root=new GameObject("Utensil supports").transform;
    var box=Object.FindObjectsByType<Infuser>().First(i=>i.part==Infuser.Part.Lid);
    foreach(var a in new[]{box.ginger,box.garlic,box.scallion}){
        a.position=V(a.position.x,a.position.y,-7.005f);Seat(a,1.1835f);
    }
    var ledge=T("Stock prep ledge");ledge.localScale=V(.724f,.036f,.262f);ledge.position=V(.321f,.923f,-6.912f);
    foreach(float x in new[]{.045f,.576f})Part("Prep support",V(x,.48f,-6.94f),V(.037f,.85f,.038f));
    Dish(V(.293f,.941f,-6.884f),.419f,.186f,.035f);
    var hen=T("Hen");hen.localScale*=.89f;Seat(hen,.9492f);
    T("ChickenLoadTarget").SetPositionAndRotation(V(.397f,.801f,-6.296f),Quaternion.identity);
    T("BasketRestAnchor").position=V(.348f,.766f,-6.544f);
    T("StockTankWaterSurface").GetComponent<MeshFilter>().sharedMesh=ledge.GetComponent<MeshFilter>().sharedMesh;
    foreach(string n in new[]{"BeefRolls","Luncheon","ChickenPieces"}){
        var item=Object.FindObjectsByType<Transform>().First(x=>x.name==n&&x.position.y>1.2f);
        Seat(item,1.2095f);
    }
    foreach(var p in Object.FindObjectsByType<RestaurantVirtualTraining.Training.BrothPreparation.SachetMotion>())Seat(p.packet,1.2095f);
    T("Ladle hanger").gameObject.SetActive(false);
    T("Visual_BrothLadle").gameObject.SetActive(false);
    var station=T("BrothLadle_Station");station.SetPositionAndRotation(V(.386f,.9695f,-5.214f),Quaternion.identity);
    Dish(V(.236f,.9165f,-5.214f),.427f,.148f,.022f);
    Part("Spoon rest",V(.11f,.991f,-5.214f),V(.022f,.133f,.062f));
    Bowl(T("LadleVisualRoot"));
    var trigger=T("Ladle_InteractionTrigger");trigger.position=V(.242f,1.008f,-5.214f);
    trigger.GetComponent<BoxCollider>().size=V(.382f,.174f,.123f);
    var liquid=T("LadleLiquid");liquid.localPosition=V(0,-.009f,0);liquid.localScale=V(.095f,.008f,.095f);
    liquid.GetComponent<Renderer>().sharedMaterial=M("Flavor0");
    var hold=T("LadleHoldAnchor");hold.localPosition=V(.081f,-.159f,.454f);hold.localRotation=Quaternion.Euler(0,-110,-18);
    T("LadleScoopPose").SetPositionAndRotation(V(.388f,.849f,-6.423f),Quaternion.identity);
    T("BrothPot_Model").Rotate(Vector3.up,152,Space.World);
    var pot=T("BrothPot_Station");pot.position+=Vector3.up*(.8893f-T("BrothPot_Body").GetComponent<Renderer>().bounds.min.y);
    T("LadlePourPose").SetPositionAndRotation(V(.249f,1.15f,-5.55f),Quaternion.identity);
    var surface=T("BrothLiquidSurface");surface.gameObject.SetActive(false);
    return box.ginger.position+" "+T("BrothPot_Handle").GetComponent<Renderer>().bounds;
 }
}
