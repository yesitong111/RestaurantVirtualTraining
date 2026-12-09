using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 番茄切配交互入口：按站点角色推进拿起 / 放台 / 切配 / 入容器。
    /// </summary>
    public class TomatoDicingInteractable : MonoBehaviour, IInteractable
    {
        public enum StationRole
        {
            WholeTomato = 0,
            Workbench = 1,
            GarnishContainer = 2
        }

        [SerializeField] private string displayName = "番茄";
        [SerializeField] private StationRole role = StationRole.WholeTomato;
        [SerializeField] private TomatoDicingController dicingController;
        [SerializeField] private BrothPreparationController brothController;
        [SerializeField] private bool requireAwaitSharedToppings = true;

        public StationRole Role => role;
        public TomatoDicingController DicingController => dicingController;

        public void Configure(
            TomatoDicingController dicing,
            BrothPreparationController broth,
            StationRole stationRole,
            string name)
        {
            dicingController = dicing;
            brothController = broth;
            role = stationRole;
            displayName = name;
        }

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (dicingController == null) return string.Empty;
            if (dicingController.IsBusy) return "操作中…";
            if (!IsInToppingsStep()) return $"{displayName}（等待配菜步骤）";

            switch (role)
            {
                case StationRole.WholeTomato:
                    return dicingController.State == TomatoDicingState.WholeAvailable
                        ? "[E] 拿起完整番茄"
                        : "完整番茄";
                case StationRole.Workbench:
                    if (dicingController.State == TomatoDicingState.Held)
                        return "[E] 放到切配操作台";
                    if (dicingController.State == TomatoDicingState.OnWorkbench)
                        return "[E] 切配番茄";
                    if (dicingController.State == TomatoDicingState.Dicing)
                        return "正在切配…";
                    return "切配操作台";
                case StationRole.GarnishContainer:
                    return dicingController.State == TomatoDicingState.DicedReady
                        ? "[E] 放入配菜容器"
                        : "配菜容器";
                default:
                    return displayName;
            }
        }

        public bool CanInteract()
        {
            if (dicingController == null || dicingController.IsBusy) return false;
            if (!IsInToppingsStep()) return false;

            return role switch
            {
                StationRole.WholeTomato => dicingController.State == TomatoDicingState.WholeAvailable,
                StationRole.Workbench => dicingController.State == TomatoDicingState.Held
                                         || dicingController.State == TomatoDicingState.OnWorkbench,
                StationRole.GarnishContainer => dicingController.State == TomatoDicingState.DicedReady,
                _ => false
            };
        }

        public void Interact()
        {
            if (!CanInteract()) return;

            switch (role)
            {
                case StationRole.WholeTomato:
                    dicingController.TryPickupWhole();
                    break;
                case StationRole.Workbench:
                    if (dicingController.State == TomatoDicingState.Held)
                        dicingController.TryPlaceOnWorkbench();
                    else if (dicingController.State == TomatoDicingState.OnWorkbench)
                        dicingController.TryStartDicing();
                    break;
                case StationRole.GarnishContainer:
                    dicingController.TryMoveDicedToGarnishContainer();
                    break;
            }
        }

        public void OnFocusEnter() { }
        public void OnFocusExit() { }

        private bool IsInToppingsStep()
        {
            if (!requireAwaitSharedToppings) return true;
            if (brothController == null)
                brothController = FindAnyObjectByType<BrothPreparationController>();
            return brothController != null
                   && !brothController.IsBusy
                   && brothController.State == BrothPreparationState.AwaitSharedToppings;
        }
    }
}
