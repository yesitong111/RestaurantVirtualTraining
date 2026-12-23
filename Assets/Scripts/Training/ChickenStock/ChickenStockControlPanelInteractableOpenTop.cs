using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 敞口熬煮控制面板：开机 → 选模式 → 开始熬制。不含任何关盖提示。
    /// </summary>
    public class ChickenStockControlPanelInteractableOpenTop : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "煮汤机控制面板";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;

            switch (controller.State)
            {
                case ChickenStockStateV2.AromaticsPlaced:
                    return "[E] 开机";
                case ChickenStockStateV2.PowerOn:
                    return "[E] 选择小火模式";
                case ChickenStockStateV2.SimmerModeSelected:
                    return "[E] 开始熬制鸡汤";
                case ChickenStockStateV2.Cooking:
                    return $"熬煮中：{Mathf.RoundToInt(controller.CookingProgress * 100f)}%";
                case ChickenStockStateV2.StockReady:
                    return "鸡汤已完成";
                default:
                    if (controller.State == ChickenStockStateV2.Empty) return "[E] 请先加水";
                    if (controller.State < ChickenStockStateV2.ChickenLoaded) return "[E] 请先放入整鸡";
                    if (controller.State < ChickenStockStateV2.AromaticsPrepared) return "[E] 请先装入香料";
                    if (controller.State < ChickenStockStateV2.AromaticsPlaced) return "[E] 请先放入香料篮";
                    if (controller.State < ChickenStockStateV2.WaterFilled) return "[E] 请先加水";
                    return "[E] 开机";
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
                case ChickenStockStateV2.AromaticsPlaced:
                    controller.TryPowerOn();
                    break;
                case ChickenStockStateV2.PowerOn:
                    controller.TrySelectSimmerMode();
                    break;
                case ChickenStockStateV2.SimmerModeSelected:
                    if (controller is ChickenStockPreparationControllerOpenTop openTop)
                        openTop.TryStartCooking();
                    else
                        controller.TryStartCooking();
                    break;
                case ChickenStockStateV2.Cooking:
                    controller.ShowError("正在熬煮中");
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
