using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    public class BrothMeatChoiceInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "肉类";
        [SerializeField] private BrothMeatType meat = BrothMeatType.Beef;
        [SerializeField] private BrothPreparationController controller;

        public void Configure(BrothPreparationController prep, BrothMeatType m, string name)
        {
            controller = prep;
            meat = m;
            displayName = name;
        }

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            return controller.State == BrothPreparationState.AwaitMeat
                ? $"[E] 加入{displayName}"
                : $"{displayName}（等待选肉步骤）";
        }

        public bool CanInteract()
        {
            return controller != null && !controller.IsBusy &&
                   controller.State == BrothPreparationState.AwaitMeat;
        }

        public void Interact() => controller?.TrySelectMeat(meat);
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
