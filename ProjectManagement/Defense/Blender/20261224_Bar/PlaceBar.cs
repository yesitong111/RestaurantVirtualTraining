using UnityEngine;
using System.Linq;
using RestaurantVirtualTraining.UI.TrainingApp;
using UnityEditor.SceneManagement;

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (Application.isPlaying || scene.isDirty || scene.name!="KitchenFullWorkflow_IntegrationPrototype" || GameObject.Find("Counter appliances"))
    throw new System.InvalidOperationException("Expected unmodified integration scene before the counter refit");
var service=GameObject.Find("02 Service").transform;
var door=GameObject.Find("StaffDoor_GreenCurtain").transform;
var dark=GameObject.Find("Till").GetComponent<Renderer>().sharedMaterial;
Transform At(string name) => GameObject.Find(name).transform;
void Position(Transform t,float x,float y,float z,Vector3 size)
{
    t.position=new Vector3(x,y,z);
    t.localScale=size;
}
void MoveX(Transform t,float x)
{
    var p=t.position;
    p.x=x;
    t.position=p;
}
Transform Copy(string from,string label,Vector3 p,Vector3 size)
{
    var t=Object.Instantiate(At(from),service);
    t.name=label;
    t.position=p;
    t.localScale=size;
    return t;
}
At("FOH_LeftCounter").gameObject.SetActive(false);
At("CounterBase").gameObject.SetActive(false);
foreach (Transform t in service.Cast<Transform>().ToArray())
{
    switch(t.name)
    {
        case "Chiller frame": case "Chiller pull": case "Tinted door": case "Vent": case "DishStack":
            t.gameObject.SetActive(false);
            break;
        case "Walnut front": case "Drawer": case "Brass tab": MoveX(t,t.position.x+.18f);break;
        case "Tray":case "Tissue dispenser":case "Condiments": MoveX(t,1.52f);break;
        case "Till": MoveX(t,1.59f);break;
        case "ReceiptPrinter": t.position=new(1.37f,.966f,-2.252f);break;
        case "Staff lintel":MoveX(t,1.16f);break;
        case "Staff":MoveX(t,1.24f);break;
        case "Glazing":Position(t,1.16f,1.484f,-5.8075f,new(.014f,1.036f,2.405f));break;
        case "Post":Position(t,1.16f,1.484f,-4.58f,new(.046f,1.036f,.044f));break;
        case "Window partition":case "Window header":case "Window plinth":
            MoveX(t,.28f);
            t.localScale=new Vector3(1.68f,t.localScale.y,t.localScale.z);
            break;
        case "Stone worktop":Position(t,1.415f,.941f,-4.483f,new(.83f,.05f,5.05f));break;
        case "End cheek":Position(t,1.4f,.483f,-1.987f,new(.764f,.866f,.026f));break;
        case "Menu surround":case "Window LED":case "Kitchen motto":case "Menu trim":
            MoveX(t,t.position.x-.36f);break;
        default:
            if(t.name.StartsWith("Dish ")||t.name.StartsWith("Name ")) MoveX(t,t.position.x-.36f);
            break;
    }
}
Position(At("Frame_Header"),1.16f,2.01f,-4.52f,new(.068f,.016f,5.04f));
Position(At("Frame_Front"),1.16f,1.482f,-7.05f,new(.076f,1.04f,.076f));
Position(At("Frame_Rear"),1.16f,1.484f,-1.987f,new(.052f,1.036f,.052f));
Copy("Glazing","Till glazing",new(1.16f,1.484f,-2.416f),new(.014f,1.036f,.8f));
Copy("Post","Right pass jamb",new(1.16f,1.484f,-2.84f),new(.046f,1.036f,.044f));
// Leave the centre appliance bay open on the dining side.
foreach (var interval in new[]{(-7.002f,-5.023f),(-3.997f,-2.001f),(-5.023f,-3.997f)})
{
    bool bay=interval.Item1==-5.023f;
    float depth=bay?.23f:.71f;
    var support=Copy("End cheek","Joinery",new(1.01f+depth*.5f,.483f,(interval.Item1+interval.Item2)*.5f),new(depth,.866f,interval.Item2-interval.Item1));
    support.gameObject.AddComponent<BoxCollider>();
}
foreach(Transform t in door)
{
    if (t.name.StartsWith("CurtainStrip")) t.gameObject.SetActive(false);
    else
    {
        MoveX(t,1.16f);
        t.GetComponent<Renderer>().sharedMaterial=dark;
    }
}
Copy("End cheek","Right return",new(1.325f,1.52f,-.894f),new(.424f,2.94f,.05f)).gameObject.AddComponent<BoxCollider>();
var curtain=Object.Instantiate(Resources.Load<GameObject>("StaffCurtain"),door).transform;
curtain.name="Staff fabric";
curtain.SetPositionAndRotation(new(1.16f,0,-1.42f),Quaternion.Euler(0,-90,0));
curtain.gameObject.AddComponent<StaffCurtain>();
var bar=Object.Instantiate(Resources.Load<GameObject>("ServiceBar"),service).transform;
bar.name="Counter appliances";
bar.SetPositionAndRotation(new(1.508f,.054f,-4.51f),Quaternion.Euler(0,-90,0));
bar.localScale=new(1.18f,1,1);
var hit=bar.gameObject.AddComponent<BoxCollider>();
hit.center=new(0,.42f,-.03f);
hit.size=new(.846f,.84f,.5f);
var rack=new GameObject("Utensil rack").transform;
rack.SetParent(service,false);
rack.SetPositionAndRotation(new(1.584f,.966f,-2.666f),bar.rotation);
var stack=new GameObject("Bowl shelf").transform;
stack.SetParent(service,false);
stack.position=new(1.14f,.966f,-3.294f);
var dish=bar.Find("Dish");
dish.SetParent(stack,false);
dish.localPosition=Vector3.zero;
for(int i=1;i<3;i++) Object.Instantiate(dish,stack).localPosition=Vector3.up*.042f*i;
foreach(Transform child in bar.Cast<Transform>().Where(c=>c.localPosition.y>.89f).ToArray())
{
    child.SetParent(rack,false);
    child.localPosition-=new Vector3(.445f,.9f,-.053f);
}
GameObject.Find("BowlStack_V042").SetActive(false);
var shelf=GameObject.Find("Bowl shelf").transform;
for(int j=3;j<6;j++) Object.Instantiate(shelf.GetChild(0),shelf).localPosition=Vector3.up*.042f*j;
GameObject.Find("ReceiptPrinter").transform.position=new Vector3(1.336f,.966f,-2.252f);
var close=GameObject.Find("Right return").transform;
close.localScale=new(.424f,2.94f,.024f);
close.position=new(1.325f,1.52f,-.883f);
EditorSceneManager.MarkSceneDirty(scene);
return new {scene.name, rack.childCount,curtain=curtain.childCount};
