using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 香料篮单一交互入口：装入葱姜蒜 → 放入熬汤槽 → 熬制完成后提起。
    /// 篮体 Transform 仅由 PreparationController 驱动，避免多脚本抢占。
    /// </summary>
    public class ChickenStockBasketInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Aromatics Basket";
        [SerializeField] private ChickenStockPreparationController controller;

        public void SetController(ChickenStockPreparationController c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;

            switch (controller.State)
            {
                case ChickenStockState.Empty:
                    return "[E] Add Chicken First";
                case ChickenStockState.ChickenLoaded:
                    return "[E] Load Ginger, Garlic and Spring Onion";
                case ChickenStockState.AromaticsPrepared:
                    return "[E] Place Basket into Stock";
                case ChickenStockState.Cooking:
                    return "[E] Wait Until Cooking Is Complete";
                case ChickenStockState.StockReady:
                    return "[E] Lift Aromatics Basket";
                case ChickenStockState.AromaticsRemoved:
                    return "Chicken Stock Ready";
                default:
                    return string.Empty;
            }
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;

            switch (controller.State)
            {
                case ChickenStockState.ChickenLoaded:
                case ChickenStockState.AromaticsPrepared:
                case ChickenStockState.StockReady:
                    return true;
                case ChickenStockState.Empty:
                case ChickenStockState.Cooking:
                    // 允许瞄准后看到错误提示文案（Interact 会 ShowError）
                    return true;
                default:
                    return false;
            }
        }

        public void Interact()
        {
            if (controller == null) return;

            switch (controller.State)
            {
                case ChickenStockState.Empty:
                    controller.ShowError("Add Chicken First");
                    break;
                case ChickenStockState.ChickenLoaded:
                    controller.TryPrepareAromatics();
                    break;
                case ChickenStockState.AromaticsPrepared:
                    controller.TryPlaceBasket();
                    break;
                case ChickenStockState.Cooking:
                    controller.ShowError("Wait Until Cooking Is Complete");
                    break;
                case ChickenStockState.StockReady:
                    controller.TryLiftBasket();
                    break;
            }
        }

        public void OnFocusEnter() { }

        public void OnFocusExit() { }
    }
}
