using System.Collections;
using System.Text;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 开发用自动化验收：Play Mode 进入后自动跑完鸡汤预制闭环并输出结果到 Console。
    /// 正式交付可在场景中禁用此组件。
    /// </summary>
    public class ChickenStockFlowAutoTest : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationController controller;
        [SerializeField] private bool runOnStart = true;
        [SerializeField] private bool stopPlayModeWhenDone;

        public string LastReport { get; private set; } = string.Empty;
        public bool LastPassed { get; private set; }

        private void Start()
        {
            if (runOnStart)
            {
                StartCoroutine(RunFlow());
            }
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

            if (controller == null)
            {
                controller = FindAnyObjectByType<ChickenStockPreparationController>();
            }

            Check("ControllerPresent", controller != null);
            if (controller == null)
            {
                Finish(sb, false);
                yield break;
            }

            controller.ResetTraining();
            yield return null;
            Check("InitialEmpty", controller.State == ChickenStockState.Empty && !controller.IsStockReady);

            Check("LoadChicken", controller.TryLoadChicken());
            while (controller.IsBusy) yield return null;
            Check("StateChickenLoaded", controller.State == ChickenStockState.ChickenLoaded);

            Check("RejectEarlyCook", !controller.TryStartCooking() && controller.HasActiveError);

            Check("PrepareAromatics", controller.TryPrepareAromatics());
            Check("StateAromaticsPrepared", controller.State == ChickenStockState.AromaticsPrepared);

            Check("PlaceBasket", controller.TryPlaceBasket());
            while (controller.IsBusy) yield return null;
            Check("StateAromaticsPlaced", controller.State == ChickenStockState.AromaticsPlaced);

            var basket = GameObject.Find("AromaticsBasket_Root");
            var rest = GameObject.Find("BasketRestAnchor");
            Check("BasketAtRest", basket != null && rest != null &&
                  Vector3.Distance(basket.transform.position, rest.transform.position) < 0.02f);

            Check("FillWater", controller.TryToggleFaucet());
            float t = Time.time + 10f;
            while (controller.State < ChickenStockState.WaterFilled && Time.time < t) yield return null;
            Check("StateWaterFilled", controller.State == ChickenStockState.WaterFilled, $"progress={controller.WaterProgress:F2}");

            Check("CloseLid", controller.TryToggleLid());
            while (controller.IsBusy) yield return null;
            Check("StateLidClosed", controller.State == ChickenStockState.LidClosed);

            Check("StartCooking", controller.TryStartCooking());
            Check("StateCooking", controller.State == ChickenStockState.Cooking && controller.IsCooking);
            Check("RejectEarlyLift", !controller.TryLiftBasket());

            t = Time.time + controller.CookDuration + 4f;
            while (controller.State < ChickenStockState.StockReady && Time.time < t) yield return null;
            Check("StateStockReady", controller.State == ChickenStockState.StockReady && controller.IsStockReady && !controller.IsCooking);

            Check("LiftBasket", controller.TryLiftBasket());
            while (controller.IsBusy) yield return null;
            Check("StateAromaticsRemoved", controller.State == ChickenStockState.AromaticsRemoved);

            var lift = GameObject.Find("BasketLiftTarget");
            var hook = GameObject.Find("DetachableHook");
            var tray = GameObject.Find("PerforatedTray");
            Check("BasketAtLift", basket != null && lift != null &&
                  Vector3.Distance(basket.transform.position, lift.transform.position) < 0.02f);
            Check("HookStaysOnTray", hook != null && tray != null && hook.transform.parent == tray.transform);

            var aromatics = GameObject.Find("AromaticsIngredientSet_Blockout");
            Check("AromaticsFollowBasket", aromatics != null && basket != null && aromatics.transform.IsChildOf(basket.transform));

            controller.ResetTraining();
            yield return null;
            Check("ResetEmpty", controller.State == ChickenStockState.Empty && !controller.IsStockReady);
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
            if (passed) Debug.Log("ChickenStockFlowAutoTest PASSED\n" + LastReport);
            else Debug.LogError("ChickenStockFlowAutoTest FAILED\n" + LastReport);
        }
    }
}
