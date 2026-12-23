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
        Transform cameraView;
        readonly Dictionary<int, Transform> tables = new();
        readonly List<(Transform part, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)> originals = new();
        readonly List<Transform> food = new();
        readonly Dictionary<Color, Material> materials = new();
        readonly Color steel = new(.57f,.62f,.65f);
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
            Phase.Eating => (meal.name,$"{Table:00} 桌用餐中",true),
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
                Shape(rack,"Holder",new Vector3(i*.119f-.06f,.061f,0),new Vector3(.112f,.122f,.112f),steel);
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
                material.SetFloat("_Metallic",color == steel ? .72f : 0);
                material.SetFloat("_Smoothness",color == wood ? .28f : .64f);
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
            Shape(sink,"Tap",new Vector3(-.24f,.27f,0),new Vector3(.033f,.35f,.033f),steel);
            Shape(sink,"Spout",new Vector3(-.14f,.43f,0),new Vector3(.22f,.032f,.032f),steel);
        }

        public void Plate()
        {
            var source = desk.broth.PotVisual.transfer;
            var root = source.bowlSurface.parent;
            meal.position = root.position;
            meal.gameObject.SetActive(true);
            MovePart(root.Find("RiceNoodle_Bowl"),false);
            MovePart(root.Find("CookedNoodleAnchor"),true);
            MovePart(source.bowlSurface,true);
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
                    var top = tables[Table].position;
                    meal.SetPositionAndRotation(top + Vector3.left*.19f,Quaternion.identity);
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
            if (desk.InDining && !desk.flow.IsPaused) Carry();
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
            // Compress the customer's meal into a short training interval.
            for (float t=0;t<6;t+=desk.flow.IsPaused ? 0 : Time.deltaTime)
            {
                foreach (var item in food)
                {
                    if (!desk.flow.IsPaused)
                        item.position -= Vector3.up * (.008f * Time.deltaTime);
                }
                yield return null;
            }
            foreach (var item in food) item.gameObject.SetActive(false);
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
