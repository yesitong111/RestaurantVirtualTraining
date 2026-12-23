using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using Phase = RestaurantVirtualTraining.UI.TrainingApp.TicketDesk.Phase;
using Kind = RestaurantVirtualTraining.UI.TrainingApp.TicketPoint.Kind;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed class ServiceShift
    {
        public sealed class Order
        {
            public DiningService Service;
            public TicketPoint Front, Kitchen;
            public string Id;
            public BrothOrderDefinition Item;
            public int Table => Service.Seat;
            public Phase State => Service.Stage;
            public string Summary => $"{Id} · {Table:00} 桌 · {Item.DisplayName} ×1";
            public string Body => $"{Id}   {Table:00} 桌\n{Item.DisplayName} ×1\n{Item.FlavorLabel}料包\n{Item.MeatLabel}\n番茄两片 · 标准配菜";
        }

        readonly TicketDesk desk;
        readonly Order[] pool = new Order[3];
        readonly List<Order> orders = new();
        public IReadOnlyList<Order> Orders => orders;
        public Order Current { get; private set; }
        public int Completed => orders.Count(o => o.State == Phase.Collected);
        public float Progress => orders.Count == 0 ? 0 : orders.Average(o =>
            Mathf.InverseLerp((int)Phase.Waiting,(int)Phase.Collected,(int)o.State));
        public string Report => string.Join(" / ",orders.Select(o => o.Summary));
        bool printing, departing;
        int entering;
        float Delta => desk.flow.IsPaused ? 0 : Time.deltaTime;

        public ServiceShift(TicketDesk owner, DiningService primary)
        {
            desk = owner;
            for (int i=0;i<pool.Length;i++)
            {
                var service = i==0 ? primary : owner.gameObject.AddComponent<DiningService>();
                if (i>0) service.Setup(owner,i,primary);
                pool[i] = new Order
                {
                    Service = service,
                    Front = Paper(owner.front,Kind.CounterCopy,i),
                    Kitchen = Paper(owner.kitchen,Kind.BowlCopy,i)
                };
            }
        }

        TicketPoint Paper(Transform template, Kind kind, int index)
        {
            var paper = Object.Instantiate(template);
            paper.name = kind+" "+index;
            paper.gameObject.SetActive(false);
            paper.gameObject.layer = 6;
            var hit = paper.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = Vector3.up*.088f;
            hit.size = new Vector3(.025f,.176f,.12f);
            var point = paper.gameObject.AddComponent<TicketPoint>();
            point.desk = desk;
            point.kind = kind;
            point.table = index;
            return point;
        }

        public void Reset()
        {
            foreach (var o in pool)
            {
                o.Service.ResetMeal();
                o.Front.gameObject.SetActive(false);
                o.Kitchen.gameObject.SetActive(false);
            }
            orders.Clear();
            Current = null;
            printing = departing = false;
            entering = 0;
        }

        public void Begin(BrothOrderDefinition[] menu)
        {
            var seats = Object.FindObjectsByType<TicketPoint>()
                .Where(p => p.desk == desk && p.kind == Kind.Customer && p.table>0)
                .Select(p => p.table).Distinct().OrderBy(_ => Random.value).ToArray();
            var dishes = menu.Where(m => m).OrderBy(_ => Random.value).ToArray();
            int count = Mathf.Min(pool.Length,seats.Length);
            float arrival = 0;
            for (int i=0;i<count;i++)
            {
                var order = pool[i];
                order.Service.Seat = seats[i];
                order.Service.Stage = Phase.Arriving;
                order.Item = i < 2 ? dishes[i%dishes.Length] : dishes[Random.Range(0,dishes.Length)];
                orders.Add(order);
                arrival += i==0 ? Random.Range(.3f,1.6f) : Random.Range(1.9f,3.6f);
                entering++;
                desk.StartCoroutine(Visit(order,arrival));
            }
            Select(orders[0]);
        }

        IEnumerator Delay(float seconds)
        {
            for (float t=0;t<seconds;t+=Delta) yield return null;
        }

        IEnumerator Visit(Order order,float arrival)
        {
            yield return Delay(arrival);
            var service = order.Service;
            yield return service.Guest.Enter(service.TablePosition,order.Table,true);
            entering--;
            while (printing || desk.flow.IsPaused) yield return null;
            printing = true;
            order.Id = desk.NextId();
            Change(service,Phase.Printing);
            yield return desk.PrintPair(order.Body);
            yield return Delay(.65f);
            Place(order.Front,order.Body,CounterPosition(service.Slot));
            desk.front.gameObject.SetActive(false);
            desk.kitchen.gameObject.SetActive(false);
            var rail = desk.hook.position + Vector3.forward*(service.Slot-1)*.14f;
            SetPaper(order.Kitchen,order.Body,rail,Quaternion.identity);
            printing = false;
            Change(service,Phase.Preparing);
            yield return Delay(Random.Range(4f,7f));
            service.Prepare(order.Item);
            Place(order.Kitchen,order.Body,service.Pass);
            Change(service,Phase.Ready);
        }

        // In the combined exercise the kitchen has already cooked the selected order.
        public void Receive(string id,int table,BrothOrderDefinition item)
        {
            var order = pool[0];
            order.Id = id;
            order.Item = item;
            order.Service.Seat = table;
            order.Service.Stage = Phase.Ready;
            orders.Add(order);
            desk.front.gameObject.SetActive(false);
            desk.kitchen.gameObject.SetActive(false);
            Place(order.Front,order.Body,CounterPosition(0));
            Place(order.Kitchen,order.Body,order.Service.Pass);
            Select(order);
        }

        static Vector3 CounterPosition(int slot) => new(1.443f,.9665f,-3.27f-.205f*((slot+1)%3));

        void Place(TicketPoint point,string body,Vector3 origin)
        {
            SetPaper(point,body,origin+Vector3.right*.172f,Quaternion.Euler(0,180,-90));
            var text = point.GetComponentInChildren<TMP_Text>(true);
            text.transform.rotation = Quaternion.LookRotation(Vector3.down,Vector3.left);
        }

        void SetPaper(TicketPoint point,string body,Vector3 position,Quaternion rotation)
        {
            var paper = point.transform;
            paper.SetPositionAndRotation(position,rotation);
            paper.localScale = Vector3.one;
            var text = paper.GetComponentInChildren<TMP_Text>(true);
            text.transform.localRotation = Quaternion.Euler(0,90,0);
            TicketDesk.WriteText(text,(point.kind==Kind.BowlCopy ? "后厨联" : "前台联")+"\n"+body);
            point.gameObject.SetActive(true);
        }

        public IEnumerator Exit(DiningGuest guest)
        {
            while (departing || entering>0 || desk.flow.IsPaused) yield return null;
            departing = true;
            yield return guest.Leave();
            departing = false;
        }

        public bool CanRead(Kind kind,int slot)
        {
            if (slot<0 || slot>=orders.Count || Current==null) return false;
            if (kind==Kind.CounterCopy) return Current.State==Phase.Match && orders[slot].State is Phase.Match or Phase.Ready or Phase.Preparing;
            return kind==Kind.BowlCopy && orders[slot].State==Phase.Ready && Current.State==Phase.Ready;
        }

        public string Read(int slot) => orders[slot].Summary;

        public void Check(Kind kind,int slot)
        {
            if (!CanRead(kind,slot)) return;
            var order = orders[slot];
            if (kind==Kind.BowlCopy)
            {
                order.Service.Stage = Phase.Match;
                Select(order);
                return;
            }
            if (order != Current)
            {
                desk.flow.NotifyError($"票号不符，请找 {Current.Id} · {Current.Table:00} 桌");
                return;
            }
            order.Front.gameObject.SetActive(false);
            order.Kitchen.gameObject.SetActive(false);
            Change(order.Service,Phase.Cutlery);
        }

        void Select(Order order)
        {
            Current = order;
            desk.Focus(order);
        }

        public void Change(DiningService service,Phase state)
        {
            service.Stage = state;
            if (Current==null) return;
            // Finish the receipt check or the object already in hand before switching tables.
            if (Current.Service != service && Current.State is Phase.Match or Phase.Cutlery or
                Phase.SetSpoon or Phase.Pickup or Phase.Deliver or Phase.Clear or Phase.Return or Phase.Wipe or Phase.Cleaning) return;
            if (Current.Service == service && state is not (Phase.Collected or Phase.Eating or Phase.Preparing or Phase.Printing))
            {
                Select(Current);
                return;
            }
            var next = orders.FirstOrDefault(o=>o.State==Phase.Ready)
                ?? orders.FirstOrDefault(o=>o.State==Phase.Clear)
                ?? orders.FirstOrDefault(o=>o.State!=Phase.Collected);
            if (next!=null) Select(next);
            else
            {
                desk.Focus(Current);
                desk.flow.RequestFinishFromHud();
            }
        }
    }
}
