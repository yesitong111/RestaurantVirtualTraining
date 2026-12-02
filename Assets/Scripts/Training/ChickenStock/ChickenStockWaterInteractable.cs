using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 鸡汤设备水龙头交互：出水、液面升高、满水位停止；复用项目 IInteractable / E 键。
    /// </summary>
    public class ChickenStockWaterInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Stock Pot Faucet";
        [SerializeField] private ChickenStockPreparationController controller;

        public void SetController(ChickenStockPreparationController c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;

            if (controller.IsFaucetOpen)
            {
                return "[E] Close Faucet";
            }

            if (controller.State >= ChickenStockState.WaterFilled && controller.WaterProgress >= 0.999f)
            {
                return "[E] Water Full";
            }

            if (controller.State < ChickenStockState.AromaticsPlaced)
            {
                if (controller.State < ChickenStockState.ChickenLoaded) return "[E] Add Chicken First";
                if (controller.State < ChickenStockState.AromaticsPrepared) return "[E] Load Aromatics First";
                return "[E] Place Basket First";
            }

            return "[E] Fill Water";
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            // 水满且龙头已关时仍可瞄准查看提示，但不重复涨水
            return controller.State <= ChickenStockState.WaterFilled || controller.IsFaucetOpen;
        }

        public void Interact()
        {
            controller?.TryToggleFaucet();
        }

        public void OnFocusEnter() { }

        public void OnFocusExit() { }
    }
}
