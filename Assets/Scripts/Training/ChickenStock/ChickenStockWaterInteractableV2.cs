using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    public class ChickenStockWaterInteractableV2 : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "煮汤机水龙头";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (controller.IsFaucetOpen) return "[E] 关闭水龙头";
            if (controller.State >= ChickenStockStateV2.WaterFilled && controller.WaterProgress >= 0.999f)
            {
                return "[E] 水已加满";
            }

            return "[E] 加水";
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            return controller.State == ChickenStockStateV2.Empty || controller.IsFaucetOpen;
        }

        public void Interact() => controller?.TryToggleFaucet();
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
