using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using RestaurantVirtualTraining.UI.TrainingApp;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
public class InstallDesk {
 const string Dir="Assets/Art/Kitchen051/";
 static TicketDesk desk;
 static Material paper;
 static Transform root;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Transform Node(string name,Vector3 pos){
    var t=new GameObject(name).transform;t.SetParent(root);t.position=pos;return t;
 }
 static Transform Solid(string name,Vector3 pos,Vector3 size,Material m){
    var t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
    t.name=name;t.SetParent(root);t.position=pos;t.localScale=size;
    Object.DestroyImmediate(t.GetComponent<Collider>());t.GetComponent<Renderer>().sharedMaterial=m;return t;
 }
 static void Add(Transform t,TicketPoint.Kind kind,Vector3 size,int table=0){
    var point=t.gameObject.AddComponent<TicketPoint>();
    point.desk=desk;point.kind=kind;point.table=table;t.gameObject.layer=6;
    var b=t.GetComponent<BoxCollider>();if(!b)b=t.gameObject.AddComponent<BoxCollider>();
    b.center=Vector3.zero;b.isTrigger=true;b.size=size;
 }
 static Transform Slip(Transform machine,out TMP_Text text){
    var slip=Node(machine.name+" paper",machine.position+V(-.031f,.152f,0));
    var sheet=Solid("Thermal roll",slip.position+V(0,.088f,0),V(.001f,.176f,.105f),paper);
    sheet.SetParent(slip,true);
    var label=new GameObject("Receipt",typeof(RectTransform),typeof(TextMeshPro));
    label.transform.SetParent(slip,false);label.transform.localPosition=V(-.0013f,.089f,0);
    label.transform.localRotation=Quaternion.Euler(0,90,0);
    label.transform.localScale=Vector3.one*.01f;
    text=label.GetComponent<TextMeshPro>();
    text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP_MSYH_Dynamic.asset");
    text.color=new Color(.09f,.10f,.11f);text.alignment=TextAlignmentOptions.Center;
    text.rectTransform.sizeDelta=new Vector2(9.96f,16.9f);
    text.enableAutoSizing=true;text.fontSizeMin=6.4f;text.fontSizeMax=12f;
    text.textWrappingMode=TextWrappingModes.NoWrap;
    slip.gameObject.SetActive(false);return slip;
 }
 static Material Unlit(string name){
    var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
    AssetDatabase.CreateAsset(m,Dir+name+".mat");return m;
 }
 public static string Run(){
    var f=Object.FindAnyObjectByType<TrainingAppFlowController>();
    if(Application.isPlaying||!f||f.GetComponent<TicketDesk>())return "skip";
    var order=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Single(t=>t.name=="OrderCard");
    root=new GameObject("OrderStations051").transform;
    desk=f.gameObject.AddComponent<TicketDesk>();
    desk.flow=f;desk.broth=Object.FindAnyObjectByType<BrothPreparationController>();
    desk.stock=Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
    desk.title=order.Find("Title").GetComponent<TMP_Text>();desk.hint=order.Find("Hint").GetComponent<TMP_Text>();
    desk.destination=desk.hint.gameObject.AddComponent<Button>();desk.destination.transition=Selectable.Transition.None;
    var screen=GameObject.Find("TouchDisplay").transform;
    Add(screen,TicketPoint.Kind.Customer,V(1,1,.017f));
    var display=Unlit("CustomerMenu");
    display.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Counter.png");
    screen.GetComponent<Renderer>().sharedMaterial=display;
    for(int i=1;i<=9;i++)Add(GameObject.Find("Table code "+i).transform,TicketPoint.Kind.Customer,V(1.39f,1.53f,.052f),i);
    var front=GameObject.Find("ReceiptPrinter").transform;
    var back=Object.Instantiate(front,root);back.name="KitchenPrinter";
    back.position=V(.469f,1.196f,-4.475f);
    var metal=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Inox.mat");
    Solid("Printer shelf",back.position-V(0,.01f,0),V(.28f,.02f,.19f),metal);
    Solid("Shelf bracket",back.position+V(.122f,-.084f,0),V(.016f,.16f,.125f),metal);
    paper=Unlit("ThermalPaper");paper.color=new Color(.95f,.938f,.90f);
    desk.front=Slip(front,out desk.frontText);desk.kitchen=Slip(back,out desk.kitchenText);
    Add(Node("Front ticket",desk.front.position),TicketPoint.Kind.Front,V(.208f,.36f,.162f));
    Add(Node("Kitchen ticket",desk.kitchen.position),TicketPoint.Kind.Kitchen,V(.205f,.36f,.156f));
    var rail=V(.427f,1.729f,-5.48f);
    Solid("Order rail",rail,V(.035f,.041f,.31f),metal);
    Solid("Ticket clamp",rail-V(.02f,.009f,0),V(.012f,.054f,.048f),AssetDatabase.LoadAssetAtPath<Material>(Dir+"ABS.mat"));
    Solid("Rail mount",rail+V(.104f,-.053f,0),V(.021f,.151f,.020f),metal);
    Solid("Rail bracket",rail+V(.058f,0,0),V(.116f,.021f,.021f),metal);
    desk.hook=Node("Hung ticket",rail-V(.022f,.182f,0));
    Add(Node("Ticket rail",rail-Vector3.up*.071f),TicketPoint.Kind.Rail,V(.139f,.22f,.315f));
    EditorUtility.SetDirty(f);EditorUtility.SetDirty(desk);EditorUtility.SetDirty(display);AssetDatabase.SaveAssetIfDirty(display);
    return desk.broth.name+" "+desk.stock.name+" "+desk.hint.text+" "+display.mainTexture.name;
 }
}
