using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 翻盖交互：围绕 LidPivot 铰链旋转开合，不改动设备父子关系。
    /// </summary>
    public class ChickenStockLidInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Stock Pot Lid";
        [SerializeField] private ChickenStockPreparationController controller;

        public void SetController(ChickenStockPreparationController c) => controller = c;

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;

            switch (controller.State)
            {
                case ChickenStockState.WaterFilled:
                    return "[E] Close Lid";
                case ChickenStockState.LidClosed:
                    return "Lid Closed";
                case ChickenStockState.Cooking:
                    return "[E] Wait Until Cooking Is Complete";
                case ChickenStockState.StockReady:
                case ChickenStockState.AromaticsRemoved:
                    return "[E] Open Lid";
                default:
                    if (controller.State < ChickenStockState.WaterFilled)
                    {
                        return "[E] Fill Water First";
                    }

                    return string.Empty;
            }
        }

        public bool CanInteract()
        {
            if (controller == null || controller.IsBusy) return false;

            return controller.State == ChickenStockState.WaterFilled
                   || controller.State == ChickenStockState.StockReady
                   || controller.State == ChickenStockState.AromaticsRemoved
                   || controller.State < ChickenStockState.WaterFilled
                   || controller.State == ChickenStockState.Cooking;
        }

        public void Interact()
        {
            controller?.TryToggleLid();
        }

        public void OnFocusEnter() { }

        public void OnFocusExit() { }
    }
}
