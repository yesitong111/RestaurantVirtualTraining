using System.Collections.Generic;
using UnityEngine;
using static RestaurantVirtualTraining.UI.TrainingApp.Dishwashing;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // Model axes: X to the worker's right, Z towards the tiled wall, Y up.
    internal sealed class WashFixtures
    {
        public readonly Transform Sink, Bar, Basket, Door, Box, Soap, Sponge, Stack, Rack;
        public readonly Transform[] Levers = new Transform[2];
        public readonly Dictionary<Place, WashTarget> Points = new();
        public readonly Vector3 StackBase = new(1.064f,.966f,-3.707f);
        public readonly Vector3 BoxBase;
        readonly Dictionary<Color,Material> materials = new();
        readonly Dishwashing owner;
        internal readonly Transform Dish;
        internal static readonly Color Steel = new(.66f,.7f,.72f);
        internal static readonly Color Wood = new(.22f,.098f,.038f);

        public WashFixtures(Dishwashing wash, TicketDesk desk)
        {
            owner = wash;
            var obsolete = GameObject.Find("Sink_Double");
            if (obsolete) obsolete.SetActive(false);
            Sink = Object.Instantiate(Resources.Load<GameObject>("Scullery")).transform;
            Sink.SetPositionAndRotation(new Vector3(1.113f,.065f,.14f),Quaternion.Euler(0,90,0));
            Solid(Sink,new Vector3(0,.405f,0),new Vector3(1.8f,.81f,.59f));
            Basket = Sink.Find("Tip toward wall");
            Levers[0] = Sink.Find("Wash R Lever");
            Levers[1] = Sink.Find("Rinse L Lever");
            Box = Sink.Find("Clean cutlery box");
            BoxBase = Sink.TransformPoint(-.33f,1.418f,.121f);
            // Shallow landing table for practice trays on the free side of the rinse basin.
            var bench = Part(Sink,"Landing",new(-1.302f,.797f,0),new(.8f,.046f,.54f),Steel);
            Solid(Sink,new(-1.302f,.41f,0),new(.8f,.82f,.54f));
            foreach (float x in new[]{-1.65f,-.956f})
                foreach (float z in new[]{-.22f,.22f})
                    Part(Sink,"Foot",new(x,.387f,z),new(.042f,.774f,.042f),Steel);
            Soap = Root(Sink,"Detergent",new(.298f,.822f,.144f));
            Part(Soap,"Pump bottle",new(0,.082f,0),new(.072f,.082f,.072f),new Color(.05f,.59f,.5f),PrimitiveType.Cylinder);
            Part(Soap,"Neck",new(0,.178f,0),new(.029f,.018f,.029f),Color.white,PrimitiveType.Cylinder);
            Part(Soap,"Pump",new(-.013f,.2f,0),new(.056f,.012f,.015f),Color.white);
            Sponge = Root(Sink,"Sponge",new(.297f,.838f,-.09f));
            Part(Sponge,"Foam pad",Vector3.zero,new(.062f,.026f,.098f),new Color(.98f,.75f,.22f));
            Part(Sponge,"Scrubber",Vector3.down*.013f,new(.062f,.004f,.098f),new Color(.08f,.36f,.19f));

            ClearCabinetBay();
            Bar = Object.Instantiate(Resources.Load<GameObject>("ServiceBar")).transform;
            Bar.SetPositionAndRotation(new Vector3(1.33f,.054f,-4.51f),Quaternion.Euler(0,-90,0));
            Bar.localScale = new Vector3(1.18f,1,1);
            Solid(Bar,new(0,.42f,-.03f),new(.846f,.84f,.5f));
            // Keep the stamped tickets clear of the upper bins and the boiler body.
            var printer=GameObject.Find("ReceiptPrinter");
            if (printer) printer.transform.position=new Vector3(1.08f,.966f,-2.612f);
            Door = Bar.Find("SterilizerDoor");
            Dish = Bar.Find("Dish");
            Dish.SetParent(null,false);
            Dish.localPosition = Vector3.zero;
            Dish.gameObject.SetActive(false);
            Stack = Root(null,"Bowl shelf",StackBase);
            for (int i=0;i<3;i++) Bowl(Stack,Vector3.up*(.042f*i));
            Rack = Root(null,"Utensil rack",new Vector3(1.46f,.966f,-2.625f));
            Rack.rotation = Bar.rotation;
            Rack.gameObject.layer = 6;
            var hit = Rack.gameObject.AddComponent<BoxCollider>();
            hit.center = Vector3.up*.215f;
            hit.size = new Vector3(.43f,.43f,.342f);
            hit.isTrigger = true;
            var rackPoint = Rack.gameObject.AddComponent<TicketPoint>();
            rackPoint.kind = TicketPoint.Kind.Rack;
            rackPoint.desk = desk;
            foreach (Transform child in new List<Transform>(Bar.GetComponentsInChildren<Transform>()))
            {
                if (child.parent!=Bar || child.localPosition.y<.89f) continue;
                var p = child.localPosition;
                child.SetParent(Rack,false);
                child.localPosition = p-new Vector3(.445f,.9f,-.053f);
            }
            for (int i=0;i<6;i++)
            {
                var set = Root(Rack,"Available",new(-.17f+.024f*i,.013f,0));
                Tools(set,false);
                set = Root(Rack,"Available",new(.054f+i%3*.052f,.018f+.016f*(i/3),0));
                Tools(set,true);
            }

            Point(Place.Pick,"待洗餐具",bench,Sink,new(-1.302f,.877f,0),new(.78f,.16f,.36f));
            Point(Place.Basket,"干湿分离滤篮",Basket,Sink,new(.601f,.841f,-.065f),new(.415f,.13f,.32f));
            Point(Place.Soap,"洗洁精",Soap,Sink,new(.298f,.934f,.144f),new(.1f,.224f,.113f));
            Point(Place.RightTap,"右槽龙头",Levers[0],Sink,new(.048f,.938f,.23f),new(.14f,.148f,.122f));
            Point(Place.LeftTap,"左槽龙头",Levers[1],Sink,new(-.552f,.938f,.23f),new(.14f,.148f,.122f));
            Point(Place.Right,"右槽 · 清洗",Sink.Find("Wash R"),Sink,new(0,.79f,-.04f),new(.52f,.16f,.43f));
            Point(Place.Left,"左槽 · 漂洗",Sink.Find("Rinse L"),Sink,new(-.6f,.79f,-.04f),new(.52f,.16f,.43f));
            Point(Place.Box,"白色筷勺盒",Box,Sink,new(-.33f,1.47f,.12f),new(.32f,.15f,.21f));
            Point(Place.Stack,"煮米线机旁碗摞",Stack,Stack,new(0,.12f,0),new(.23f,.25f,.23f));
            Point(Place.Cabinet,"单门消毒柜",Door,Bar,new(-.213f,.48f,-.275f),new(.404f,.71f,.08f));
            Point(Place.Cold,"饮料冰柜",Bar.Find("CoolerDoor"),Bar,new(.213f,.48f,-.275f),new(.406f,.71f,.08f));
            Point(Place.Sticks,"筷子盒",Rack.Find("Chopsticks"),Rack,new(-.107f,.067f,-.03f),new(.205f,.136f,.315f));
            Point(Place.Spoons,"汤勺盒",Rack.Find("Spoons"),Rack,new(.107f,.067f,-.03f),new(.205f,.136f,.315f));
        }

        // Cut the occupied interval out of the two long plinths without editing the scene asset.
        static void ClearCabinetBay()
        {
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                if (r.name is "Chiller frame" or "Chiller pull" or "Tinted door" or "Vent"
                    && r.transform.parent && r.transform.parent.name=="02 Service"
                    && Mathf.Abs(r.bounds.center.z+4.51f)<.51f) r.gameObject.SetActive(false);
                if (r.name=="DishStack" && r.bounds.center.z < -3) r.gameObject.SetActive(false);
                if (r.name is not ("CounterKick" or "CounterBase")) continue;
                var b = r.bounds;
                if (b.size.z<4) continue;
                foreach (var interval in new[]{(b.min.z,-5.018f),(-4.002f,b.max.z)})
                {
                    var piece = Object.Instantiate(r.transform,r.transform.parent);
                    var scale = piece.localScale;
                    scale.z *= (interval.Item2-interval.Item1)/b.size.z;
                    piece.localScale = scale;
                    piece.position += Vector3.forward*((interval.Item1+interval.Item2)*.5f-b.center.z);
                }
                r.gameObject.SetActive(false);
            }
            // Keep the original kitchen-side fronts, but recess their bodies behind the new units.
            foreach (var name in new[]{"ServiceCounter_3","ServiceCounter_4","ServiceCounter_5"})
            {
                var t=GameObject.Find(name)?.transform;
                if (!t || !t.TryGetComponent<Collider>(out var c)) continue;
                var b=c.bounds;
                var axis=t.InverseTransformDirection(Vector3.right);
                var scale=t.localScale;
                int k=Mathf.Abs(axis.x)>.9f ? 0 : 2;
                scale[k]*=.26f/b.size.x;
                t.localScale=scale;
                t.position+=Vector3.right*(b.min.x+.13f-b.center.x);
            }
        }

        static void Solid(Transform parent,Vector3 center,Vector3 size)
        {
            var c=parent.gameObject.AddComponent<BoxCollider>();
            c.center=center;
            c.size=size;
        }

        void Point(Place id,string label,Transform model,Transform parent,Vector3 p,Vector3 size)
        {
            var t=Root(parent,"Wash "+id,p);
            t.gameObject.layer=6;
            var c=t.gameObject.AddComponent<BoxCollider>();
            c.isTrigger=true;
            c.size=size;
            var point=t.gameObject.AddComponent<WashTarget>();
            point.Station=owner;
            point.Visual=model;
            point.Place=id;
            point.Label=label;
            Points.Add(id,point);
        }

        internal static Transform Root(Transform parent,string name,Vector3 p)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=p;
            return t;
        }

        public Transform Bowl(Transform parent,Vector3 offset)
        {
            var t=Object.Instantiate(Dish,parent,false);
            t.localPosition=offset;
            t.gameObject.SetActive(true);
            return t;
        }

        public Transform Part(Transform parent,string name,Vector3 pos,Vector3 scale,Color color,
            PrimitiveType shape=PrimitiveType.Cube)
        {
            var go=GameObject.CreatePrimitive(shape);
            go.name=name;
            var c=go.GetComponent<Collider>();
            c.enabled=false;
            Object.Destroy(c);
            var t=go.transform;
            t.SetParent(parent,false);
            t.localPosition=pos;
            t.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=Finish(color);
            return t;
        }

        public Material Finish(Color color)
        {
            if (materials.TryGetValue(color,out var mat)) return mat;
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit")) { color=color };
            mat.SetFloat("_Smoothness",color==Wood?.35f:.72f);
            if (color==Steel) mat.SetFloat("_Metallic",.68f);
            materials[color]=mat;
            return mat;
        }

        public void Tools(Transform parent,bool spoon)
        {
            if (!spoon)
            {
                foreach (float x in new[]{-.005f,.005f})
                    Part(parent,"Chopstick",new(x,0,0),new(.005f,.005f,.226f),Wood);
                return;
            }
            Part(parent,"Spoon",new(0,0,-.064f),new(.041f,.016f,.065f),Color.white,PrimitiveType.Sphere);
            Part(parent,"Handle",new(0,.004f,.028f),new(.013f,.009f,.13f),Color.white);
        }

        public void Dispose()
        {
            foreach (var mat in materials.Values) Object.Destroy(mat);
        }
    }
}
