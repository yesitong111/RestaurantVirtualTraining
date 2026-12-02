using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    public class ChickenStockWaterInteractableV2 : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Stock Pot Faucet";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (controller.IsFaucetOpen) return "[E] Close Faucet";
            if (controller.State >= ChickenStockStateV2.WaterFilled && controller.WaterProgress >= 0.999f)
            {
                return "[E] Water Full";
            }

            if (controller.State < ChickenStockStateV2.AromaticsPlaced)
            {
                if (controller.State < ChickenStockStateV2.ChickenLoaded) return "[E] Add Chicken First";
                if (controller.State < ChickenStockStateV2.AromaticsPrepared) return "[E] Load Aromatics First";
                return "[E] Place Basket First";
            }

            return "[E] Fill Water";
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            return controller.State <= ChickenStockStateV2.WaterFilled || controller.IsFaucetOpen;
        }

        public void Interact() => controller?.TryToggleFaucet();
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
