using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// V2 香料篮交互：仅装入葱姜蒜与放入槽内。放入后全程浸泡，无提篮操作。
    /// </summary>
    public class ChickenStockBasketInteractableV2 : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Aromatics Basket";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;

            switch (controller.State)
            {
                case ChickenStockStateV2.Empty:
                    return "[E] Add Chicken First";
                case ChickenStockStateV2.ChickenLoaded:
                    return "[E] Load Ginger, Garlic and Spring Onion";
                case ChickenStockStateV2.AromaticsPrepared:
                    return "[E] Place Basket into Stock";
                case ChickenStockStateV2.Cooking:
                    return "Aromatics Basket Soaking";
                case ChickenStockStateV2.StockReady:
                    return "Chicken Stock Ready";
                default:
                    return string.Empty;
            }
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            return controller.State == ChickenStockStateV2.Empty
                   || controller.State == ChickenStockStateV2.ChickenLoaded
                   || controller.State == ChickenStockStateV2.AromaticsPrepared
                   || controller.State == ChickenStockStateV2.Cooking;
        }

        public void Interact()
        {
            if (controller == null) return;

            switch (controller.State)
            {
                case ChickenStockStateV2.Empty:
                    controller.ShowError("Add Chicken First");
                    break;
                case ChickenStockStateV2.ChickenLoaded:
                    controller.TryPrepareAromatics();
                    break;
                case ChickenStockStateV2.AromaticsPrepared:
                    controller.TryPlaceBasket();
                    break;
                case ChickenStockStateV2.Cooking:
                    controller.ShowError("Keep Aromatics Basket in Stock");
                    break;
                default:
                    controller.ShowError("Keep Aromatics Basket in Stock");
                    break;
            }
        }

        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
