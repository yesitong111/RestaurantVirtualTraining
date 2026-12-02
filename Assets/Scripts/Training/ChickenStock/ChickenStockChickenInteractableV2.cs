using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    public class ChickenStockChickenInteractableV2 : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Whole Chicken Load Zone";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            return controller.State == ChickenStockStateV2.Empty ? "[E] Add Chicken" : "[E] Chicken Already Loaded";
        }

        public bool CanInteract()
        {
            return controller != null && !controller.IsBusy && controller.State == ChickenStockStateV2.Empty;
        }

        public void Interact() => controller?.TryLoadChicken();
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
