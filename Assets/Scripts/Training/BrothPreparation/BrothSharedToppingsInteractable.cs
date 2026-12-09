using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    public class BrothSharedToppingsInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "公共配菜区";
        [SerializeField] private BrothPreparationController controller;

        public void Configure(BrothPreparationController prep) => controller = prep;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (controller.State != BrothPreparationState.AwaitSharedToppings)
                return "公共配菜区";
            if (!controller.IsTomatoReadyForToppings)
                return "[E] 请先完成番茄切配";
            return "[E] 加入公共配菜";
        }

        public bool CanInteract()
        {
            return controller != null && !controller.IsBusy &&
                   controller.State == BrothPreparationState.AwaitSharedToppings &&
                   controller.IsTomatoReadyForToppings;
        }

        public void Interact() => controller?.TryAddSharedToppings();
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
