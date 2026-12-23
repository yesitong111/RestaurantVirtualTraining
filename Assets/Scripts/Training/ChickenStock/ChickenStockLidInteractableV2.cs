using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// V2 翻盖：作为熬制前闸门（布尔），不占用流程状态枚举。
    /// </summary>
    public class ChickenStockLidInteractableV2 : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "煮汤机锅盖";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (controller.State < ChickenStockStateV2.AromaticsPlaced) return "[E] 请先浸入香料盒";
            if (controller.State == ChickenStockStateV2.Cooking) return "[E] 请等待熬煮完成";
            if (controller.State == ChickenStockStateV2.StockReady)
            {
                return controller.IsLidClosed ? "[E] 打开锅盖" : "[E] 关闭锅盖";
            }

            return controller.IsLidClosed ? "锅盖已关闭" : "[E] 关闭锅盖";
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            if (controller.State < ChickenStockStateV2.AromaticsPlaced) return true;
            if (controller.State == ChickenStockStateV2.Cooking) return true;
            if (controller.State == ChickenStockStateV2.StockReady) return true;
            return !controller.IsLidClosed;
        }

        public void Interact() => controller?.TryToggleLid();
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
