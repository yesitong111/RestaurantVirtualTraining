using System.Collections;
using System.Text;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 汤底调制 V1 自动化验收：三订单正确流程 + 错误选料/缺鸡汤/漏料/提前加热。
    /// </summary>
    public class BrothFlowAutoTest : MonoBehaviour
    {
        [SerializeField] private BrothPreparationController controller;
        [SerializeField] private BrothLadleController ladle;
        [SerializeField] private bool runOnStart;
        [SerializeField] private bool stopPlayModeWhenDone;

        public string LastReport { get; private set; } = string.Empty;
        public bool LastPassed { get; private set; }

        private void Start()
        {
            if (runOnStart) StartCoroutine(RunAll());
        }

        public IEnumerator RunAll()
        {
            var sb = new StringBuilder();
            bool passed = true;

            void Check(string name, bool ok, string detail = "")
            {
                if (!ok) passed = false;
                sb.AppendLine((ok ? "[PASS] " : "[FAIL] ") + name + (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
            }

            if (controller == null) controller = FindAnyObjectByType<BrothPreparationController>();
            if (ladle == null) ladle = FindAnyObjectByType<BrothLadleController>();
            Check("ControllerPresent", controller != null);
            if (controller == null)
            {
                Finish(sb, false);
                yield break;
            }

            // Ensure debug stock ready for happy-path unless testing missing stock
            var soType = typeof(BrothPreparationController);
            var debugField = soType.GetField("debugStartWithStockReady",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            for (int orderIndex = 0; orderIndex < 3; orderIndex++)
            {
                debugField?.SetValue(controller, true);
                Check($"SelectOrder_{orderIndex}", controller.TrySelectOrderIndex(orderIndex));
                yield return null;
                var order = controller.ActiveOrder;
                Check($"OrderLoaded_{orderIndex}", order != null, order != null ? order.DisplayName : "");

                Check($"PickupLadle_{orderIndex}", controller.TryPickupLadle());
                while (controller.IsBusy) yield return null;

                Check($"ScoopStock_{orderIndex}", controller.TryScoopStock());
                Check($"PourStock_{orderIndex}", controller.TryPourStock());
                Check($"SeasoningOK_{orderIndex}", controller.TrySelectSeasoning(order.RequiredFlavor));
                Check($"Toppings_{orderIndex}", controller.TryAddSharedToppings());
                Check($"MeatOK_{orderIndex}", controller.TrySelectMeat(order.RequiredMeat));
                Check($"StartHeat_{orderIndex}", controller.TryStartHeating());

                float t = Time.time + controller.HeatDurationSeconds + 3f;
                while (controller.State != BrothPreparationState.BrothReady && Time.time < t)
                    yield return null;

                Check($"BrothReady_{orderIndex}", controller.State == BrothPreparationState.BrothReady && controller.Score.completed);
                Check($"ScoreSeasoning_{orderIndex}", controller.Score.choseCorrectSeasoning);
                Check($"ScoreMeat_{orderIndex}", controller.Score.choseCorrectMeat);
            }

            // Wrong seasoning blocked
            debugField?.SetValue(controller, true);
            controller.TrySelectOrderIndex(0); // original beef
            yield return null;
            controller.TryPickupLadle();
            controller.TryScoopStock();
            controller.TryPourStock();
            bool wrongSeasoning = controller.TrySelectSeasoning(BrothFlavorType.Spicy);
            Check("RejectWrongSeasoning", !wrongSeasoning && controller.State == BrothPreparationState.AwaitSeasoning);
            Check("ErrorLoggedSeasoning", controller.Score.errorCount > 0);

            // Wrong meat blocked
            controller.TrySelectSeasoning(BrothFlavorType.Original);
            controller.TryAddSharedToppings();
            bool wrongMeat = controller.TrySelectMeat(BrothMeatType.Pork);
            Check("RejectWrongMeat", !wrongMeat && controller.State == BrothPreparationState.AwaitMeat);

            // Early heat blocked
            controller.TrySelectOrderIndex(1);
            yield return null;
            bool earlyHeat = controller.TryStartHeating();
            Check("RejectEarlyHeat", !earlyHeat && controller.State == BrothPreparationState.AwaitLadlePickup);

            // Missing stock blocked
            debugField?.SetValue(controller, false);
            // Clear stock controller reference so IsStockReady is false
            var stockField = soType.GetField("stockController",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var prevStock = stockField?.GetValue(controller);
            stockField?.SetValue(controller, null);
            controller.TrySelectOrderIndex(2);
            yield return null;
            controller.TryPickupLadle();
            bool scoopWithoutStock = controller.TryScoopStock();
            Check("RejectScoopWithoutStock", !scoopWithoutStock && controller.State == BrothPreparationState.AwaitStockScoop);
            stockField?.SetValue(controller, prevStock);
            debugField?.SetValue(controller, true);

            // Skip toppings then heat should fail after meat path incomplete
            controller.TrySelectOrderIndex(0);
            yield return null;
            controller.TryPickupLadle();
            controller.TryScoopStock();
            controller.TryPourStock();
            controller.TrySelectSeasoning(BrothFlavorType.Original);
            // skip toppings - try meat
            bool meatTooEarly = controller.TrySelectMeat(BrothMeatType.Beef);
            Check("RejectMeatBeforeToppings", !meatTooEarly && controller.State == BrothPreparationState.AwaitSharedToppings);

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
            if (passed) Debug.Log("BrothFlowAutoTest PASSED\n" + LastReport);
            else Debug.LogError("BrothFlowAutoTest FAILED\n" + LastReport);
        }
    }
}
