using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public class TicketPoint : MonoBehaviour, IInteractable
    {
        public enum Kind { Customer, Front, Kitchen, Rail, Rack, Meal, Sink, Stains, BowlCopy, CounterCopy }
        public TicketDesk desk;
        public Kind kind;
        public int table;
        public DiningService owner;
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
        public bool CanInteract() => desk && (!owner || owner == desk.Dining) && desk.CanUse(kind, table);
        public void Interact() { if (CanInteract()) desk.Use(kind, table); }
        public string GetTargetName() => kind switch
        {
            Kind.BowlCopy => "碗下后厨联",
            Kind.CounterCopy => "吧台前台联",
            Kind.Customer => table == 0 ? "吧台点餐电脑" : $"{table:00} 桌",
            Kind.Kitchen => "后厨打印机",
            Kind.Front => "前台打印机",
            Kind.Rack => "筷勺架",
            Kind.Meal => "出餐碗",
            Kind.Sink => "餐具回收槽",
            Kind.Stains => "桌面",
            _ => "挂单夹"
        };
        public string GetInteractionPrompt() => desk.InDining ? "[E] " + (kind == Kind.Customer ? $"送至 {table:00} 桌" : desk.Dining.Instruction) : "[E] " + (kind switch
        {
            Kind.BowlCopy => desk.flow.IsDeliveryExam ? "查看碗下后厨联" : "读后厨联 " + desk.Shift.Read(table),
            Kind.CounterCopy => "核对前台联 " + desk.Shift.Read(table),
            Kind.Customer => table == 0 ? (desk.AtCounter ? "吧台代点" : "接待堂食顾客    [Shift+E] 打包") : $"扫码点单 · {table:00} 桌",
            Kind.Kitchen => "取后厨联 " + desk.Summary,
            Kind.Rail => "挂单 " + desk.Summary,
            _ => (desk.State == TicketDesk.Phase.Ready ? "确认出餐 " : "核对前台联 ") + desk.Summary
        });
    }
}
