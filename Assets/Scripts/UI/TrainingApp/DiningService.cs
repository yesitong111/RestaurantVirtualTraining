using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Phase = RestaurantVirtualTraining.UI.TrainingApp.TicketDesk.Phase;
using Kind = RestaurantVirtualTraining.UI.TrainingApp.TicketPoint.Kind;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed class DiningService : MonoBehaviour
    {
        TicketDesk desk;
        Transform meal, rack, sink, stains, cloth, utensils;
        Transform cameraView, sticks;
        public DiningGuest Guest { get; private set; }
        public Vector3 TablePosition => tables[Table].position;
        bool leaving;
        float waitingTime;
        readonly Dictionary<int, Transform> tables = new();
        readonly List<(Transform part, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)> originals = new();
        readonly List<Transform> food = new();
        readonly Dictionary<Color, Material> materials = new();
        readonly Color steel = new(.78f,.8f,.82f);
        readonly Color wood = new(.32f,.14f,.045f);
        readonly Color china = new(.98f,.95f,.87f);
        readonly Vector3 counter = new(1.43f,.974f,-3.05f);
        int Table => desk.Table;
        Phase State => desk.State;

        public (string key,string label,bool wait) Guide => State switch
        {
            Phase.Cutlery => (rack.name,"取一双筷子和汤勺",false),
            Phase.SetSpoon => (meal.name,"放入汤勺，配好筷子",false),
            Phase.Pickup => (meal.name,$"出餐口取餐 · {Table:00} 桌",false),
            Phase.Deliver => (tables[Table].name,$"送餐至 {Table:00} 桌",false),
            Phase.Eating => (meal.name,leaving ? Guest.Message : $"{Table:00} 桌用餐中",true),
            Phase.Clear => (meal.name,$"收拾 {Table:00} 桌餐具",false),
            Phase.Return => (sink.name,"送回后厨洗碗槽",false),
            Phase.Wipe => (stains.name,$"擦净 {Table:00} 桌",false),
            Phase.Cleaning => (stains.name,"正在擦桌",true),
            _ => default
        };
        string warning;
        float warningUntil;
        public string Instruction => State == Phase.Deliver && Time.time < warningUntil ? warning : Guide.label;

        public bool CanUse(Kind kind,int number) => State switch
        {
            Phase.Cutlery => kind == Kind.Rack,
            Phase.SetSpoon or Phase.Pickup or Phase.Clear => kind == Kind.Meal,
            Phase.Deliver => kind == Kind.Customer && number > 0,
            Phase.Return => kind == Kind.Sink,
            Phase.Wipe => kind == Kind.Stains,
            _ => false
        };

        public void Setup(TicketDesk owner)
        {
            desk = owner;
            cameraView = Camera.main.transform;
            foreach (var point in FindObjectsByType<TicketPoint>(FindObjectsInactive.Include))
                if (point.desk == owner && point.kind == Kind.Customer && point.table > 0)
                    tables[point.table] = point.transform;

            meal = Station("Dining bowl",Kind.Meal,new Vector3(.22f,.14f,.22f));
            stains = Station("Table cleanup",Kind.Stains,new Vector3(.32f,.06f,.30f));
            rack = Station("Utensil rack",Kind.Rack,new Vector3(.24f,.27f,.14f));
            rack.position = counter + new Vector3(-.03f,0,.235f);
            sink = Station("Dish return",Kind.Sink,new Vector3(.62f,.22f,1.14f));
            sink.position = new Vector3(-1.92f,.71f,1.36f);
            var body = new GameObject("Sink cabinet").AddComponent<BoxCollider>();
            body.transform.SetParent(sink,false);
            body.size = new Vector3(.59f,.87f,1.12f);
            body.center = Vector3.down*.27f;
            BuildSink();
            for (int i=0;i<2;i++)
            {
                float x = i*.119f-.06f;
                Shape(rack,"Base",new Vector3(x,.006f,0),new Vector3(.115f,.012f,.116f),wood);
                for (int side=-1;side<=1;side+=2)
                {
                    Shape(rack,"Fold",new Vector3(x,.066f,.054f*side),new Vector3(.11f,.117f,.004f),steel);
                    for (int rib=-4;rib<=4;rib++)
                        Shape(rack,"Slat",new Vector3(x+.053f*side,.067f,rib*.012f),new Vector3(.004f,.114f,.008f),steel);
                    Shape(rack,"Rim",new Vector3(x+.053f*side,.123f,0),new Vector3(.007f,.009f,.114f),steel);
                }
            }
            for (int i=0;i<5;i++)
            {
                Chopsticks(rack,new Vector3(-.086f+i*.014f,.124f,.012f*(i%2)));
                Spoon(rack,new Vector3(.064f,.126f,i*.016f-.032f));
            }
            utensils = new GameObject("Place setting").transform;
            Spoon(utensils,Vector3.zero);
            var pair = new GameObject("Paired chopsticks").transform;
            pair.SetParent(utensils,false);
            pair.localPosition = new Vector3(.025f,-.024f,.002f);
            pair.localRotation = Quaternion.Euler(90,0,0);
            Chopsticks(pair,Vector3.zero);
            for (int i=0;i<6;i++)
                Shape(stains,"Soup drops",new Vector3(Mathf.Sin(i*4)*.094f,.001f,Mathf.Cos(i*4)*.082f),
                    new Vector3(.023f+i*.005f,.001f,.017f+i*.003f),new Color(.48f,.24f,.085f),PrimitiveType.Sphere);
            cloth = Shape(stains,"Cloth",Vector3.zero,new Vector3(.105f,.018f,.145f),new Color(.16f,.55f,.55f));
            sticks = pair;
            var mobile = new GameObject("QR phone").transform;
            Shape(mobile,"Case",Vector3.zero,new Vector3(.076f,.148f,.01f),Color.black);
            Shape(mobile,"Menu",Vector3.back*.006f,new Vector3(.068f,.136f,.003f),new Color(.21f,.68f,.72f));
            for (int i=0;i<3;i++)
                Shape(mobile,"Menu row",new Vector3(0,.032f-i*.025f,-.008f),new Vector3(.052f,.012f,.001f),china);
            var strands = new GameObject("Noodles").transform;
            for (int i=0;i<4;i++)
                Shape(strands,"Strand",new Vector3(.003f*i,-.056f,0),new Vector3(.0022f,.112f,.0022f),china);
            Guest = new DiningGuest(owner,mobile,strands);
            ResetMeal();
        }

        Transform Station(string label,Kind kind,Vector3 size)
        {
            var go = new GameObject(label);
            go.layer = 6;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            box.center = Vector3.up * size.y * .5f;
            var point = go.AddComponent<TicketPoint>();
            point.desk = desk;
            point.kind = kind;
            return go.transform;
        }

        Transform Shape(Transform parent,string label,Vector3 position,Vector3 size,Color color,
            PrimitiveType type=PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = label;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent,false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            if (!materials.TryGetValue(color,out var material))
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
                material.SetFloat("_Metallic",color == steel ? .62f : 0);
                material.SetFloat("_Smoothness",color == wood ? .28f : color == steel ? .79f : .64f);
                materials.Add(color,material);
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        void Chopsticks(Transform parent,Vector3 p)
        {
            for (int i=0;i<2;i++)
                Shape(parent,"Chopstick",p+Vector3.right*.008f*i,new Vector3(.005f,.23f,.005f),wood);
        }

        void Spoon(Transform parent,Vector3 p)
        {
            Shape(parent,"Spoon",p+Vector3.down*.059f,new Vector3(.04f,.063f,.013f),china,PrimitiveType.Sphere);
            Shape(parent,"Handle",p+Vector3.up*.033f,new Vector3(.014f,.128f,.008f),china);
        }

        void BuildSink()
        {
            Shape(sink,"Basin",Vector3.zero,new Vector3(.6f,.03f,1.14f),steel);
            for (int side=-1;side<=1;side+=2)
            {
                Shape(sink,"Side",new Vector3(.29f*side,.09f,0),new Vector3(.02f,.18f,1.14f),steel);
                for (int end=-1;end<=1;end+=2)
                    Shape(sink,"Leg",new Vector3(.26f*side,-.35f,.52f*end),new Vector3(.038f,.7f,.038f),steel);
            }
            for (int i=-1;i<=1;i++)
                Shape(sink,"Divider",new Vector3(0,.09f,.56f*i),new Vector3(.58f,.18f,.02f),steel);
            for (int side=-1;side<=1;side+=2)
            {
                Shape(sink,"Rolled rim",new Vector3(side*.286f,.182f,0),new Vector3(.047f,.018f,1.16f),steel);
                Shape(sink,"End cap",new Vector3(0,.182f,side*.55f),new Vector3(.57f,.018f,.06f),steel);
                Shape(sink,"Strainer",new Vector3(-.10f,.016f,side*.27f),new Vector3(.092f,.004f,.092f),new Color(.13f,.16f,.18f),PrimitiveType.Cylinder);
                for (int slot=-2;slot<=2;slot++)
                    Shape(sink,"Grille",new Vector3(-.10f+slot*.013f,.021f,side*.27f),new Vector3(.006f,.003f,.064f),steel);
                Shape(sink,"Brace",new Vector3(side*.26f,-.49f,0),new Vector3(.028f,.028f,1.05f),steel);
            }
            Shape(sink,"Splashback",new Vector3(-.297f,.25f,0),new Vector3(.014f,.18f,1.16f),steel);
            Shape(sink,"Aerator",new Vector3(-.04f,.399f,0),new Vector3(.036f,.032f,.036f),steel,PrimitiveType.Cylinder);
            Shape(sink,"Mixer",new Vector3(-.24f,.23f,0),new Vector3(.056f,.07f,.056f),steel,PrimitiveType.Cylinder);
            Shape(sink,"Lever",new Vector3(-.24f,.273f,.055f),new Vector3(.024f,.018f,.115f),steel);
            Shape(sink,"Tap",new Vector3(-.24f,.27f,0),new Vector3(.033f,.35f,.033f),steel);
            Shape(sink,"Spout",new Vector3(-.14f,.43f,0),new Vector3(.22f,.032f,.032f),steel);
        }

        public void Plate(bool kitchenPrepared = false)
        {
            var source = desk.broth.PotVisual.transfer;
            var root = source.bowlSurface.parent;
            meal.position = root.position;
            meal.gameObject.SetActive(true);
            MovePart(root.Find("RiceNoodle_Bowl"),false);
            if (kitchenPrepared)
            {
                root.Find("CookedNoodleAnchor/NoodlePortion_Cooked").gameObject.SetActive(true);
                source.bowlSurface.gameObject.SetActive(true);
                source.bowlSurface.position = root.position + Vector3.up*.058f;
                source.bowlSurface.localScale = new Vector3(.16f,.001f,.16f);
                var props = new MaterialPropertyBlock();
                props.SetColor("_BaseColor",new Color(.85f,.18f,.055f,.8f));
                source.bowlSurface.GetComponent<Renderer>().SetPropertyBlock(props);
                for (int i=0;i<3;i++)
                {
                    var part = source.toppings[i];
                    part.gameObject.SetActive(true);
                    MovePart(part,true);
                    part.localPosition = new Vector3(.031f*(i-1),.064f,.013f*(i%2));
                    part.localScale *= .76f;
                }
            }
            MovePart(root.Find("CookedNoodleAnchor"),true);
            MovePart(source.bowlSurface,true);
            if (!kitchenPrepared)
                foreach (var topping in source.toppings)
                    if (topping.gameObject.activeInHierarchy) MovePart(topping,true);
            meal.position = counter;
        }

        void MovePart(Transform part,bool edible)
        {
            originals.Add((part,part.parent,part.localPosition,part.localRotation,part.localScale));
            if (edible) food.Add(part);
            part.SetParent(meal,true);
        }

        public void ResetMeal()
        {
            StopAllCoroutines();
            Guest.Reset();
            waitingTime = 0;
            leaving = false;
            warningUntil = 0;
            foreach (var original in originals)
            {
                original.part.SetParent(original.parent,false);
                original.part.SetLocalPositionAndRotation(original.position,original.rotation);
                original.part.localScale = original.scale;
                original.part.gameObject.SetActive(true);
            }
            originals.Clear();
            food.Clear();
            sticks.SetLocalPositionAndRotation(new Vector3(.025f,-.024f,.002f),Quaternion.Euler(90,0,0));
            utensils.SetParent(null,false);
            utensils.gameObject.SetActive(false);
            meal.rotation = Quaternion.identity;
            meal.GetComponent<Collider>().enabled = true;
            meal.gameObject.SetActive(false);
            stains.gameObject.SetActive(false);
            cloth.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            Guest?.Dispose();
            foreach (var material in materials.Values) Destroy(material);
        }

        public void Use(Kind kind,int number)
        {
            if (!CanUse(kind,number)) return;
            switch (State)
            {
                case Phase.Cutlery:
                    utensils.gameObject.SetActive(true);
                    desk.Advance(Phase.SetSpoon);
                    Carry();
                    break;
                case Phase.SetSpoon:
                    utensils.SetParent(meal,false);
                    utensils.SetLocalPositionAndRotation(new Vector3(.007f,.115f,0),Quaternion.Euler(0,0,-20));
                    desk.Advance(Phase.Pickup);
                    break;
                case Phase.Pickup:
                    meal.GetComponent<Collider>().enabled = false;
                    desk.Advance(Phase.Deliver);
                    Carry();
                    break;
                case Phase.Deliver:
                    if (number != Table)
                    {
                        warning = $"这是 {number:00} 桌，请送到 {Table:00} 桌";
                        warningUntil = Time.time + 3;
                        desk.flow.NotifyError(warning);
                        return;
                    }
                    var offset = Table switch
                    {
                        7 or 8 => Vector3.back*.19f,
                        9 => Vector3.right*.12f,
                        _ => Vector3.left*.19f
                    };
                    meal.SetPositionAndRotation(TablePosition + offset,Quaternion.LookRotation(-offset));
                    meal.GetComponent<Collider>().enabled = true;
                    stains.position = meal.position;
                    desk.Advance(Phase.Eating);
                    StartCoroutine(Dine());
                    break;
                case Phase.Clear:
                    meal.GetComponent<Collider>().enabled = false;
                    desk.Advance(Phase.Return);
                    Carry();
                    break;
                case Phase.Return:
                    meal.SetPositionAndRotation(sink.position + new Vector3(0,.016f,-.26f),Quaternion.identity);
                    desk.Advance(Phase.Wipe);
                    break;
                case Phase.Wipe:
                    desk.Advance(Phase.Cleaning);
                    StartCoroutine(Wipe());
                    break;
            }
        }

        void LateUpdate()
        {
            if (!desk || Guest == null || desk.flow.IsPaused) return;
            if (Table > 0 && State >= Phase.Printing && State <= Phase.Deliver)
            {
                waitingTime += Time.deltaTime;
                Guest.Wait(waitingTime);
            }
            if (desk.InDining) Carry();
        }

        void Carry()
        {
            bool cutlery = State == Phase.SetSpoon;
            if (!cutlery && State != Phase.Deliver && State != Phase.Return) return;
            var item = cutlery ? utensils : meal;
            var position = cameraView.TransformPoint(new Vector3(.125f,-.178f,.425f));
            var facing = Quaternion.Euler(0,cameraView.eulerAngles.y,0);
            item.SetPositionAndRotation(position,facing);
        }

        IEnumerator Dine()
        {
            var restPosition = sticks.localPosition;
            var restRotation = sticks.localRotation;
            for (float t=0;t<6;t+=desk.flow.IsPaused ? 0 : Time.deltaTime)
            {
                Guest.Eat(t,sticks,meal.position);
                foreach (var item in food)
                {
                    if (!desk.flow.IsPaused)
                        item.position -= Vector3.up * (.008f * Time.deltaTime);
                }
                yield return null;
            }
            foreach (var item in food) item.gameObject.SetActive(false);
            sticks.SetLocalPositionAndRotation(restPosition,restRotation);
            leaving = true;
            yield return Guest.Leave();
            stains.gameObject.SetActive(true);
            desk.Advance(Phase.Clear);
        }

        IEnumerator Wipe()
        {
            cloth.gameObject.SetActive(true);
            for (float t=0;t<1;t+=desk.flow.IsPaused ? 0 : Time.deltaTime/1.6f)
            {
                cloth.localPosition = new Vector3(Mathf.Sin(t*6*Mathf.PI)*.094f,.012f,Mathf.Lerp(-.09f,.09f,t));
                yield return null;
            }
            stains.gameObject.SetActive(false);
            desk.Advance(Phase.Collected);
        }
    }
}
