using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // 一次实训对应一份订单。菜单打开期间保留开店熬出的鸡汤和训练计时。
    public class TicketDesk : MonoBehaviour
    {
        public enum Phase { Off, Waiting, Selecting, Arriving, Printing, Printed, InHand, Hung, Preparing, Ready, Cutlery, SetSpoon, Pickup, Deliver, Eating, Clear, Return, Wipe, Cleaning, Collected }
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
            Phase.Waiting => stock.IsStockReady ? "对准桌码或顾客收银屏按 E 下单" : stock.GetStepHintText(),
            Phase.Arriving => Dining.Guest.Message,
            Phase.Preparing => "后厨正在备餐，请在出餐口等候",
            Phase.Printed when flow.FrontOnly => "取前台联，核对桌号和菜品",
            Phase.Printing => "前台与后厨正在同步出票",
            Phase.Printed => "取下电磁炉旁的后厨小票",
            Phase.InHand => "把小票挂在电磁炉上方的票夹上",
            Phase.Ready => "回前台核对小票，确认" + (table == 0 ? "打包" : $"送至 {table:00} 桌"),
            _ => InDining ? Dining.Instruction : null
        };
        public int Table => table;
        public DiningService Dining { get; private set; }
        public bool InDining => State >= Phase.Cutlery && State < Phase.Collected;
        private int table, serial;
        private bool counter;
        private Vector3 home;
        private string defaultTitle, defaultHint;

        private void Awake()
        {
            Dining = gameObject.AddComponent<DiningService>();
            Dining.Setup(this);
            home = kitchen.position;
            defaultTitle = title.text;
            defaultHint = hint.text;
            destination.onClick.AddListener(ChangeTable);
        }

        public void ResetDesk(bool enable)
        {
            StopAllCoroutines();
            Dining.ResetMeal();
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
            if (flow.FrontOnly && State == Phase.Printed) return kind == TicketPoint.Kind.Front;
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
                    else if (flow.FrontOnly && State == Phase.Printed)
                    {
                        State = Phase.Preparing;
                        StartCoroutine(Prepare());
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
            string id = $"A{++serial:000}";
            Summary = $"{id} · {Place} · {item.DisplayName} ×1";
            string body = $"{id}   {Place}\n─────────\n{item.DisplayName} ×1\n{item.FlavorLabel}料包\n{item.MeatLabel}\n标准配菜 · 番茄两片";
            frontText.text = "前台联\n" + body;
            kitchenText.text = "后厨联\n" + body;
            if (table > 0)
            {
                State = Phase.Arriving;
                StartCoroutine(SeatCustomer());
            }
            else StartCoroutine(Print());
            UpdateGate();
        }

        public void StartFrontTraining(BrothOrderDefinition item)
        {
            table = 4;
            counter = false;
            Issue(item);
        }

        IEnumerator SeatCustomer()
        {
            yield return Dining.Guest.Enter(Dining.TablePosition, table, !counter);
            yield return Print();
        }

        IEnumerator Prepare()
        {
            for (float t = 0; t < 4; t += flow.IsPaused ? 0 : Time.deltaTime)
                yield return null;
            Dining.Plate(true);
            State = Phase.Ready;
            UpdateGate();
        }

        private IEnumerator Print()
        {
            State = Phase.Printing;
            front.gameObject.SetActive(true);
            kitchen.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += flow.IsPaused ? 0 : Time.deltaTime / .85f)
            {
                front.localScale = kitchen.localScale = new Vector3(1, Mathf.Lerp(.03f, 1, t), 1);
                yield return null;
            }
            front.localScale = kitchen.localScale = Vector3.one;
            State = Phase.Printed;
            UpdateGate();
        }

        public void ReadyForPickup()
        {
            if (State != Phase.Hung) return;
            if (table > 0) Dining.Plate();
            State = Phase.Ready;
        }

        internal void Advance(Phase next)
        {
            State = next;
            if (next == Phase.Collected) flow.RequestFinishFromHud();
        }
    }
}
