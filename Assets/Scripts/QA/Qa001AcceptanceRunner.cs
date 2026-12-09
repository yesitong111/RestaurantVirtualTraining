using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using RestaurantVirtualTraining.Training.Orders;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.UI.TrainingApp;

namespace RestaurantVirtualTraining.QA
{
    /// <summary>QA-001：串行跑场景内 AutoTest，并将结果写到磁盘供 CLI 轮询。</summary>
    public class Qa001AcceptanceRunner : MonoBehaviour
    {
        public string ResultPath = @"G:\RestaurantVirtualTraining_Art\Analysis\VisualRemaster_v01\screenshots\qa-001\autotest_status.txt";

        public static Qa001AcceptanceRunner Ensure()
        {
            var go = GameObject.Find("__Qa001AcceptanceRunner");
            if (go == null) go = new GameObject("__Qa001AcceptanceRunner");
            var runner = go.GetComponent<Qa001AcceptanceRunner>();
            if (runner == null) runner = go.AddComponent<Qa001AcceptanceRunner>();
            return runner;
        }

        public void BeginAutoTests()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath) ?? ".");
            File.WriteAllText(ResultPath, "RUNNING\n", Encoding.UTF8);
            StopAllCoroutines();
            StartCoroutine(RunAutoTests());
        }

        public string WalkUiFlowSnapshot()
        {
            var flow = FindAnyObjectByType<TrainingAppFlowController>(FindObjectsInactive.Include);
            if (flow == null) return "FAIL no-flow";

            var sb = new StringBuilder();
            void Step(string name, System.Action action)
            {
                try
                {
                    action();
                    sb.AppendLine($"[OK] {name} -> {flow.CurrentScreen}");
                }
                catch (System.Exception ex)
                {
                    sb.AppendLine($"[FAIL] {name} | {ex.Message}");
                }
            }

            Step("ShowMainMenu", () => flow.ShowMainMenu());
            Step("StartTraining", () => flow.OnClickStartTraining());
            Step("SelectChickenStock", () => flow.OnSelectModule(TrainingModuleId.ChickenStock));
            if (flow.CurrentScreen == TrainingUiScreen.OrderSelect)
                Step("SelectOrder0", () => flow.OnSelectOrderIndex(0));
            Step("Pause", () => flow.PauseSession());
            Step("Resume", () => flow.ResumeSession());
            Step("CompleteSynthetic", () =>
            {
                // 单模块可结算路径：直接 CompleteSession 验证结果屏
                flow.CompleteSession(true,
                    "订单：（验收）\n用时：00:12　错误：0\n流程分：100　订单正确：100\n顺序分：100　错误分：100　耗时分：100\n总分：95　门槛：60\n结果：通过");
            });

            sb.AppendLine($"finalScreen={flow.CurrentScreen}");
            sb.AppendLine($"hasAssessment={flow.HasLastAssessment}");
            sb.AppendLine($"lastPassed={flow.LastPassed}");
            return sb.ToString();
        }

        private IEnumerator RunAutoTests()
        {
            var sb = new StringBuilder();
            bool allPass = true;

            IEnumerator RunOne(string name, IEnumerator routine, System.Func<bool> passed, System.Func<string> report)
            {
                sb.AppendLine("=== " + name + " ===");
                if (routine == null)
                {
                    allPass = false;
                    sb.AppendLine("RESULT: FAIL | null routine");
                    sb.AppendLine();
                    yield break;
                }

                yield return StartCoroutine(routine);
                bool ok = passed();
                if (!ok) allPass = false;
                sb.AppendLine(ok ? "RESULT: PASS" : "RESULT: FAIL");
                sb.AppendLine(report() ?? string.Empty);
                sb.AppendLine();
            }

            var order = FindAnyObjectByType<OrderCompletionAutoTest>(FindObjectsInactive.Include);
            var broth = FindAnyObjectByType<BrothFlowAutoTest>(FindObjectsInactive.Include);
            var stock = FindAnyObjectByType<ChickenStockFlowAutoTestV2>(FindObjectsInactive.Include);
            var noodle = FindAnyObjectByType<NoodleFlowAutoTest>(FindObjectsInactive.Include);
            var tomato = FindAnyObjectByType<TomatoDicingFlowAutoTest>(FindObjectsInactive.Include);

            if (order != null)
                yield return RunOne("OrderCompletionAutoTest", order.RunAll(), () => order.LastPassed, () => order.LastReport);
            else
            {
                allPass = false;
                sb.AppendLine("=== OrderCompletionAutoTest ===\nRESULT: FAIL | missing host\n");
            }

            if (stock != null)
                yield return RunOne("ChickenStockFlowAutoTestV2", stock.RunFlow(), () => stock.LastPassed, () => stock.LastReport);
            else
            {
                allPass = false;
                sb.AppendLine("=== ChickenStockFlowAutoTestV2 ===\nRESULT: FAIL | missing host\n");
            }

            if (broth != null)
                yield return RunOne("BrothFlowAutoTest", broth.RunAll(), () => broth.LastPassed, () => broth.LastReport);
            else
            {
                allPass = false;
                sb.AppendLine("=== BrothFlowAutoTest ===\nRESULT: FAIL | missing host\n");
            }

            if (tomato != null)
                yield return RunOne("TomatoDicingFlowAutoTest", tomato.RunAll(), () => tomato.LastPassed, () => tomato.LastReport);
            else
                sb.AppendLine("=== TomatoDicingFlowAutoTest ===\nRESULT: SKIP | missing host\n");

            if (noodle != null)
                yield return RunOne("NoodleFlowAutoTest", noodle.RunAll(), () => noodle.LastPassed, () => noodle.LastReport);
            else
            {
                allPass = false;
                sb.AppendLine("=== NoodleFlowAutoTest ===\nRESULT: FAIL | missing host\n");
            }

            sb.Insert(0, (allPass ? "ALL_PASS\n" : "ALL_FAIL\n"));
            File.WriteAllText(ResultPath, sb.ToString(), Encoding.UTF8);
            Debug.Log($"[QA-001] AutoTests finished allPass={allPass}");
        }
    }
}
