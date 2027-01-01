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
        public enum Phase { Off, Waiting, Selecting, Arriving, Counter, Printing, Printed, InHand, Hung, Preparing, Ready, Match, Cutlery, SetSpoon, Pickup, Deliver, Eating, Clear, Return, Wipe, Cleaning, Washing, Collected }
        public TrainingAppFlowController flow;
        public BrothPreparationController broth;
        public ChickenStockPreparationControllerV2 stock;
        public Transform front, kitchen, hook;
        public TMP_Text frontText, kitchenText, title, hint;
        public Button destination;
        public Phase State { get; private set; }
        public string Summary { get; private set; }
        public bool Active => State != Phase.Off;
        public bool TakingOrder => State == Phase.Selecting || terminal?.IsOpen == true;
        public string storeName = "米线大王 · 训练店";
        BrothOrderDefinition requested;
        [Range(0,1f/3)] public float counterRate = .15f;
        [Tooltip("训练示例单价，单位为分，按菜单顺序配置")]
        public int[] priceCents = { 1800, 2200, 2400 };
        public decimal Price(int index) => index>=0 && index<priceCents.Length ? Mathf.Max(0,priceCents[index])/100m : 0;
        public OrderReceipt Receipt { get; private set; }
        CounterTerminal terminal;
        string payment;
        public bool AtCounter => State == Phase.Counter;
        public string Next => State switch
        {
            Phase.Washing => Wash.Hint,
            Phase.Waiting => stock.IsStockReady ? "对准桌码或吧台电脑按 E 下单" : stock.GetStepHintText(),
            Phase.Counter => "顾客等候代点，请对准吧台电脑按 E",
            Phase.Arriving => string.IsNullOrEmpty(Dining.Guest.Message) ? "等候顾客进店" : Dining.Guest.Message,
            Phase.Preparing => "后厨正在备餐，请在出餐口等候",
            Phase.Printing => "前台与后厨正在同步出票",
            Phase.Printed => "取下电磁炉旁的后厨小票",
            Phase.InHand => "把小票挂在电磁炉上方的票夹上",
            Phase.Ready => table == 0 ? "回前台确认打包" : "查看碗下后厨联，记住票号、桌号和餐品",
            Phase.Match => flow.IsDeliveryExam ? "到吧台查看前台联，核对两联" : "核对吧台前台联 · " + Summary,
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

        private int table, serial;
        private bool counter;
        private Vector3 home;
        private string defaultTitle, defaultHint;

        public ClosingShift Closing { get; private set; }

        private void Awake()
        {
            Wash = gameObject.AddComponent<Dishwashing>();
            Wash.Setup(this);
            Closing = gameObject.AddComponent<ClosingShift>();
            Closing.Install(this);
            Dining = gameObject.AddComponent<DiningService>();
            primary = Dining;
            Dining.Setup(this);
            Shift = new ServiceShift(this,primary);
            AlignPrinter("KitchenPrinter",kitchen,TicketPoint.Kind.Kitchen);
            AlignPrinter("ReceiptPrinter",front,TicketPoint.Kind.Front);
            home = kitchen.position;
            defaultTitle = title.text;
            defaultHint = hint.text;
            terminal = new CounterTerminal(this);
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
            Closing.ResetShift();
            Receipt = null;
            terminal?.Reset();
            counter = false;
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
            if (State == Phase.Waiting) broth.TicketHint = "备汤后在桌码或吧台电脑下单";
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
            if (AtCounter) return kind == TicketPoint.Kind.Customer && number == 0;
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
            if (flow.IsDeliveryExam && flow.Exam.Tick()) return;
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
                    counter = number == 0;
                    if (counter)
                    {
                        if (!AtCounter && UnityEngine.InputSystem.Keyboard.current?.shiftKey.isPressed == true)
                        {
                            OpenTakeaway();
                        }
                        else if (AtCounter)
                        {
                            flow.OpenTerminal();
                            terminal.Open(table,Shift.Current?.Item ?? requested);
                        }
                        else
                        {
                            State = Phase.Arriving;
                            StartCoroutine(Welcome());
                        }
                    }
                    else
                    {
                        table = number;
                        State = Phase.Selecting;
                        flow.ShowOrderSelect();
                        title.text = "桌码 · " + Place;
                        hint.text = "选择米线后下单，前台和后厨各出一联";
                    }
                    break;
                case TicketPoint.Kind.Kitchen:
                    kitchen.gameObject.SetActive(false);
                    flow.LogStep("paper","取下后厨联");
                    State = Phase.InHand;
                    break;
                case TicketPoint.Kind.Rail:
                    kitchen.position = hook.position;
                    kitchen.gameObject.SetActive(true);
                    flow.LogStep("hang","挂好后厨小票");
                    State = Phase.Hung;
                    break;
                case TicketPoint.Kind.Front:
                    if (State == Phase.Ready)
                    {
                        flow.LogStep("check","核对前台联并放行","Serve");
                        Advance(table == 0 ? Phase.Collected : Phase.Cutlery);
                    }
                    else flow.ShowTicket(Summary);
                    break;
            }
            UpdateGate();
        }

        private string Place => table == 0 ? "打包" : $"{table:00} 桌 · 堂食";

        // The existing full-workflow takeaway route has no table or seated guest.
        internal void OpenTakeaway()
        {
            counter = true;
            table = 0;
            requested = null;
            State = Phase.Counter;
            flow.OpenTerminal();
            terminal.Open(0,null);
        }

        IEnumerator Welcome()
        {
            table = Random.Range(1,10);
            requested = flow.AvailableOrders[Random.Range(0,flow.AvailableOrders.Length)];
            yield return Dining.Guest.Enter(Dining.TablePosition,table,false);
            yield return new WaitForSeconds(1);
            yield return Dining.Guest.ApproachCounter();
            Summary = $"吧台代点 · {table:00} 桌 · {requested.DisplayName} ×1";
            State = Phase.Counter;
            UpdateGate();
        }

        public void Cancel()
        {
            terminal.Close();
            State = counter && table>0 ? Phase.Counter : Phase.Waiting;
            RestoreMenu();
            UpdateGate();
        }

        internal void Confirm(int seat,int index,string method)
        {
            if (!AtCounter || !terminal.IsOpen) return;
            var order = Shift.Current;
            var item = flow.AvailableOrders[index];
            if (order != null)
            {
                if (order.Table != seat || order.Item != item || order.Receipt != null) return;
                order.Receipt = Settle(seat,item,true,method);
                terminal.Close();
                Shift.Change(order.Service,Phase.Printing);
                flow.ResumeFromCounter();
                return;
            }
            if (table != seat || (table > 0 && item != requested)) return;
            payment = method;
            State = Phase.Selecting;
            flow.OnSelectOrderIndex(index);
            if (State == Phase.Selecting) State = Phase.Counter;
        }

        internal OrderReceipt Settle(int seat,BrothOrderDefinition item,bool assisted,string method="扫码支付")
        {
            flow.LogStep(assisted?"pay":"scan",(assisted?"吧台收款":"扫码下单")+" · "+item.DisplayName,assisted?"Order":"",2);
            return new OrderReceipt($"A{++serial:000}",seat,item,assisted,
                Price(System.Array.IndexOf(flow.AvailableOrders,item)),method,System.DateTime.Now,storeName);
        }

        public void Issue(BrothOrderDefinition item)
        {
            RestoreMenu();
            terminal.Close();
            Receipt = Settle(table,item,counter,counter ? payment : "扫码支付");
            Summary = $"{Receipt.Id} · {Place} · {item.DisplayName} ×1";
            if (counter)
            {
                if (table>0) StartCoroutine(Dining.Guest.Enter(Dining.TablePosition,table,false,true));
                StartCoroutine(Print());
            }
            else
            {
                State = Phase.Arriving;
                StartCoroutine(SeatCustomer());
            }
            UpdateGate();
        }

        internal void Focus(ServiceShift.Order order)
        {
            Dining = order.Service;
            State = order.State;
            table = order.Table;
            Summary = flow.IsDeliveryExam && State <= Phase.Match ? "核对单号、桌号和餐品" :
                order.Receipt != null ? order.Summary : order.Assisted
                ? $"吧台代点 · {table:00} 桌 · {order.Item.DisplayName} ×1" : "等候扫码下单";
            UpdateGate();
        }

        internal static void WriteText(TMP_Text text,string body,bool cook)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = 2;
            text.fontSizeMax = cook ? 9 : 6.7f;
            text.richText = true;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            text.text = body;
            text.transform.localPosition = new Vector3(-.002f,.088f,0);
        }

        IEnumerator SeatCustomer()
        {
            yield return Dining.Guest.Enter(Dining.TablePosition, table, true);
            yield return Print();
        }

        IEnumerator Print()
        {
            State = Phase.Printing;
            yield return PrintPair(Receipt);
            State = Phase.Printed;
            UpdateGate();
        }

        internal IEnumerator PrintPair(OrderReceipt receipt)
        {
            kitchen.position = home;
            WriteText(frontText,receipt.Front,false);
            WriteText(kitchenText,receipt.Kitchen,true);
            terminal.Printed(receipt);
            flow.LogStep("printed","前台及后厨双联出票");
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
                Shift.Receive(Receipt);
            }
        }

        internal void Advance(Phase next)
        {
            State = next;
            if (next == Phase.Collected) flow.RequestFinishFromHud();
        }
    }
}
