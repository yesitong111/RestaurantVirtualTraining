using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// V2 翻盖：作为熬制前闸门（布尔），不占用流程状态枚举。
    /// </summary>
    public class ChickenStockLidInteractableV2 : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Stock Pot Lid";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (controller.State < ChickenStockStateV2.WaterFilled) return "[E] Fill Water First";
            if (controller.State == ChickenStockStateV2.Cooking) return "[E] Wait Until Cooking Is Complete";
            if (controller.State == ChickenStockStateV2.StockReady)
            {
                return controller.IsLidClosed ? "[E] Open Lid" : "[E] Close Lid";
            }

            return controller.IsLidClosed ? "Lid Closed" : "[E] Close Lid";
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            if (controller.State < ChickenStockStateV2.WaterFilled) return true;
            if (controller.State == ChickenStockStateV2.Cooking) return true;
            if (controller.State == ChickenStockStateV2.StockReady) return true;
            return !controller.IsLidClosed;
        }

        public void Interact() => controller?.TryToggleLid();
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
