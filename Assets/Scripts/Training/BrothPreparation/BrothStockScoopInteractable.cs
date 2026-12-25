using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>鸡汤设备舀汤点：仅在汤勺已拿起且步骤正确时可用；未就绪会提示错误。</summary>
    public class BrothStockScoopInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "鸡汤舀取点";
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
            if (!controller.IsLadleHeld) return "[E] 请先拿起汤勺";
            if (!controller.IsStockReady) return "鸡汤尚未熬制完成";
            if (controller.LadleHasStock) return "汤勺已装鸡汤";
            return controller.State == BrothPreparationState.AwaitStockScoop
                ? "[E] 舀取鸡汤"
                : "当前不能舀取鸡汤";
        }

        public bool CanInteract()
        {
            return controller != null && ladle != null && !controller.IsBusy &&
                   (!controller.StockController || controller.DebugStartWithStockReady ||
                       (!controller.StockController.IsBusy && !controller.StockController.IsLidClosed)) &&
                   controller.IsLadleHeld && !controller.LadleHasStock &&
                   controller.State == BrothPreparationState.AwaitStockScoop;
        }

        public void Interact()
        {
            if (controller == null || ladle == null || controller.IsBusy) return;
            if (!controller.IsLadleHeld || controller.LadleHasStock) return;
            if (controller.State != BrothPreparationState.AwaitStockScoop) return;

            if (!controller.IsStockReady)
            {
                controller.ShowError("鸡汤尚未熬制完成，无法舀取");
                return;
            }

            if (controller.StockController && controller.StockController.IsLidClosed && !controller.DebugStartWithStockReady)
            {
                controller.ShowError("先对准锅盖把手打开锅盖");
                return;
            }
            ladle.PlayScoopMotion(() => controller.TryScoopStock());
        }

        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
