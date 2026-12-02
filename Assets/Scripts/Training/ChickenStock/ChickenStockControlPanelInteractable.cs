using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 控制面板三步交互：开机 → 选择炖煮模式 → 启动熬制。每次 E 只推进一步。
    /// </summary>
    public class ChickenStockControlPanelInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Stock Control Panel";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;

            switch (controller.State)
            {
                case ChickenStockStateV2.WaterFilled:
                    return "[E] Power On";
                case ChickenStockStateV2.PowerOn:
                    return "[E] Select Simmer Mode";
                case ChickenStockStateV2.SimmerModeSelected:
                    return controller.IsLidClosed
                        ? "[E] Start Chicken Stock"
                        : "[E] Close Lid First";
                case ChickenStockStateV2.Cooking:
                    return $"Cooking: {Mathf.RoundToInt(controller.CookingProgress * 100f)}%";
                case ChickenStockStateV2.StockReady:
                    return "Chicken Stock Ready";
                default:
                    if (controller.State < ChickenStockStateV2.ChickenLoaded) return "[E] Add Chicken First";
                    if (controller.State < ChickenStockStateV2.AromaticsPrepared) return "[E] Load Aromatics First";
                    if (controller.State < ChickenStockStateV2.AromaticsPlaced) return "[E] Place Basket First";
                    if (controller.State < ChickenStockStateV2.WaterFilled) return "[E] Fill Water First";
                    return "[E] Power On";
            }
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            return controller.State <= ChickenStockStateV2.Cooking;
        }

        public void Interact()
        {
            if (controller == null) return;

            switch (controller.State)
            {
                case ChickenStockStateV2.WaterFilled:
                    controller.TryPowerOn();
                    break;
                case ChickenStockStateV2.PowerOn:
                    controller.TrySelectSimmerMode();
                    break;
                case ChickenStockStateV2.SimmerModeSelected:
                    controller.TryStartCooking();
                    break;
                case ChickenStockStateV2.Cooking:
                    // 防重入：熬制中再按 E 不重新启动
                    controller.ShowError("Already Cooking");
                    break;
                default:
                    controller.TryPowerOn();
                    break;
            }
        }

        public void OnFocusEnter() { }

        public void OnFocusExit() { }
    }
}
