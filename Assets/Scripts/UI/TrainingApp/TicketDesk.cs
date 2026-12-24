using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;

namespace RestaurantVirtualTraining.UI.TrainingApp
{

    public class TicketDesk : MonoBehaviour
    {
        public enum Phase { Off, Waiting, Selecting, Arriving, Printing, Printed, InHand, Hung, Preparing, Ready, Match, Cutlery, SetSpoon, Pickup, Deliver, Eating, Clear, Return, Wipe, Cleaning, Washing, Collected }
        public TrainingAppFlowController flow;
        public BrothPreparationController broth;
        public ChickenStockPreparationControllerV2 stock;
        public Transform front, kitchen, hook;
        public TMP_Text frontText, kitchenText, title, hint;
        public Button destination;
        public Phase State { get; private set; }
        public string Summary { get; private set; }
        public bool Active => State != Phase.Off;
        public bool TakingOrder => State == Phase.Selecting;
        public string Next => State switch
        {
            Phase.Washing => Wash.Hint,
            Phase.Waiting => stock.IsStockReady ? "对准桌码或顾客收银屏按 E 下单" : stock.GetStepHintText(),
            Phase.Arriving => string.IsNullOrEmpty(Dining.Guest.Message) ? "等候顾客进店" : Dining.Guest.Message,
            Phase.Preparing => "后厨正在备餐，请在出餐口等候",
            Phase.Printing => "前台与后厨正在同步出票",
            Phase.Printed => "取下电磁炉旁的后厨小票",
            Phase.InHand => "把小票挂在电磁炉上方的票夹上",
            Phase.Ready => table == 0 ? "回前台确认打包" : "查看碗下后厨联，记住票号、桌号和餐品",
            Phase.Match => "核对吧台前台联 · " + Summary,
            _ => InDining ? Dining.Instruction : null
        };
        public int Table => table;
        public DiningService Dining { get; private set; }
        public bool InDining => State >= Phase.Cutlery && State < Phase.Washing;
        public ServiceShift Shift { get; private set; }
        public Dishwashing Wash { get; private set; }
        public void BeginWash(bool practice = false)
        {
            State = Phase.Washing;
            Wash.Begin(practice);
        }

        internal void FinishWash()
        {
            Summary = Wash.Report;
            Advance(Phase.Collected);
        }

        DiningService primary;
        BrothOrderDefinition selected;
        string ticketId;
        private int table, serial;
        private bool counter;
        private Vector3 home;
        private string defaultTitle, defaultHint;

        private void Awake()
        {
            Wash = gameObject.AddComponent<Dishwashing>();
            Wash.Setup(this);
            Dining = gameObject.AddComponent<DiningService>();
            primary = Dining;
            Dining.Setup(this);
            Shift = new ServiceShift(this,primary);
            AlignPrinter("KitchenPrinter",kitchen,TicketPoint.Kind.Kitchen);
            AlignPrinter("ReceiptPrinter",front,TicketPoint.Kind.Front);
            home = kitchen.position;
            defaultTitle = title.text;
            defaultHint = hint.text;
            destination.onClick.AddListener(ChangeTable);
        }

        void AlignPrinter(string model, Transform paper, TicketPoint.Kind kind)
        {
            var printer = GameObject.Find(model);
            if (!printer || !printer.TryGetComponent<Renderer>(out var renderer)) return;
            var bounds = renderer.bounds;
            paper.position = new Vector3(bounds.center.x,bounds.max.y,bounds.center.z);
            if (kind == TicketPoint.Kind.Front) paper.rotation = Quaternion.Euler(0,180,0);
            foreach (var point in FindObjectsByType<TicketPoint>())
                if (point.desk == this && point.kind == kind)
                    point.transform.position = paper.position + Vector3.up*.035f;
        }

        public void ResetDesk(bool enable)
        {
            StopAllCoroutines();
            Shift.Reset();
            Wash.ResetBatch();
            Dining = primary;
            table = 0;
            State = enable ? Phase.Waiting : Phase.Off;
            Summary = "";
            front.gameObject.SetActive(false);
            kitchen.gameObject.SetActive(false);
            kitchen.position = home;
            front.localScale = kitchen.localScale = Vector3.one;
            RestoreMenu();
            UpdateGate();
        }

        private void UpdateGate()
        {
            broth.TicketHint = Active && State < Phase.Hung ? Next ?? "等待下单" : null;
            if (State == Phase.Waiting) broth.TicketHint = "备汤后在桌码或顾客收银屏下单";
        }

        private void RestoreMenu()
        {
            title.text = defaultTitle;
            hint.text = defaultHint;
            destination.interactable = false;
            hint.raycastTarget = false;
        }

