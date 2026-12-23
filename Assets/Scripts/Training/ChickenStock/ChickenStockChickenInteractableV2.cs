using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    public class ChickenStockChickenInteractableV2 : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "整鸡投放区";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            return controller.State == ChickenStockStateV2.WaterFilled ? "[E] 放入整鸡" : "[E] 整鸡已放入";
        }

        public bool CanInteract()
        {
            return controller != null && !controller.IsBusy && controller.State == ChickenStockStateV2.WaterFilled;
        }

        public void Interact() => controller?.TryLoadChicken();
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
