using System.Collections;
using System.Text;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;

namespace RestaurantVirtualTraining.Training.Orders
{
    /// <summary>
    /// 订单完成与考核评分自动化：验证禁止按钮伪造；三阶段齐套后 OrderCompleted；规则计分。
    /// </summary>
    public class OrderCompletionAutoTest : MonoBehaviour
    {
        [SerializeField] private SharedOrderSessionData sessionData;
        [SerializeField] private AssessmentScoringRules rules;
        [SerializeField] private OrderCompletionTracker tracker;
        [SerializeField] private BrothPreparationController broth;
        [SerializeField] private ChickenStockPreparationControllerV2 stock;
        [SerializeField] private NoodleBasketCookingController cooking;
        [SerializeField] private NoodleServingController serving;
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
                sb.AppendLine((ok ? "[PASS] " : "[FAIL] ") + name +
                              (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
            }

            if (tracker == null) tracker = FindAnyObjectByType<OrderCompletionTracker>();
            if (tracker == null)
            {
                var host = new GameObject("OrderCompletionTracker_AutoTest");
                tracker = host.AddComponent<OrderCompletionTracker>();
            }

            if (sessionData == null && tracker != null) sessionData = tracker.SessionData;
            if (rules == null && tracker != null) rules = tracker.ScoringRules;

#if UNITY_EDITOR
            if (sessionData == null)
            {
                sessionData = UnityEditor.AssetDatabase.LoadAssetAtPath<SharedOrderSessionData>(
                    "Assets/ScriptableObjects/Orders/SharedOrderSession.asset");
            }

            if (rules == null)
            {
                rules = UnityEditor.AssetDatabase.LoadAssetAtPath<AssessmentScoringRules>(
                    "Assets/ScriptableObjects/Orders/AssessmentScoringRules_Default.asset");
            }
#endif

            // 场景未序列化引用时：从已加载资产中回退查找
            if (sessionData == null)
            {
                var sessions = Resources.FindObjectsOfTypeAll<SharedOrderSessionData>();
                for (int i = 0; i < sessions.Length; i++)
                {
                    if (sessions[i] != null && sessions[i].name.Contains("SharedOrderSession"))
                    {
                        sessionData = sessions[i];
                        break;
                    }
                }

                if (sessionData == null && sessions.Length > 0) sessionData = sessions[0];
            }

            if (rules == null)
            {
                var allRules = Resources.FindObjectsOfTypeAll<AssessmentScoringRules>();
                for (int i = 0; i < allRules.Length; i++)
                {
                    if (allRules[i] != null && allRules[i].name.Contains("AssessmentScoringRules"))
                    {
                        rules = allRules[i];
                        break;
                    }
                }

                if (rules == null && allRules.Length > 0) rules = allRules[0];
            }

            if (sessionData == null || rules == null)
            {
                Check("AssetsPresent", false, "session/rules missing");
                Finish(sb, false);
                yield break;
            }

            Check("AssetsPresent", true);

            if (broth == null) broth = FindAnyObjectByType<BrothPreparationController>();
            if (stock == null) stock = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (cooking == null) cooking = FindAnyObjectByType<NoodleBasketCookingController>();
            if (serving == null) serving = FindAnyObjectByType<NoodleServingController>();

            Check("ControllersPresent", broth != null && cooking != null && serving != null);

            var orders = Resources.FindObjectsOfTypeAll<BrothOrderDefinition>();
            BrothOrderDefinition order = null;
            for (int i = 0; i < orders.Length; i++)
            {
                if (orders[i] != null && orders[i].name.Contains("OriginalBeef"))
                {
                    order = orders[i];
                    break;
                }
            }

            if (order == null && orders.Length > 0) order = orders[0];
            Check("OrderAsset", order != null, order != null ? order.DisplayName : "");

            tracker.Configure(sessionData, rules, stock, broth, cooking, serving);
            tracker.BeginTracking(order);
            yield return null;

            Check("NotCompletedInitially", !sessionData.IsOrderCompleted);

            // 禁止：未齐套时 Evaluate 不得视为 OrderCompleted
            var early = tracker.EvaluateNow();
            Check("ButtonCannotForgeOrderCompleted", !sessionData.IsOrderCompleted);
            Check("EarlyAssessFailsWhenRequired", !early.passed || !rules.RequireOrderCompleted);

            // 模拟三阶段（不依赖完整交互动画）：直接 DebugForce + 控制器状态无法伪造 served
            // 用 sessionData.TryMarkStage 验证掩码逻辑；同时验证 tracker 轮询路径需要真实状态
            sessionData.BeginSession(order);
            sessionData.TryMarkStage(OrderStage.BrothReady);
            Check("BrothOnlyNotComplete", !sessionData.IsOrderCompleted);
            sessionData.TryMarkStage(OrderStage.NoodleReady);
            Check("TwoStagesNotComplete", !sessionData.IsOrderCompleted);
            bool fired = false;
            void OnDone() => fired = true;
            sessionData.OnOrderCompleted += OnDone;
            sessionData.TryMarkStage(OrderStage.Served);
            Check("OrderCompletedOnThirdStage", sessionData.IsOrderCompleted);
            Check("OrderCompletedEvent", fired);
            sessionData.OnOrderCompleted -= OnDone;

            sessionData.SetElapsedSeconds(90f);
            sessionData.SyncErrorCount(0);
            sessionData.SetOrderCorrectness(true, true);
            var okResult = rules.Evaluate(sessionData);
            Check("ScoreInRange", okResult.score >= 0f && okResult.score <= 100f, okResult.score.ToString("0.0"));
            Check("PassWhenClean", okResult.passed, okResult.summary.Replace("\n", " / "));

            sessionData.SyncErrorCount(rules.MaxErrorsForPass + 2);
            var failResult = rules.Evaluate(sessionData);
            Check("FailWhenTooManyErrors", !failResult.passed);

            // 保留三订单资产存在性
            int orderCount = 0;
            for (int i = 0; i < orders.Length; i++)
            {
                if (orders[i] != null && orders[i].name.StartsWith("BrothOrder_"))
                    orderCount++;
            }

            Check("ThreeBrothOrdersPresent", orderCount >= 3, "count=" + orderCount);

            tracker.StopTracking();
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
            if (passed) Debug.Log("OrderCompletionAutoTest PASSED\n" + LastReport);
            else Debug.LogError("OrderCompletionAutoTest FAILED\n" + LastReport);
        }
    }
}
