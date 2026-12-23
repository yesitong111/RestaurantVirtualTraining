using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    public class ChickenStockChickenInteractableV2 : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "整鸡投放区";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => controller && controller.TrayClosed ? "整鸡备料盒" : displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (controller.TrayClosed) return "[E] 打开整鸡备料盒";
            return controller.State == ChickenStockStateV2.WaterFilled ? "[E] 放入整鸡" : "[E] 整鸡已放入";
        }

        public bool CanInteract()
        {
            return controller != null && !controller.IsBusy && controller.State == ChickenStockStateV2.WaterFilled;
        }

        public void Interact()
        {
            if (!CanInteract()) return;
            if (controller.TrayClosed) controller.OpenPrepTray();
            else controller.TryLoadChicken();
        }
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
