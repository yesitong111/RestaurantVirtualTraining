using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    public class ChickenStockDevResetButtonV2 : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationControllerV2 controller;
        [SerializeField] private bool showInBuild;
        [SerializeField] private Rect buttonRect = new Rect(16f, 16f, 260f, 36f);

        public void SetController(ChickenStockPreparationControllerV2 c) => controller = c;

        private void OnGUI()
        {
            if (!showInBuild && !Application.isEditor) return;
            if (controller == null) return;
            if (GUI.Button(buttonRect, "Reset Chicken Stock Training V2"))
            {
                controller.ResetTraining();
            }
        }
    }
}
