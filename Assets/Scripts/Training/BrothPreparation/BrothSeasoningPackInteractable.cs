using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    public class BrothSeasoningPackInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "调味料包";
        [SerializeField] private BrothFlavorType flavor = BrothFlavorType.Original;
        [SerializeField] private BrothPreparationController controller;
        [SerializeField] private SeasoningPackTearPresenter tearPresenter;

        public BrothFlavorType Flavor => flavor;

        public void Configure(BrothPreparationController prep, BrothFlavorType f, string name)
        {
            controller = prep;
            flavor = f;
            displayName = name;
            if (tearPresenter == null) tearPresenter = GetComponent<SeasoningPackTearPresenter>();
        }

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (controller.State != BrothPreparationState.AwaitSeasoning)
                return $"{displayName}（等待选料步骤）";
            if (tearPresenter != null && tearPresenter.IsBusy) return "撕开料包中…";
            if (tearPresenter != null && !tearPresenter.IsTorn)
                return $"[E] 撕开并加入{displayName}";
            return $"[E] 选择{displayName}";
        }

        public bool CanInteract()
        {
            if (tearPresenter != null && tearPresenter.IsBusy) return false;
            return controller != null && !controller.IsBusy &&
                   controller.State == BrothPreparationState.AwaitSeasoning;
        }

        public void Interact()
        {
            if (controller == null) return;
            if (tearPresenter != null && !tearPresenter.IsTorn)
            {
                tearPresenter.PlayTearThen(() => controller.TrySelectSeasoning(flavor));
                return;
            }
            controller.TrySelectSeasoning(flavor);
        }

        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
