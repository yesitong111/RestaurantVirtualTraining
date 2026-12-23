using System.Collections;
using System.Text;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// V2 真实门店流程自动化验收。
    /// </summary>
    public class ChickenStockFlowAutoTestV2 : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationControllerV2 controller;
        [SerializeField] private ChickenBrothVisualController brothVisual;
        [SerializeField] private bool runOnStart = true;
        [SerializeField] private bool stopPlayModeWhenDone;

        public string LastReport { get; private set; } = string.Empty;
        public bool LastPassed { get; private set; }

        private void Start()
        {
            if (runOnStart) StartCoroutine(RunFlow());
        }

        public IEnumerator RunFlow()
        {
            var sb = new StringBuilder();
            bool passed = true;

            void Check(string name, bool ok, string detail = "")
            {
                if (!ok) passed = false;
                sb.AppendLine((ok ? "[PASS] " : "[FAIL] ") + name + (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
            }

            if (controller == null) controller = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (brothVisual == null) brothVisual = FindAnyObjectByType<ChickenBrothVisualController>();

            Check("ControllerPresent", controller != null);
            if (controller == null)
            {
                Finish(sb, false);
                yield break;
            }

            // 加速演示计时
            // （通过反射式短时运行：直接用当前 Inspector 值，测试前由场景配置缩短）

            controller.ResetTraining();
            yield return null;
            Check("InitialEmpty", controller.State == ChickenStockStateV2.Empty && !controller.IsStockReady);

            Check("RejectChickenBeforeWater", !controller.TryLoadChicken());
            Check("RejectEarlyPower", !controller.TryPowerOn());
            Check("FillWater", controller.TryToggleFaucet());
            float t = Time.time + 10f;
            while (controller.State < ChickenStockStateV2.WaterFilled && Time.time < t) yield return null;
            Check("StateWaterFilled", controller.State == ChickenStockStateV2.WaterFilled);

            if (brothVisual != null)
            {
                Check("FreshWaterPhase", brothVisual.Phase == ChickenBrothVisualController.BrothVisualPhase.FreshWater);
                var c = brothVisual.FreshWaterColor;
                // 清水不应是强金黄
                Check("FreshWaterNotYellow", c.r < 0.95f && (c.b >= c.r * 0.85f || c.a < 0.45f),
                    $"color={c}");
            }

            Check("LoadChicken", controller.TryLoadChicken());
            while (controller.IsBusy) yield return null;
            Check("StateChickenLoaded", controller.State == ChickenStockStateV2.ChickenLoaded);

            Check("PrepareAromatics", controller.TryPrepareAromatics());
            Check("StateAromaticsPrepared", controller.State == ChickenStockStateV2.AromaticsPrepared);

            Check("PlaceBasket", controller.TryPlaceBasket());
            while (controller.IsBusy) yield return null;
            Check("StateAromaticsPlaced", controller.State == ChickenStockStateV2.AromaticsPlaced);

            var basket = GameObject.Find("AromaticsBasket_Root");
            var rest = GameObject.Find("BasketRestAnchor");
            Vector3 basketPosAfterPlace = basket != null ? basket.transform.position : Vector3.zero;
            Check("BasketAtRest", basket != null && rest != null &&
                  Vector3.Distance(basket.transform.position, rest.transform.position) < 0.02f);

            Check("RejectEarlyStart", !controller.TryStartCooking());
            Check("PowerOn", controller.TryPowerOn());
            Check("StatePowerOn", controller.State == ChickenStockStateV2.PowerOn);

            Check("SelectSimmer", controller.TrySelectSimmerMode());
            Check("StateSimmerSelected", controller.State == ChickenStockStateV2.SimmerModeSelected);

            // 面板一键开始：未关盖时会自动关盖再进入熬煮
            bool started = controller.TryStartCooking();
            Check("StartCooking", started);
            while (controller.IsBusy) yield return null;
            float waitCook = Time.time + 3f;
            while (controller.State != ChickenStockStateV2.Cooking && Time.time < waitCook) yield return null;
            Check("LidClosedAfterStart", controller.IsLidClosed);
            Check("StateCooking", controller.State == ChickenStockStateV2.Cooking && controller.IsCooking);

            // 重复启动应失败
            Check("RejectDoubleStart", !controller.TryStartCooking());

            // 熬制中禁止提篮
            Check("RejectLiftWhileCooking", !controller.TryLiftBasket());
            Check("BasketUnmovedDuringCookStart", basket != null &&
                  Vector3.Distance(basket.transform.position, basketPosAfterPlace) < 0.02f);

            // 等待进度中段检查颜色变化
            t = Time.time + controller.CookDuration + 4f;
            bool sawDeveloping = false;
            while (controller.State == ChickenStockStateV2.Cooking && Time.time < t)
            {
                if (brothVisual != null &&
                    (brothVisual.Phase == ChickenBrothVisualController.BrothVisualPhase.Heating ||
                     brothVisual.Phase == ChickenBrothVisualController.BrothVisualPhase.StockDeveloping ||
                     brothVisual.Phase == ChickenBrothVisualController.BrothVisualPhase.StockReady))
                {
                    sawDeveloping = true;
                }

                if (controller.CookingProgress > 0.2f && brothVisual != null &&
                    brothVisual.Phase != ChickenBrothVisualController.BrothVisualPhase.FreshWater)
                {
                    sawDeveloping = true;
                }

                yield return null;
            }

            Check("ColorProgressed", sawDeveloping || controller.CookingProgress >= 1f);
            Check("StateStockReady", controller.State == ChickenStockStateV2.StockReady && controller.IsStockReady && !controller.IsCooking);
            Check("IsStockReadyReadable", controller.IsStockReady);

            if (brothVisual != null)
            {
                Check("ReadyVisual", brothVisual.Phase == ChickenBrothVisualController.BrothVisualPhase.StockReady);
            }

            Check("BasketStillInTank", basket != null && rest != null &&
                  Vector3.Distance(basket.transform.position, rest.transform.position) < 0.02f);
            Check("RejectLiftAfterReady", !controller.TryLiftBasket());

            Transform aromaticsTf = null;
            if (basket != null)
            {
                aromaticsTf = basket.transform.Find("AromaticsIngredientSet_Blockout");
            }

            if (aromaticsTf == null)
            {
                var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == "AromaticsIngredientSet_Blockout")
                    {
                        aromaticsTf = all[i];
                        break;
                    }
                }
            }

            Check("AromaticsStillInBasket",
                aromaticsTf != null &&
                basket != null &&
                aromaticsTf.IsChildOf(basket.transform) &&
                aromaticsTf.gameObject.activeSelf);

            controller.ResetTraining();
            yield return null;
            Check("ResetEmpty", controller.State == ChickenStockStateV2.Empty && !controller.IsStockReady);
            Check("ResetWater", controller.WaterProgress < 0.01f);

            Finish(sb, passed);
            if (stopPlayModeWhenDone && Application.isEditor)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
            }
        }

        private void Finish(StringBuilder sb, bool passed)
        {
            LastPassed = passed;
            LastReport = sb.ToString();
            if (passed) Debug.Log("ChickenStockFlowAutoTestV2 PASSED\n" + LastReport);
            else Debug.LogError("ChickenStockFlowAutoTestV2 FAILED\n" + LastReport);
        }
    }
}
