using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 控制面板启动熬制交互：条件满足后进入 Cooking。
    /// </summary>
    public class ChickenStockCookInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Stock Control Panel";
        [SerializeField] private ChickenStockPreparationController controller;

        public void SetController(ChickenStockPreparationController c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;

            if (controller.State == ChickenStockState.LidClosed)
            {
                return "[E] Start Chicken Stock Preparation";
            }

            if (controller.State == ChickenStockState.Cooking)
            {
                int sec = Mathf.FloorToInt(controller.CookElapsed);
                int total = Mathf.RoundToInt(controller.CookDuration);
                return $"Cooking: {sec} / {total}s";
            }

            if (controller.State >= ChickenStockState.StockReady)
            {
                return "Chicken Stock Ready";
            }

            if (controller.State < ChickenStockState.ChickenLoaded) return "[E] Add Chicken First";
            if (controller.State < ChickenStockState.AromaticsPrepared) return "[E] Load Aromatics First";
            if (controller.State < ChickenStockState.AromaticsPlaced) return "[E] Place Basket First";
            if (controller.State < ChickenStockState.WaterFilled) return "[E] Fill Water First";
            return "[E] Close Lid First";
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            // 允许在未就绪时交互以显示错误提示
            return controller.State <= ChickenStockState.Cooking;
        }

        public void Interact()
        {
            controller?.TryStartCooking();
        }

        public void OnFocusEnter() { }

        public void OnFocusExit() { }
    }
}
