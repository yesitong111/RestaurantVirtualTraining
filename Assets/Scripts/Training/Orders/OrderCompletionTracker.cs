using System;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;

namespace RestaurantVirtualTraining.Training.Orders
{
    /// <summary>
    /// 监听鸡汤/汤底/米线/装碗，写入 SharedOrderSessionData；
    /// 仅当汤底+米线+装碗均完成时触发 OrderCompleted（禁止按钮伪造）。
    /// </summary>
    public class OrderCompletionTracker : MonoBehaviour
    {
        [SerializeField] private SharedOrderSessionData sessionData;
        [SerializeField] private AssessmentScoringRules scoringRules;
        [SerializeField] private ChickenStockPreparationControllerV2 stockController;
        [SerializeField] private BrothPreparationController brothController;
        [SerializeField] private NoodleBasketCookingController cookingController;
        [SerializeField] private NoodleServingController servingController;

        private bool _tracking;
        private bool _firedOrderCompleted;
        private bool _prevNoodleReady;
        private bool _prevServed;
        private bool _prevBrothReady;
        private bool _prevStockReady;

        public SharedOrderSessionData SessionData => sessionData;
        public AssessmentScoringRules ScoringRules => scoringRules;
        public bool IsTracking => _tracking;
        public bool HasFiredOrderCompleted => _firedOrderCompleted;

        public event Action OnOrderCompleted;
        public event Action<AssessmentResult> OnAssessed;

        public void Configure(
            SharedOrderSessionData data,
            AssessmentScoringRules rules,
            ChickenStockPreparationControllerV2 stock,
            BrothPreparationController broth,
            NoodleBasketCookingController cooking,
            NoodleServingController serving)
        {
            sessionData = data;
            scoringRules = rules;
            stockController = stock;
            brothController = broth;
            cookingController = cooking;
            servingController = serving;
        }

        public void BeginTracking(BrothOrderDefinition order)
        {
            EnsureControllers();
            if (sessionData == null)
            {
                Debug.LogWarning("[OrderCompletionTracker] SharedOrderSessionData missing");
                return;
            }

            sessionData.OnOrderCompleted -= HandleSessionOrderCompleted;
            sessionData.OnOrderCompleted += HandleSessionOrderCompleted;

            sessionData.BeginSession(order);
            _tracking = true;
            _firedOrderCompleted = false;
            _prevNoodleReady = false;
            _prevServed = false;
            _prevBrothReady = false;
            _prevStockReady = false;
            PollStages(force: true);
        }

        public void StopTracking()
        {
            _tracking = false;
            if (sessionData != null)
                sessionData.OnOrderCompleted -= HandleSessionOrderCompleted;
        }

        private void OnDestroy()
        {
            if (sessionData != null)
                sessionData.OnOrderCompleted -= HandleSessionOrderCompleted;
        }

        private void Update()
        {
            if (!_tracking || sessionData == null) return;
            PollStages(force: false);
            SyncBrothScore();
        }

        public void SetElapsedFromFlow(float elapsed)
        {
            sessionData?.SetElapsedSeconds(elapsed);
        }

        public AssessmentResult EvaluateNow()
        {
            EnsureControllers();
            PollStages(force: true);
            SyncBrothScore();
            if (scoringRules == null || sessionData == null)
            {
                return new AssessmentResult
                {
                    score = sessionData != null && sessionData.IsOrderCompleted ? 100f : 0f,
                    passed = sessionData != null && sessionData.IsOrderCompleted,
                    summary = sessionData != null
                        ? $"OrderCompleted={sessionData.IsOrderCompleted}\n{sessionData.BuildProgressLine()}"
                        : "无会话"
                };
            }

            var result = scoringRules.Evaluate(sessionData);
            sessionData.ApplyAssessmentResult(result.score, result.passed, result.summary);
            OnAssessed?.Invoke(result);
            return result;
        }

        public bool CanDeclareOrderCompleted =>
            sessionData != null && sessionData.IsOrderCompleted;

        private void PollStages(bool force)
        {
            EnsureControllers();

            bool stockReady = stockController != null && stockController.IsStockReady;
            bool brothReady = brothController != null &&
                              brothController.State == BrothPreparationState.BrothReady;
            bool noodleReady = cookingController != null && cookingController.IsNoodleReady;
            bool served = servingController != null && servingController.HasServedInBowl;

            if (force || (stockReady && !_prevStockReady))
            {
                if (stockReady) sessionData.TryMarkStage(OrderStage.StockReady, "IsStockReady");
            }

            if (force || (brothReady && !_prevBrothReady))
            {
                if (brothReady) sessionData.TryMarkStage(OrderStage.BrothReady, "BrothReady");
            }

            if (force || (noodleReady && !_prevNoodleReady))
            {
                if (noodleReady) sessionData.TryMarkStage(OrderStage.NoodleReady, "IsNoodleReady");
            }

            if (force || (served && !_prevServed))
            {
                if (served) sessionData.TryMarkStage(OrderStage.Served, "HasServedInBowl");
            }

            _prevStockReady = stockReady;
            _prevBrothReady = brothReady;
            _prevNoodleReady = noodleReady;
            _prevServed = served;
        }

        private void SyncBrothScore()
        {
            if (brothController == null || sessionData == null) return;
            var score = brothController.Score;
            if (score == null) return;
            sessionData.SyncErrorCount(score.errorCount);
            sessionData.SetOrderCorrectness(score.choseCorrectSeasoning, score.choseCorrectMeat);
        }

        private void HandleSessionOrderCompleted()
        {
            if (_firedOrderCompleted) return;
            _firedOrderCompleted = true;
            OnOrderCompleted?.Invoke();
        }

        private void EnsureControllers()
        {
            if (stockController == null) stockController = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (brothController == null) brothController = FindAnyObjectByType<BrothPreparationController>();
            if (cookingController == null) cookingController = FindAnyObjectByType<NoodleBasketCookingController>();
            if (servingController == null) servingController = FindAnyObjectByType<NoodleServingController>();
        }
    }
}
