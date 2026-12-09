using System.Collections;
using System.Text;
using UnityEngine;
using RestaurantVirtualTraining.Training.ChickenStock;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 汤底调制 V1 自动化验收：以真实 StockReady 为主路径；保留 debug 开关旁路断言。
    /// </summary>
    public class BrothFlowAutoTest : MonoBehaviour
    {
        [SerializeField] private BrothPreparationController controller;
        [SerializeField] private BrothLadleController ladle;
        [SerializeField] private bool runOnStart;
        [SerializeField] private bool stopPlayModeWhenDone;

        public string LastReport { get; private set; } = string.Empty;
        public bool LastPassed { get; private set; }

        private GameObject _tempStockHost;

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

            var tomato = EnsureTomatoDicing(controller);
            Check("TomatoDicingBound", tomato != null || !controller.RequireTomatoDicedForToppings);

            var stock = EnsureStockController(controller);
            Check("StockControllerBound", stock != null);

            // 生产主路径：debug 关闭，读真实 IsStockReady
            controller.SetDebugStartWithStockReady(false);
            stock.ResetTraining();
            yield return null;
            Check("RealPathNotReady", !controller.IsStockReady && !controller.DebugStartWithStockReady);

            stock.DebugForceStockReady();
            yield return null;
            Check("RealPathStockReady", controller.IsStockReady && stock.IsStockReady && !controller.DebugStartWithStockReady);

            for (int orderIndex = 0; orderIndex < 3; orderIndex++)
            {
                controller.SetDebugStartWithStockReady(false);
                stock.DebugForceStockReady();
                Check($"SelectOrder_{orderIndex}", controller.TrySelectOrderIndex(orderIndex));
                yield return null;
                var order = controller.ActiveOrder;
                Check($"OrderLoaded_{orderIndex}", order != null, order != null ? order.DisplayName : "");

                Check($"PickupLadle_{orderIndex}", controller.TryPickupLadle());
                while (controller.IsBusy) yield return null;

                Check($"ScoopStock_{orderIndex}", controller.TryScoopStock());
                Check($"PourStock_{orderIndex}", controller.TryPourStock());
                Check($"SeasoningOK_{orderIndex}", controller.TrySelectSeasoning(order.RequiredFlavor));

                if (controller.RequireTomatoDicedForToppings && tomato != null)
                {
                    bool earlyToppings = controller.TryAddSharedToppings();
                    Check($"RejectToppingsBeforeTomato_{orderIndex}",
                        !earlyToppings && controller.State == BrothPreparationState.AwaitSharedToppings);
                    Check($"TomatoDiceReady_{orderIndex}", tomato.DebugForceReady());
                }

                Check($"Toppings_{orderIndex}", controller.TryAddSharedToppings());
                if (tomato != null)
                    Check($"ScoreTomato_{orderIndex}", controller.Score.dicedTomatoReady);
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
            controller.SetDebugStartWithStockReady(false);
            stock.DebugForceStockReady();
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
            if (controller.RequireTomatoDicedForToppings && tomato != null)
                tomato.DebugForceReady();
            controller.TryAddSharedToppings();
            bool wrongMeat = controller.TrySelectMeat(BrothMeatType.Pork);
            Check("RejectWrongMeat", !wrongMeat && controller.State == BrothPreparationState.AwaitMeat);

            // Early heat blocked
            controller.TrySelectOrderIndex(1);
            yield return null;
            bool earlyHeat = controller.TryStartHeating();
            Check("RejectEarlyHeat", !earlyHeat && controller.State == BrothPreparationState.AwaitLadlePickup);

            // Missing stock blocked（真实路径：debug 关 + 鸡汤未就绪）
            controller.SetDebugStartWithStockReady(false);
            stock.ResetTraining();
            yield return null;
            Check("StockClearedNotReady", !controller.IsStockReady);
            controller.TrySelectOrderIndex(2);
            yield return null;
            controller.TryPickupLadle();
            bool scoopWithoutStock = controller.TryScoopStock();
            Check("RejectScoopWithoutStock", !scoopWithoutStock && controller.State == BrothPreparationState.AwaitStockScoop);

            // debug 开关旁路仍可用（单模块演示）
            controller.SetDebugStartWithStockReady(true);
            yield return null;
            Check("DebugBypassReady", controller.IsStockReady && controller.DebugStartWithStockReady);
            bool scoopWithDebug = controller.TryScoopStock();
            Check("DebugBypassScoop", scoopWithDebug);
            controller.SetDebugStartWithStockReady(false);
            stock.DebugForceStockReady();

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

            CleanupTempStock();
            Finish(sb, passed);
            if (stopPlayModeWhenDone && Application.isEditor)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
            }
        }

        private TomatoDicingController EnsureTomatoDicing(BrothPreparationController broth)
        {
            var tomato = broth.TomatoDicing;
            if (tomato == null)
                tomato = FindAnyObjectByType<TomatoDicingController>();

            if (tomato == null && broth.RequireTomatoDicedForToppings)
            {
                // 场景未接线时为 AutoTest 建最小切配桩，避免门控卡死。
                var host = new GameObject("TempTomatoDicing_AutoTest");
                tomato = host.AddComponent<TomatoDicingController>();
            }

            if (tomato != null)
                broth.SetTomatoDicing(tomato, requireReady: broth.RequireTomatoDicedForToppings);
            return tomato;
        }

        private ChickenStockPreparationControllerV2 EnsureStockController(BrothPreparationController broth)
        {
            var stock = broth.StockController;
            if (stock == null)
                stock = FindAnyObjectByType<ChickenStockPreparationControllerV2>();

            if (stock == null)
            {
                _tempStockHost = new GameObject("TempStockController_AutoTest");
                stock = _tempStockHost.AddComponent<ChickenStockPreparationControllerV2>();
            }

            broth.SetStockController(stock);
            return stock;
        }

        private void CleanupTempStock()
        {
            if (_tempStockHost == null) return;
            if (controller != null && controller.StockController != null &&
                controller.StockController.gameObject == _tempStockHost)
            {
                controller.SetStockController(null);
            }

            Destroy(_tempStockHost);
            _tempStockHost = null;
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
