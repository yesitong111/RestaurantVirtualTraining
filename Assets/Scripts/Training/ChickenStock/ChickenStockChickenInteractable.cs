using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 整鸡装载交互：瞄准装鸡区域按 E，将整鸡动画放入熬汤槽。
    /// </summary>
    public class ChickenStockChickenInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Whole Chicken Load Zone";
        [SerializeField] private ChickenStockPreparationController controller;

        public void SetController(ChickenStockPreparationController c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (controller.State == ChickenStockState.Empty)
            {
                return "[E] Add Chicken";
            }

            return "[E] Chicken Already Loaded";
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            return controller.State == ChickenStockState.Empty;
        }

        public void Interact()
        {
            controller?.TryLoadChicken();
        }

        public void OnFocusEnter() { }

        public void OnFocusExit() { }
    }
}
