using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// V2 香料篮交互：仅装入葱姜蒜与放入槽内。放入后全程浸泡，无提篮操作。
    /// </summary>
    public class ChickenStockBasketInteractableV2 : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "香料篮";
        [SerializeField] private ChickenStockPreparationControllerV2 controller;

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;

            switch (controller.State)
            {
                case ChickenStockStateV2.Empty:
                    return "[E] 请先放入整鸡";
                case ChickenStockStateV2.ChickenLoaded:
                    return "[E] 装入姜、蒜、葱";
                case ChickenStockStateV2.AromaticsPrepared:
                    return "[E] 将香料篮放入汤槽";
                case ChickenStockStateV2.Cooking:
                    return "香料篮浸泡中";
                case ChickenStockStateV2.StockReady:
                    return "鸡汤已完成";
                default:
                    return string.Empty;
            }
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;
            return controller.State == ChickenStockStateV2.Empty
                   || controller.State == ChickenStockStateV2.ChickenLoaded
                   || controller.State == ChickenStockStateV2.AromaticsPrepared
                   || controller.State == ChickenStockStateV2.Cooking;
        }

        public void Interact()
        {
            if (controller == null) return;

            switch (controller.State)
            {
                case ChickenStockStateV2.Empty:
                    controller.ShowError("请先放入整鸡");
                    break;
                case ChickenStockStateV2.ChickenLoaded:
                    controller.TryPrepareAromatics();
                    break;
                case ChickenStockStateV2.AromaticsPrepared:
                    controller.TryPlaceBasket();
                    break;
                case ChickenStockStateV2.Cooking:
                    controller.ShowError("请保持香料篮在汤槽中");
                    break;
                default:
                    controller.ShowError("请保持香料篮在汤槽中");
                    break;
            }
        }

        public void OnFocusEnter() { }
        public void OnFocusExit() { }
    }
}
