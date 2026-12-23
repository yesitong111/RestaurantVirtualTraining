using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public class TicketPoint : MonoBehaviour, IInteractable
    {
        public enum Kind { Customer, Front, Kitchen, Rail }
        public TicketDesk desk;
        public Kind kind;
        public int table;
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
        public bool CanInteract() => desk && desk.CanUse(kind);
        public void Interact() => desk.Use(kind, table);
        public string GetTargetName() => kind switch
        {
            Kind.Customer => table == 0 ? "顾客点单屏" : $"{table:00} 桌",
            Kind.Kitchen => "后厨打印机",
            Kind.Front => "前台打印机",
            _ => "挂单夹"
        };
        public string GetInteractionPrompt() => "[E] " + (kind switch
        {
            Kind.Customer => table == 0 ? "收银台点单" : $"扫码点单 · {table:00} 桌",
            Kind.Kitchen => "取后厨联 " + desk.Summary,
            Kind.Rail => "挂单 " + desk.Summary,
            _ => (desk.State == TicketDesk.Phase.Ready ? "确认出餐 " : "核对前台联 ") + desk.Summary
        });
    }
}
