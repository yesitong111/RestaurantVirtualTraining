using System.Collections;
using System.Text;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 敞口熬煮流程自动化验收：确认无需开/关盖即可完成全流程，且盖子对象已禁用。
    /// </summary>
    public class ChickenStockFlowAutoTestOpenTop : MonoBehaviour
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

            if (controller == null)
                controller = FindAnyObjectByType<ChickenStockPreparationControllerOpenTop>()
                             ?? (ChickenStockPreparationControllerV2)FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (brothVisual == null) brothVisual = FindAnyObjectByType<ChickenBrothVisualController>();

            Check("ControllerPresent", controller != null);
            Check("ControllerIsOpenTop", controller is ChickenStockPreparationControllerOpenTop);
            if (controller == null)
            {
                Finish(sb, false);
                yield break;
            }

            // 盖子网格保留可见；仅交互触发器禁用，且不可开合
            var lidAssembly = FindNamed("LidAssembly");
            var lidTrigger = FindNamed("StockLid_InteractionTrigger");
            var lidAnchor = FindNamed("LidPivot_Anchor");
            Check("LidAssemblyVisible", lidAssembly != null && lidAssembly.activeInHierarchy);
            Check("LidTriggerDisabled", lidTrigger == null || !lidTrigger.activeInHierarchy);
            Check("LidAnchorDisabled", lidAnchor == null || !lidAnchor.activeInHierarchy);

            bool lidHasEnabledCollider = false;
            if (lidAssembly != null)
            {
                foreach (var col in lidAssembly.GetComponentsInChildren<Collider>(true))
                {
                    if (col != null && col.enabled) { lidHasEnabledCollider = true; break; }
                }
            }

            Check("LidVisualCollidersDisabled", !lidHasEnabledCollider);

            var lidInteractable = FindAnyObjectByType<ChickenStockLidInteractableV2>(FindObjectsInactive.Include);
            Check("LidInteractableAbsentOrDisabled",
                lidInteractable == null || !lidInteractable.isActiveAndEnabled);

            var panelOpenTop = FindAnyObjectByType<ChickenStockControlPanelInteractableOpenTop>();
            var panelLegacy = FindAnyObjectByType<ChickenStockControlPanelInteractable>();
            Check("OpenTopPanelPresent", panelOpenTop != null);
            Check("LegacyPanelAbsentOrDisabled", panelLegacy == null || !panelLegacy.isActiveAndEnabled);
            if (panelOpenTop != null)
            {
                string prompt = panelOpenTop.GetInteractionPrompt() ?? string.Empty;
                Check("PanelPromptHasNoLidWording",
                    !prompt.Contains("关盖") && !prompt.Contains("开盖") && !prompt.Contains("锅盖"));
            }

            controller.ResetTraining();
            yield return null;
            Check("InitialEmpty", controller.State == ChickenStockStateV2.Empty && !controller.IsStockReady);

            if (controller is ChickenStockPreparationControllerOpenTop openTopToggle)
                Check("RejectLidToggle", !openTopToggle.TryToggleLid());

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

            Check("FillWater", controller.TryToggleFaucet());
            float t = Time.time + 10f;
            while (controller.State < ChickenStockStateV2.WaterFilled && Time.time < t) yield return null;
            Check("StateWaterFilled", controller.State == ChickenStockStateV2.WaterFilled);

            if (brothVisual != null)
            {
                Check("FreshWaterPhase", brothVisual.Phase == ChickenBrothVisualController.BrothVisualPhase.FreshWater);
                var c = brothVisual.FreshWaterColor;
                Check("FreshWaterNotYellow", c.r < 0.95f && (c.b >= c.r * 0.85f || c.a < 0.45f),
                    $"color={c}");
            }

            Check("RejectEarlyStart", !controller.TryStartCooking());
            Check("PowerOn", controller.TryPowerOn());
            Check("StatePowerOn", controller.State == ChickenStockStateV2.PowerOn);

            Check("SelectSimmer", controller.TrySelectSimmerMode());
            Check("StateSimmerSelected", controller.State == ChickenStockStateV2.SimmerModeSelected);

            if (panelOpenTop != null)
            {
                string startPrompt = panelOpenTop.GetInteractionPrompt() ?? string.Empty;
                Check("StartPromptNoLid",
                    startPrompt.Contains("开始熬制") &&
                    !startPrompt.Contains("关盖") &&
                    !startPrompt.Contains("开盖"));
            }

            // 不操作盖子，直接开始熬煮
            bool started;
            if (controller is ChickenStockPreparationControllerOpenTop openTopStart)
                started = openTopStart.TryStartCooking();
            else
                started = controller.TryStartCooking();

            Check("StartCookingWithoutLidOps", started);
            while (controller.IsBusy) yield return null;
            float waitCook = Time.time + 3f;
            while (controller.State != ChickenStockStateV2.Cooking && Time.time < waitCook) yield return null;
            Check("StateCooking", controller.State == ChickenStockStateV2.Cooking && controller.IsCooking);
            Check("NoLidGateBlockedStart", controller.State == ChickenStockStateV2.Cooking);

            Check("RejectDoubleStart", !controller.TryStartCooking());
            Check("RejectLiftWhileCooking", !controller.TryLiftBasket());
            Check("BasketUnmovedDuringCookStart", basket != null &&
                  Vector3.Distance(basket.transform.position, basketPosAfterPlace) < 0.02f);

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
                aromaticsTf = basket.transform.Find("AromaticsIngredientSet_Blockout");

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

            // 流程结束后：盖子网格仍可见，交互仍禁用
            Check("LidStillVisibleAfterFlow", lidAssembly != null && lidAssembly.activeInHierarchy);
            Check("LidTriggerStillDisabledAfterFlow", lidTrigger == null || !lidTrigger.activeInHierarchy);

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

        private static GameObject FindNamed(string name)
        {
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == name) return all[i].gameObject;
            }

            return null;
        }

        private void Finish(StringBuilder sb, bool passed)
        {
            LastPassed = passed;
            LastReport = sb.ToString();
            if (passed) Debug.Log("ChickenStockFlowAutoTestOpenTop PASSED\n" + LastReport);
            else Debug.LogError("ChickenStockFlowAutoTestOpenTop FAILED\n" + LastReport);
        }
    }
}
