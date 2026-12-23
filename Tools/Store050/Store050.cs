using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

// Editor-only authoring pass against the 1424103 integration scene. All output is serialized.
public static class Store050 {
    const string Dir="Assets/Art/Store050/";
    #pragma warning disable CS0649 // Fields populated from Blender via JSON
    [System.Serializable] class Kit { public Item[] items; }
    [System.Serializable] class Item { public string name; public float[] vertices; public Group[] groups; }
    [System.Serializable] class Group { public string material,color; public int[] indices; }
    #pragma warning restore CS0649
    static Dictionary<string,Material> mats=new Dictionary<string,Material>();
    static Dictionary<string,Material[]> finishes=new Dictionary<string,Material[]>();
    static Transform root,area;
    static Material steel,dark,oak,wood,stone,wall,light,glass,ceramic;
    static GameObject Find(string name)=>GameObject.Find(name)??throw new System.Exception("Missing "+name);
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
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
        var kit=Newtonsoft.Json.JsonConvert.DeserializeObject<Kit>(File.ReadAllText("Temp/fixtures050.json"));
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
        dark=mats["ABS"];steel=mats["Inox"];ceramic=mats["Ceramic"];
        oak=Mat("PaleOak","EEEEEE",0,.32f,"Oak.jpg");
        wood=Mat("Veneer","FFFFFF",0,.29f,"Walnut.jpg");
        stone=Mat("FloorStone","FFFFFF",0,.24f,"Stone.jpg");
        stone.mainTextureScale=new Vector2(2.78f,4.83f);
        wall=Mat("Plaster","CBC5B9");
        light=Mat("Cove","FFF1CF",0,0,null,true);
        glass=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Store/Environment/M_Store_Glass_V4c.mat");
        AssetDatabase.SaveAssets();
    }
    static Transform Parent(string n,Transform parent){
        var t=new GameObject(n).transform;t.SetParent(parent,false);return t;
    }
    static GameObject Box(string n,Vector3 p,Vector3 size,Material mat,bool solid=false){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;
        g.transform.SetParent(area,false);g.transform.position=p;g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=mat;
        if(!solid)Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    // Unity quad front normal is -Z. Yaw -90 faces the dining room.
    static GameObject Panel(string n,Vector3 p,float width,float height,float yaw,string tex,int crop=-1){
        var g=GameObject.CreatePrimitive(PrimitiveType.Quad);g.name=n;
        g.transform.SetParent(area,false);g.transform.position=p;g.transform.rotation=Quaternion.Euler(0,yaw,0);
        g.transform.localScale=V(width,height,1);Object.DestroyImmediate(g.GetComponent<Collider>());
        var r=g.GetComponent<Renderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.sharedMaterial=Mat("Print_"+tex+crop,"FFFFFF",0,0,tex+".png",true,crop);
        return g;
    }
    static GameObject Fixture(string name,Vector3 pos,bool solid=false){
        var g=Parent(name,area).gameObject;g.transform.position=pos;
        var me=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+name+".asset");
        g.AddComponent<MeshFilter>().sharedMesh=me;g.AddComponent<MeshRenderer>().sharedMaterials=finishes[name];
        if(solid){var col=g.AddComponent<BoxCollider>();col.center=me.bounds.center;col.size=me.bounds.size;}
        return g;
    }
    static void Skin(string name,Material m)=>Find(name).GetComponent<Renderer>().sharedMaterial=m;
    static void Hide(params string[] names){foreach(string n in names)Find(n).SetActive(false);}
    static void Entry(){
        area=Parent("01 Entrance",root);
        // Old window frames extend outside the shell. Retain original objects and realign the opening.
        Hide("Ye3_Storefront","BrandSign_MixianDawang","StoreShell_Unique_V04/DoorFrame_L","StoreShell_Unique_V04/DoorFrame_R","StoreShell_Unique_V04/DoorFrame_Top");
        foreach(var s in new[]{"Wall_Front_L_V3","Wall_Front_R_V3"})Find(s).GetComponent<Renderer>().enabled=false;
        var alu=Mat("Frame","606769",.5f,.39f);
        Box("West glass",V(-.61f,1.15f,-8.4f),V(3.58f,2.24f,.026f),glass);
        Box("East glass",V(3.46f,1.15f,-8.4f),V(1.65f,2.24f,.026f),glass);
        foreach(float x in new[]{-2.37f,-.65f,1.18f,2.63f,4.26f})Box("Jamb",V(x,1.18f,-8.42f),V(.052f,2.29f,.085f),alu);
        foreach(float y in new[]{.075f,2.28f})Box("Rail",V(.94f,y,-8.42f),V(6.68f,.06f,.085f),alu);
        foreach(int side in new[]{-1,1}){
            float x=1.905f+side*.725f;
            Box("Open leaf",V(x,1.16f,-8.8f),V(.025f,2.2f,.717f),glass,true);
            foreach(float z in new[]{-8.47f,-9.15f})Box("Leaf rail",V(x,1.16f,z),V(.048f,2.22f,.033f),alu);
            foreach(float y in new[]{.083f,2.244f})Box("Leaf edge",V(x,y,-8.8f),V(.048f,.046f,.73f),alu);
            foreach(float y in new[]{.82f,1.46f})Box("Handle spacer",V(x-side*.039f,y,-9.06f),V(.083f,.026f,.027f),steel);
            Box("Pull",V(x-side*.079f,1.14f,-9.06f),V(.029f,.91f,.032f),steel);
        }
        Box("Graphite fascia",V(.94f,2.66f,-8.48f),V(6.89f,.75f,.12f),Mat("SignMetal","34383A",0,0,null,true));
        Panel("Bowl and steam",V(.94f,2.66f,-8.546f),3.02f,.66f,0,"Fascia");
        Box("LED",V(.94f,3.034f,-8.552f),V(6.9f,.016f,.014f),light);
        Box("Entrance board",V(-.23f,.529f,-9.67f),V(.61f,.95f,.033f),dark,true);
        Panel("Welcome",V(-.23f,.529f,-9.69f),.59f,.93f,0,"Board");
        Box("A frame",V(-.23f,.526f,-9.50f),V(.59f,.98f,.026f),dark).transform.rotation=Quaternion.Euler(-19,0,0);
        foreach(float x in new[]{-2.046f,-.735f}){
            Box("Patio seat",V(x,.473f,-9.335f),V(.373f,.041f,.398f),dark,true);
            float dir=x<-1?-1:1;
            foreach(float z in new[]{-9.49f,-9.18f}){
                Box("Chair leg",V(x-dir*.141f,.25f,z),V(.026f,.418f,.026f),alu);
                Box("Chair leg",V(x+dir*.151f,.448f,z),V(.026f,.819f,.026f),alu);
            }
            for(int j=0;j<3;j++)Box("Slat",V(x+dir*.151f,.68f+j*.078f,-9.335f),V(.028f,.059f,.385f),dark);
        }
        Box("Patio",V(-1.39f,.773f,-9.33f),V(.86f,.035f,.6f),dark,true);
        foreach(float x in new[]{-1.72f,-1.06f})foreach(float z in new[]{-9.56f,-9.1f})
            Box("Patio legs",V(x,.405f,z),V(.032f,.735f,.032f),alu);
        Box("Apron",V(1,-.035f,-11.34f),V(12,.13f,2.61f),stone,true);
        Box("Walk surface",V(.94f,0,-9.29f),V(6.68f,.076f,1.8f),stone,true);
        Find("Curb_Near").transform.position+=V(0,-.265f,0);
    }
    static void Counter(){
        area=Parent("02 Service",root);
        Hide("Banner","BannerText","BannerText_Back","ServiceCounter_0","CurtainText","CurtainText_Kitchen");
        for(int i=0;i<4;i++)Hide("Lightbox_"+i);
        // Leave a glazed window bay in front of the cooking line.
        Hide("KitchenFrontBulkhead");
        Box("Kitchen return",V(-1.49f,1.5f,-8.11f),V(1.82f,3,.1f),wall,true);
        Box("Side return",V(-.6f,1.5f,-7.59f),V(.08f,3,1.05f),wall,true);
        Box("Window plinth",V(.45f,.49f,-7.05f),V(2.05f,.9f,.09f),wood,true);
        Box("Window partition",V(.45f,1.58f,-7.05f),V(2.05f,1.28f,.025f),glass,true);
        Box("Window header",V(.45f,2.60f,-7.05f),V(2.05f,.79f,.08f),wood);
        string prefix="StoreSpatial_V4/OpenKitchen_V4/";
        foreach(string n in new[]{"CounterTop","CounterKick","CounterBase","GlassPane",prefix+"Frame_Header",prefix+"Frame_Sill"}){
            var t=Find(n).transform;var b=t.GetComponent<Renderer>().bounds;
            float end=b.max.z;
            t.localScale=Vector3.Scale(t.localScale,V(1,1,(end+7.05f)/b.size.z));
            t.position+=V(0,0,(end-7.05f)*.5f-b.center.z);
        }
        Find(prefix+"Frame_Front").transform.position+=V(0,0,.8f);
        // Split glazing above countertop to allow a genuine pass-through and an unobstructed till.
        Hide("GlassPane",prefix+"Frame_Sill");
        Box("Glazing",V(1.46f,1.59f,-5.95f),V(.024f,1.29f,2.12f),glass,true);
        Box("Post",V(1.46f,1.49f,-4.88f),V(.045f,1.08f,.039f),steel);
        Box("Stone worktop",V(1.195f,.94f,-4.51f),V(.89f,.051f,5.11f),Mat("Quartz","DEDAD1",0,.39f),true);
        for(int i=0;i<10;i++){
            float z=-6.796f+.508f*i;
            if(i==4||i==5){
                Box("Chiller frame",V(1.58f,.48f,z),V(.053f,.84f,.505f),dark);
                Box("Tinted door",V(1.61f,.478f,z),V(.012f,.747f,.446f),mats["Glass"]);
                Box("Chiller pull",V(1.624f,.69f,z+(i==4?.18f:-.18f)),V(.018f,.222f,.017f),steel);
                for(int j=0;j<4;j++)Box("Vent",V(1.62f,.15f+j*.015f,z),V(.008f,.006f,.37f),dark);
            }else{
                Box("Walnut front",V(1.579f,.465f,z),V(.062f,.787f,.504f),wood);
                Box("Drawer",V(1.579f,.874f,z),V(.062f,.052f,.506f),wood);
                Box("Brass tab",V(1.614f,.828f,z),V(.011f,.019f,.048f),mats["Amber"]);
            }
        }
        Box("Menu surround",V(1.52f,2.496f,-4.53f),V(.178f,.973f,5.07f),wood);
        Box("Window LED",V(1.616f,2.006f,-4.53f),V(.019f,.018f,5.05f),light);
        Panel("Kitchen motto",V(1.629f,1.907f,-5.08f),3.16f,.183f,-90,"Text4");
        for(int i=0;i<4;i++){
            float z=-6.303f+i*1.18f;
            Box("Menu trim",V(1.625f,2.497f,z),V(.032f,.875f,1.172f),dark);
            Panel("Dish "+i,V(1.644f,2.413f,z),1.141f,.673f,-90,"Dishes",i);
            Panel("Name "+i,V(1.644f,2.837f,z),1.141f,.165f,-90,"Text"+i);
        }
        Box("Staff lintel",V(1.493f,2.565f,-1.422f),V(.128f,.86f,1.053f),wood);
        Box("End cheek",V(1.187f,.481f,-1.976f),V(.806f,.852f,.027f),wood);
        Box("End cheek",V(1.187f,.481f,-7.044f),V(.806f,.852f,.023f),wood);
        Panel("Staff",V(1.569f,2.286f,-1.42f),.94f,.148f,-90,"Text5");
        var till=Fixture("Till",V(1.122f,.966f,-2.235f),true);
        var baseCol=till.GetComponent<BoxCollider>();baseCol.size=V(.23f,.126f,.29f);baseCol.center=V(0,.063f,0);
        var screen=Panel("TouchDisplay",V(1.096f,1.228f,-2.235f),.357f,.212f,90,"Ordering");
        screen.transform.rotation=Quaternion.Euler(0,0,-15)*screen.transform.rotation;
        screen.transform.SetParent(till.transform,true);
        screen.AddComponent<BoxCollider>().size=V(1,1,.004f);
        var customer=Panel("CustomerDisplay",V(1.243f,1.183f,-2.235f),.181f,.086f,-90,"Text7");
        customer.transform.rotation=Quaternion.Euler(0,0,12)*customer.transform.rotation;
        customer.transform.SetParent(till.transform,true);
        Fixture("ReceiptPrinter",V(1.193f,.966f,-2.612f));
        Fixture("Condiments",V(1.36f,.966f,-6.52f));
        Fixture("Condiments",V(1.36f,.966f,-6.07f));
        foreach(float z in new[]{-3.21f,-3.46f,-3.71f})Fixture("DishStack",V(1.31f,.966f,z));
        Box("Tray",V(1.32f,.98f,-5.29f),V(.383f,.027f,.58f),dark);
        for(int i=0;i<3;i++)Box("Tissue dispenser",V(1.29f,1.044f,-5.47f+i*.18f),V(.215f,.117f,.16f),ceramic);
    }
    static void Dining(){
        area=Parent("03 Dining",root);
        Skin("Floor_Indoor",stone);
        foreach(string n in new[]{"Wall_Right_Upper","Wall_Back","KitchenDiningWall","Ceiling"})Skin(n,wall);
        foreach(string n in new[]{"Wainscot","Wainscot_Back","Wall_Right_Lower"})Skin(n,wood);
        var dining=Find("FOH_Dining").transform;
        var banquette=dining.Find("Banquette_Leather_V043");
        foreach(Transform t in banquette){
            if(t.name.StartsWith("SeatCushion_V073")||t.name.StartsWith("BackBolster_V073"))t.position-=V(0,.058f,0);
        }
        var ids=new[]{"Window_A","1","2","3","4","5","Rear_A","Rear_B"};
        for(int i=0;i<ids.Length;i++){
            var tab=dining.Find("Table_"+ids[i]);var seat=dining.Find("Stool_"+ids[i]);
            if(i<6){
                var offset=V(.427f,0,.22f+i*.27f);
                tab.position+=offset;seat.position+=offset+V(-.088f,0,0);
            }
            var top=tab.Find("Model/table-square-2_2").GetComponent<Renderer>();
            top.sharedMaterial=oak;
            var b=top.bounds;
            Box("Table card",V(b.center.x,b.max.y+.001f,b.center.z),V(.102f,.001f,.146f),mats["Teal"]);
            Box("Table number",V(b.center.x,b.max.y+.002f,b.center.z),V(.072f,.001f,.043f),ceramic);
        }
        var window=Object.Instantiate(dining.Find("Table_Window_A").gameObject,area);
        window.name="Window table";
        window.transform.position+=V(.386f,.43f,-7.934f)-window.GetComponent<Collider>().bounds.center;
        foreach(float x in new[]{.012f,.76f}){
            var seat=Object.Instantiate(dining.Find("Stool_Window_A").gameObject,area);
            seat.transform.position+=V(x,.29f,-7.91f)-seat.GetComponent<Collider>().bounds.center;
        }
        foreach(float z in new[]{-5.73f,-2.07f,.77f}){
            Box("Print frame",V(4.252f,1.90f,z),V(.043f,1.064f,1.85f),dark);
            Panel("Feature dish",V(4.226f,1.90f,z),1.80f,1.016f,90,"Dishes",z<-4?0:z<0?1:3);
        }
        foreach(float z in new[]{-6.48f,-4.19f,-1.89f}){
            Box("Tissue box",V(4.16f,1.198f,z),V(.116f,.183f,.214f),ceramic);
            Box("Tissue slot",V(4.1f,1.162f,z),V(.006f,.027f,.136f),dark);
            Box("Paper",V(4.079f,1.147f,z),V(.044f,.008f,.117f),ceramic);
        }
        Panel("Rear print",V(2.91f,1.83f,3.18f),1.92f,.99f,0,"Dishes",2);
        for(int i=0;i<8;i++)Box("Wall joint",V(4.271f,2.05f,-7.43f+i*1.39f),V(.012f,1.89f,.007f),mats["Trim"]);
        foreach(float x in new[]{1.74f,4.15f})
            Box("Cove",V(x,2.948f,-2.56f),V(.034f,.04f,11.46f),light);
        Box("Cove return",V(2.95f,2.948f,3.1f),V(2.444f,.04f,.034f),light);
        for(int i=0;i<6;i++){
            Find("CeilingLamp_"+i).GetComponentInChildren<MeshRenderer>().enabled=false;
            Box("Recessed light",V(-.76f,2.969f,-6.2f+i*1.62f),V(.46f,.028f,.46f),light);
            foreach(float x in new[]{2.19f,3.59f})Box("Downlight",V(x,2.969f,-7+i*1.88f),V(.093f,.035f,.093f),light);
        }
        foreach(var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)){
            if(l.type!=LightType.Point)continue;
            l.intensity*=l.name=="PointLight"?.31f:.44f;
            if(l.name=="PointLight")l.transform.position=V(l.transform.position.x,2.183f,l.transform.position.z);
        }
    }
    static void Kitchen(){
        area=Parent("04 Prep and washing",root);
        foreach(var r in Find("Fridge_ReachIn").GetComponentsInChildren<MeshRenderer>()){
            if(r.name.StartsWith("RF_Door")||r.name.StartsWith("RF_Cabinet")||r.name=="RF_Header")r.sharedMaterial=steel;
        }
        foreach(var r in Find("Hood").GetComponentsInChildren<MeshRenderer>())
            if(!r.name.Contains("Filter"))r.sharedMaterial=steel;
        foreach(var r in Find("Fryer_VisualKit").GetComponentsInChildren<MeshRenderer>()){
            if(r.name.Contains("Grip")||r.name.Contains("Knob"))r.sharedMaterial=dark;
            else if(!r.name.Contains("Basket"))r.sharedMaterial=steel;
        }
        Find("PrepTable").GetComponentInChildren<MeshRenderer>().sharedMaterial=steel;
        foreach(var r in Find("Sink_Double").GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=steel;
        Fixture("PrepLine",V(-1.892f,.052f,-3.135f),true);
        Fixture("Microwave",V(-2.12f,1.445f,-2.27f));
        Fixture("WashStation",V(.462f,.055f,2.9f),true);
        Fixture("WaterHeater",V(.407f,1.991f,3.035f),true);
        Fixture("SupplyRack",V(-.791f,.054f,2.914f),true);
        Panel("Hygiene",V(.474f,1.206f,3.128f),.846f,.128f,0,"Text6");
        for(int i=0;i<4;i++){
            Box("Pantry bin",V(-2.108f,2.118f,-4.04f+i*.53f),V(.312f,.169f,.438f),mats["PP"]);
            Box("Lid",V(-2.108f,2.206f,-4.04f+i*.53f),V(.325f,.023f,.456f),mats["Ivory"]);
        }
        Box("Splashback",V(1.383f,1.23f,2.41f),V(.025f,.65f,1.35f),steel);
        foreach(float z in new[]{1.97f,2.88f})Box("Bracket",V(1.235f,1.554f,z),V(.32f,.05f,.032f),steel);
        Box("Drying shelf",V(1.211f,1.601f,2.42f),V(.37f,.037f,1.22f),steel);
        foreach(float z in new[]{2.041f,2.305f,2.57f})Fixture("DishStack",V(1.194f,1.62f,z));
        for(int i=0;i<3;i++){
            var l=Parent("Ceiling task light",area).gameObject.AddComponent<Light>();
            l.type=LightType.Point;l.transform.position=V(-.55f,2.52f,2.09f-i*3.15f);
            l.range=4.8f;l.intensity=1.32f;l.color=new Color(1,.96f,.898f);
        }
    }
    public static string Run(){
        var sc=SceneManager.GetActiveScene();
        if(Application.isPlaying||sc.isDirty||!sc.name.Equals("KitchenFullWorkflow_IntegrationPrototype")||GameObject.Find("Store_V050"))
            return "Requires clean baseline scene in Edit Mode";
        Import();
        root=Parent("Store_V050",null);
        Entry();Counter();Dining();Kitchen();
        Physics.SyncTransforms();
        foreach(var text in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include))if(text.name=="VersionStamp" && text.text.Contains("V0.4.1"))text.text=text.text.Replace("V0.4.1","V0.5.0");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(sc);
        return "Review before saving. Added "+root.GetComponentsInChildren<Renderer>().Length+" renderers.";
    }
}