        public bool CanUse(TicketPoint.Kind kind, int number = 0)
        {
            if (!Active || !flow.IsSessionActive || flow.CurrentScreen != TrainingUiScreen.TrainingHud) return false;
            if (kind is TicketPoint.Kind.CounterCopy or TicketPoint.Kind.BowlCopy) return Shift.CanRead(kind,number);
            if (Shift.Current != null && !InDining) return false;
            if (InDining) return Dining.CanUse(kind, number);
            return kind switch
            {
                TicketPoint.Kind.Customer => State == Phase.Waiting && stock.IsStockReady,
                TicketPoint.Kind.Kitchen => State == Phase.Printed,
                TicketPoint.Kind.Rail => State == Phase.InHand,
                TicketPoint.Kind.Front => State >= Phase.Printed && State <= Phase.Ready,
                _ => false
            };
        }

        public void Use(TicketPoint.Kind kind, int number)
        {
            if (!CanUse(kind, number)) return;
            if (kind is TicketPoint.Kind.CounterCopy or TicketPoint.Kind.BowlCopy)
            {
                Shift.Check(kind,number);
                return;
            }
            if (InDining)
            {
                Dining.Use(kind, number);
                return;
            }
            switch (kind)
            {
                case TicketPoint.Kind.Customer:
                    State = Phase.Selecting;
                    table = number;
                    counter = number == 0;
                    flow.ShowOrderSelect();
                    destination.interactable = hint.raycastTarget = counter;
                    DrawDestination();
                    break;
                case TicketPoint.Kind.Kitchen:
                    kitchen.gameObject.SetActive(false);
                    State = Phase.InHand;
                    break;
                case TicketPoint.Kind.Rail:
                    kitchen.position = hook.position;
                    kitchen.gameObject.SetActive(true);
                    State = Phase.Hung;
                    break;
                case TicketPoint.Kind.Front:
                    if (State == Phase.Ready)
                    {
                        Advance(table == 0 ? Phase.Collected : Phase.Cutlery);
                    }
                    else flow.ShowTicket(Summary);
                    break;
            }
            UpdateGate();
        }

        private string Place => table == 0 ? "打包" : $"{table:00} 桌 · 堂食";

        private void ChangeTable()
        {
            if (!TakingOrder || !counter) return;
            table = (table + 1) % 10;
            DrawDestination();
        }

        private void DrawDestination()
        {
            title.text = (counter ? "收银台" : "桌码") + " · " + Place;
            hint.text = counter ? "【点击切换打包 / 桌号】 选一份米线下单" : "选择米线后下单，前台和后厨各出一联";
        }

        public void Cancel()
        {
            State = Phase.Waiting;
            RestoreMenu();
            UpdateGate();
        }

        public void Issue(BrothOrderDefinition item)
        {
            RestoreMenu();
            selected = item;
            string id = ticketId = NextId();
            Summary = $"{id} · {Place} · {item.DisplayName} ×1";
            string body = $"{id}   {Place}\n─────────\n{item.DisplayName} ×1\n{item.FlavorLabel}料包\n{item.MeatLabel}\n标准配菜 · 番茄两片";
            WriteText(frontText,"前台联\n"+body);
            WriteText(kitchenText,"后厨联\n"+body);
            if (table > 0)
            {
                State = Phase.Arriving;
                StartCoroutine(SeatCustomer());
            }
            else StartCoroutine(Print());
            UpdateGate();
        }

        internal string NextId() => $"A{++serial:000}";

        internal void Focus(ServiceShift.Order order)
        {
            Dining = order.Service;
            State = order.State;
            table = order.Table;
            Summary = string.IsNullOrEmpty(order.Id) ? "等候扫码下单" : order.Summary;
            UpdateGate();
        }

        internal static void WriteText(TMP_Text text,string body)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = 5;
            text.fontSizeMax = 12;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.text = body;
            text.transform.localPosition = new Vector3(-.002f,.088f,0);
        }

        IEnumerator SeatCustomer()
        {
            yield return Dining.Guest.Enter(Dining.TablePosition, table, !counter);
            yield return Print();
        }

        IEnumerator Print()
        {
            State = Phase.Printing;
            yield return PrintPair(null);
            State = Phase.Printed;
            UpdateGate();
        }

        internal IEnumerator PrintPair(string body)
        {
            kitchen.position = home;
            if (body != null)
            {
                WriteText(frontText,"前台联\n"+body);
                WriteText(kitchenText,"后厨联\n"+body);
            }
            front.gameObject.SetActive(true);
            kitchen.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += flow.IsPaused ? 0 : Time.deltaTime / .85f)
            {
                front.localScale = kitchen.localScale = new Vector3(1, Mathf.Lerp(.03f, 1, t), 1);
                yield return null;
            }
            front.localScale = kitchen.localScale = Vector3.one;
        }

        public void ReadyForPickup()
        {
            if (State != Phase.Hung) return;
            if (table == 0) State = Phase.Ready;
            else
            {
                Dining.Plate();
                Shift.Receive(ticketId,table,selected);
            }
        }

        internal void Advance(Phase next)
        {
            State = next;
            if (next == Phase.Collected) flow.RequestFinishFromHud();
        }
    }
}
