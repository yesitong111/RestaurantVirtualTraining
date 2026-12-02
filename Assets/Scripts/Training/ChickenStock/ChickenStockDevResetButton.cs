using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 仅开发测试用的 Reset 按钮（OnGUI），不进入正式游戏 HUD。
    /// </summary>
    public class ChickenStockDevResetButton : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationController controller;
        [SerializeField] private bool showInBuild;
        [SerializeField] private Rect buttonRect = new Rect(16f, 16f, 220f, 36f);

        public void SetController(ChickenStockPreparationController c) => controller = c;

        private void OnGUI()
        {
            if (!showInBuild && !Application.isEditor) return;
            if (controller == null) return;

            if (GUI.Button(buttonRect, "Reset Chicken Stock Training"))
            {
                controller.ResetTraining();
            }
        }
    }
}
