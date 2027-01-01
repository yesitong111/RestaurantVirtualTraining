using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using Phase = RestaurantVirtualTraining.UI.TrainingApp.TicketDesk.Phase;
using Kind = RestaurantVirtualTraining.UI.TrainingApp.TicketPoint.Kind;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed class DiningService : MonoBehaviour
    {
        TicketDesk desk;
        Transform meal, rack, stains, cloth, utensils;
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
        readonly Vector3 counter = new(1.51f,.9665f,-3.05f);
        internal int Slot { get; private set; }
        internal int Seat;
        internal Phase Stage;
        internal Vector3 Pass => counter + Vector3.back * (Slot == 0 ? .132f : .94f + (Slot-1)*.28f);
        int Table => Seat > 0 ? Seat : desk.Table;
        Phase State => Seat > 0 ? Stage : Slot == 0 ? desk.State : Phase.Off;

        void Advance(Phase next)
        {
            if (Seat > 0) desk.Shift.Change(this,next);
            else desk.Advance(next);
        }

        public (string key,string label,bool wait) Guide => State switch
        {
            Phase.Cutlery => (rack.name,"取一双筷子和汤勺",false),
            Phase.SetSpoon => (meal.name,"放入汤勺，配好筷子",false),
            Phase.Pickup => (meal.name,$"出餐口取餐 · {Table:00} 桌",false),
            Phase.Deliver => (tables[Table].name,$"送餐至 {Table:00} 桌",false),
            Phase.Eating => (meal.name,leaving ? Guest.Message : $"{Table:00} 桌用餐中",true),
            Phase.Clear => (desk.Wash.DirtyName(Slot),$"收拾 {Table:00} 桌餐具",false),
            Phase.Return => desk.Wash.Guide,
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

            Phase.Wipe => kind == Kind.Stains,
            _ => false
        };

        public void Setup(TicketDesk owner, int index = 0, DiningService shared = null)
        {
            Slot = index;
            desk = owner;
            cameraView = GameObject.FindWithTag("MainCamera").transform;
            foreach (var point in FindObjectsByType<TicketPoint>(FindObjectsInactive.Include))
                if (point.desk == owner && point.kind == Kind.Customer && point.table > 0)
                    tables[point.table] = point.transform;

            meal = Station("Dining bowl",Kind.Meal,new Vector3(.22f,.14f,.22f));
            stains = Station("Table cleanup",Kind.Stains,new Vector3(.32f,.06f,.30f));
            rack = desk.Wash.Rack;
            BuildSetting(owner);
        }

        void BuildSetting(TicketDesk owner)
        {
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
            Guest = new DiningGuest(owner,mobile,strands,Slot);
            ResetMeal();
        }

        Transform Station(string label,Kind kind,Vector3 size)
        {
            var go = new GameObject(Slot == 0 ? label : label+" "+Slot);
            go.layer = 6;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            box.center = Vector3.up * size.y * .5f;
            var point = go.AddComponent<TicketPoint>();
            point.desk = desk;
            point.kind = kind;
            if (kind == Kind.Meal || kind == Kind.Stains) point.owner = this;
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
            meal.position = Pass;
        }

        Transform prepared;

        // Copy only the visible meshes so concurrent orders never share a kitchen controller.
        Transform CopyVisual(Transform source, Vector3 offset, bool edible)
        {
            var group = new GameObject(source.name).transform;
            group.SetParent(prepared,false);
            group.localPosition = offset;
            foreach (var mesh in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mesh.sharedMesh || !mesh.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                var copy = new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                copy.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                copy.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                copy.transform.SetParent(group,false);
                copy.transform.SetLocalPositionAndRotation(mesh.transform.position-source.position,mesh.transform.rotation);
                copy.transform.localScale = mesh.transform.lossyScale;
            }
            if (edible) food.Add(group);
            return group;
        }

        internal void Prepare(BrothOrderDefinition item)
        {
            var source = desk.broth.PotVisual.transfer;
            var root = source.bowlSurface.parent;
            meal.position = Pass;
            meal.gameObject.SetActive(true);
            prepared = new GameObject(item.DisplayName).transform;
            prepared.SetParent(meal,false);
            CopyVisual(root.Find("RiceNoodle_Bowl"),Vector3.zero,false);
            CopyVisual(root.Find("CookedNoodleAnchor"),Vector3.up*.022f,true);
            var soup = CopyVisual(source.bowlSurface,Vector3.up*.058f,true).GetComponentInChildren<MeshRenderer>();
            soup.transform.localScale = new Vector3(.16f,.001f,.16f);
            var props = new MaterialPropertyBlock();
            props.SetColor("_BaseColor",item.RequiredFlavor switch
            {
                BrothFlavorType.Tomato => new Color(.85f,.18f,.055f,.8f),
                BrothFlavorType.Spicy => new Color(.52f,.055f,.012f,.89f),
                _ => new Color(.98f,.73f,.35f,.74f)
            });
            soup.SetPropertyBlock(props);
            string meat = item.RequiredMeat switch
            {
                BrothMeatType.Beef => "BeefRolls",
                BrothMeatType.Pork => "Luncheon",
                _ => "ChickenPieces"
            };
            foreach (var part in source.toppings)
            {
                if (part.name != meat && part.name != "Garnishes" && part.name != "Two slices") continue;
                float x = part.name == meat ? .032f : part.name == "Garnishes" ? -.032f : 0;
                CopyVisual(part,new Vector3(x,.064f,0),true).localScale = Vector3.one*.76f;
            }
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
            Seat = 0;
            Stage = Phase.Off;
            if (prepared)
            {
                prepared.gameObject.SetActive(false);
                Destroy(prepared.gameObject);
            }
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
            sticks.GetChild(1).localRotation = Quaternion.identity;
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
                    desk.flow.LogStep("cutlery","取筷子和汤勺","Serve",1);
                    Advance(Phase.SetSpoon);
                    Carry();
                    break;
                case Phase.SetSpoon:
                    utensils.SetParent(meal,false);
                    utensils.SetLocalPositionAndRotation(new Vector3(.007f,.115f,0),Quaternion.Euler(0,0,-20));
                    desk.flow.LogStep("spoon","放入汤勺并配好筷子","Serve",1);
                    Advance(Phase.Pickup);
                    break;
                case Phase.Pickup:
                    meal.GetComponent<Collider>().enabled = false;
                    desk.flow.LogStep("pickup",$"端取餐品 · {Table:00} 桌","Serve",1);
                    Advance(Phase.Deliver);
                    Carry();
                    break;
                case Phase.Deliver:
                    if (number != Table)
                    {
                        warning = $"这是 {number:00} 桌，请送到 {Table:00} 桌";
                        warningUntil = Time.time + 3;
                        desk.flow.LogStep("deliver",$"尝试送到 {number:00} 桌","Serve",2,$"核对桌号后送往 {Table:00} 桌");
                        desk.flow.ShowTicket(warning);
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
                    if (desk.flow.IsDeliveryExam)
                    {
                        desk.flow.Exam.Deliver();
                        return;
                    }
                    desk.flow.LogStep("deliver",$"送达 {Table:00} 桌","Serve",2);
                    Advance(Phase.Eating);
                    StartCoroutine(Dine());
                    break;
                case Phase.Clear:
                    meal.GetComponent<Collider>().enabled = false;
                    desk.Wash.TakeReturn(Slot, () => Advance(Phase.Wipe));
                    Advance(Phase.Return);
                    Carry();
                    break;
                case Phase.Wipe:
                    desk.flow.LogStep("wipe",$"擦拭 {Table:00} 桌","Wipe",1);
                    Advance(Phase.Cleaning);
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
            if (!cutlery && State != Phase.Deliver) return;
            var item = cutlery ? utensils : meal;
            var position = cameraView.TransformPoint(new Vector3(.125f,-.178f,.425f));
            var facing = Quaternion.Euler(0,cameraView.eulerAngles.y,0);
            item.SetPositionAndRotation(position,facing);
        }

        IEnumerator Dine()
        {
            var restPosition = sticks.localPosition;
            var restRotation = sticks.localRotation;
            for (float t=0;t<(desk.flow.FrontOnly ? 24 : 6);t+=desk.flow.IsPaused ? 0 : Time.deltaTime)
            {
                Guest.Eat(t,sticks,meal.position);
                foreach (var item in food)
                {
                    if (!desk.flow.IsPaused)
                        item.position -= Vector3.up * ((desk.flow.FrontOnly ? .002f : .008f) * Time.deltaTime);
                }
                yield return null;
            }
            foreach (var item in food) item.gameObject.SetActive(false);
            sticks.GetChild(1).localRotation = Quaternion.identity;
            sticks.SetLocalPositionAndRotation(restPosition,restRotation);
            // Keep each table’s returned dishes alive independently of receipt cleanup.
            var served = desk.Shift.Orders[Slot].Item;
            desk.Wash.SetDirty(Slot, meal.position, served.RequiredFlavor);
            meal.gameObject.SetActive(false);
            leaving = true;
            yield return desk.Shift.Exit(Guest);
            stains.gameObject.SetActive(true);
            Advance(Phase.Clear);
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
            Advance(Phase.Collected);
        }
    }
}
