using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    public class BrothInductionInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "电磁炉";
        [SerializeField] private BrothPreparationController controller;

        public void Configure(BrothPreparationController prep) => controller = prep;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            switch (controller.State)
            {
                case BrothPreparationState.AwaitHeatStart:
                    return "[E] 启动加热";
                case BrothPreparationState.Heating:
                    return $"加热中：{Mathf.RoundToInt(controller.HeatProgress * 100f)}%";
                case BrothPreparationState.BrothReady:
                    return "汤底已完成";
                default:
                    return "[E] 请先完成备料再加热";
            }
        }

        public bool CanInteract()
        {
            return controller != null && !controller.IsBusy &&
                   controller.State <= BrothPreparationState.AwaitHeatStart;
        }

        public void Interact() => controller?.TryStartHeating();
        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
