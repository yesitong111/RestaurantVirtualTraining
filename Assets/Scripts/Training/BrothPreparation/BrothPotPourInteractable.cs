using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    public class BrothPotPourInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "汤底锅";
        [SerializeField] private BrothPreparationController controller;
        [SerializeField] private BrothLadleController ladle;

        public void Configure(BrothPreparationController prep, BrothLadleController ladleCtrl)
        {
            controller = prep;
            ladle = ladleCtrl;
        }

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (controller.State == BrothPreparationState.AwaitStockPour && controller.LadleHasStock)
                return "[E] 倒入鸡汤";
            if (controller.State > BrothPreparationState.AwaitStockPour)
                return "汤底锅已有鸡汤";
            return "等待倒入鸡汤";
        }

        public bool CanInteract()
        {
            return controller != null && ladle != null && !controller.IsBusy &&
                   controller.State == BrothPreparationState.AwaitStockPour &&
                   controller.LadleHasStock;
        }

        public void Interact()
        {
            if (!CanInteract()) return;
            ladle.PlayPourMotion(() => controller.TryPourStock());
        }

        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
