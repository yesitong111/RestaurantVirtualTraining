using UnityEngine;

namespace RestaurantVirtualTraining.Training.Orders
{
    /// <summary>
    /// 岗位考核可配置规则：流程完整性、订单正确性、步骤顺序、错误次数、耗时 → 得分与是否通过。
    /// </summary>
    [CreateAssetMenu(
        fileName = "AssessmentScoringRules",
        menuName = "RestaurantVirtualTraining/Orders/Assessment Scoring Rules")]
    public class AssessmentScoringRules : ScriptableObject
    {
        [Header("Weights (sum need not be 100; normalized at evaluate)")]
        [SerializeField] private float processCompletenessWeight = 40f;
        [SerializeField] private float orderCorrectnessWeight = 25f;
        [SerializeField] private float stepOrderWeight = 15f;
        [SerializeField] private float errorWeight = 10f;
        [SerializeField] private float timeWeight = 10f;

        [Header("Error")]
        [SerializeField] private int errorFreeBonusThreshold = 0;
        [SerializeField] private int maxErrorsForFullErrorScore = 0;
        [SerializeField] private int maxErrorsForPass = 3;
        [SerializeField] private float errorScoreFalloffPerError = 25f;

        [Header("Time")]
        [Tooltip("目标用时（秒）。越接近或低于目标，时间分越高。")]
        [SerializeField] private float targetSeconds = 180f;
        [SerializeField] private float failSeconds = 420f;

        [Header("Pass")]
        [SerializeField] private float passScoreThreshold = 60f;
        [SerializeField] private bool requireOrderCompleted = true;
        [SerializeField] private bool requireCorrectSeasoning = true;
        [SerializeField] private bool requireCorrectMeat = true;
        [SerializeField] private bool requireValidStepOrder = false;

        [Header("Required Stages for Process Score")]
        [SerializeField] private bool scoreRequiresBrothReady = true;
        [SerializeField] private bool scoreRequiresNoodleReady = true;
        [SerializeField] private bool scoreRequiresServed = true;
        [SerializeField] private bool scoreIncludesStockReady = false;

        public float PassScoreThreshold => passScoreThreshold;
        public int MaxErrorsForPass => maxErrorsForPass;
        public bool RequireOrderCompleted => requireOrderCompleted;

        public AssessmentResult Evaluate(SharedOrderSessionData session)
        {
            var result = new AssessmentResult();
            if (session == null)
            {
                result.summary = "无订单会话数据";
                return result;
            }

            float process = EvaluateProcess(session.CompletedStages);
            float orderOk = EvaluateOrderCorrectness(session);
            float stepOk = session.StepOrderValid ? 1f : 0f;
            float errorScore = EvaluateErrors(session.ErrorCount);
            float timeScore = EvaluateTime(session.ElapsedSeconds);

            float wProcess = Mathf.Max(0f, processCompletenessWeight);
            float wOrder = Mathf.Max(0f, orderCorrectnessWeight);
            float wStep = Mathf.Max(0f, stepOrderWeight);
            float wError = Mathf.Max(0f, errorWeight);
            float wTime = Mathf.Max(0f, timeWeight);
            float wSum = wProcess + wOrder + wStep + wError + wTime;
            if (wSum < 0.001f) wSum = 1f;

            float score =
                100f * (
                    process * wProcess +
                    orderOk * wOrder +
                    stepOk * wStep +
                    errorScore * wError +
                    timeScore * wTime) / wSum;

            result.score = Mathf.Clamp(score, 0f, 100f);
            result.processScore01 = process;
            result.orderCorrectness01 = orderOk;
            result.stepOrder01 = stepOk;
            result.errorScore01 = errorScore;
            result.timeScore01 = timeScore;

            var reasons = new System.Collections.Generic.List<string>();
            if (requireOrderCompleted && !session.IsOrderCompleted) reasons.Add("订单未完成");
            if (session.ErrorCount > maxErrorsForPass) reasons.Add($"失误超过 {maxErrorsForPass} 次");
            if (requireCorrectSeasoning && !session.ChoseCorrectSeasoning) reasons.Add("调料与订单不符");
            if (requireCorrectMeat && !session.ChoseCorrectMeat) reasons.Add("肉类与订单不符");
            if (requireValidStepOrder && !session.StepOrderValid) reasons.Add("未按规定顺序操作");
            bool hardFail = reasons.Count>0;
            result.passed = !hardFail && result.score >= passScoreThreshold;
            result.threshold = passScoreThreshold;
            result.blocked = string.Join("、",reasons);
            result.weights = new[] {wProcess,wOrder,wStep,wError,wTime};
            for (int i=0;i<result.weights.Length;i++) result.weights[i] *= 100f/wSum;
            result.criteria = $"满 {passScoreThreshold:0.#} 分，错误不超过 {maxErrorsForPass} 次。时效分从 {targetSeconds:0} 秒起递减至 {failSeconds:0} 秒归零。"
                + (requireOrderCompleted?"须完成订单。":"") + (requireCorrectSeasoning?"核对调料。":"")
                + (requireCorrectMeat?"核对肉类。":"") + (requireValidStepOrder?"须按序操作。":"");
            result.summary = BuildSummary(session, result, hardFail);
            if (hardFail) result.summary += "\n未达标项："+result.blocked;
            else if (!result.passed) result.summary += $"\n未达标项：实际得分 {result.score:0.##} 低于门槛 {passScoreThreshold:0.##}";
            return result;
        }

        private float EvaluateProcess(OrderStage stages)
        {
            float total = 0f;
            float got = 0f;
            void Need(bool required, OrderStage flag)
            {
                if (!required) return;
                total += 1f;
                if ((stages & flag) != 0) got += 1f;
            }

            Need(scoreIncludesStockReady, OrderStage.StockReady);
            Need(scoreRequiresBrothReady, OrderStage.BrothReady);
            Need(scoreRequiresNoodleReady, OrderStage.NoodleReady);
            Need(scoreRequiresServed, OrderStage.Served);
            if (total < 0.001f) return stages != OrderStage.None ? 1f : 0f;
            return got / total;
        }

        private float EvaluateOrderCorrectness(SharedOrderSessionData session)
        {
            float parts = 0f;
            float ok = 0f;
            if (requireCorrectSeasoning || requireCorrectMeat)
            {
                if (requireCorrectSeasoning) { parts++; if (session.ChoseCorrectSeasoning) ok++; }
                if (requireCorrectMeat) { parts++; if (session.ChoseCorrectMeat) ok++; }
                return parts > 0f ? ok / parts : 1f;
            }

            return (session.ChoseCorrectSeasoning && session.ChoseCorrectMeat) ? 1f : 0.5f;
        }

        private float EvaluateErrors(int errors)
        {
            if (errors <= maxErrorsForFullErrorScore) return 1f;
            float penalty = (errors - maxErrorsForFullErrorScore) * Mathf.Max(0f, errorScoreFalloffPerError);
            return Mathf.Clamp01(1f - penalty / 100f);
        }

        private float EvaluateTime(float seconds)
        {
            float target = Mathf.Max(1f, targetSeconds);
            float fail = Mathf.Max(target + 1f, failSeconds);
            if (seconds <= target) return 1f;
            if (seconds >= fail) return 0f;
            return 1f - Mathf.InverseLerp(target, fail, seconds);
        }

        private string BuildSummary(SharedOrderSessionData session, AssessmentResult result, bool hardFail)
        {
            return
                $"订单：{session.DisplayName}\n" +
                $"阶段：{session.CompletedStages.ToChineseFlags()}\n" +
                $"OrderCompleted：{(session.IsOrderCompleted ? "是" : "否")}\n" +
                $"用时：{FormatTime(session.ElapsedSeconds)}　错误：{session.ErrorCount}\n" +
                $"流程分：{result.processScore01 * 100f:0}　订单正确：{result.orderCorrectness01 * 100f:0}\n" +
                $"顺序分：{result.stepOrder01 * 100f:0}　错误分：{result.errorScore01 * 100f:0}　耗时分：{result.timeScore01 * 100f:0}\n" +
                $"总分：{result.score:0}　门槛：{passScoreThreshold:0}\n" +
                $"结果：{(result.passed ? "通过" : hardFail ? "未通过（硬性条件）" : "未通过")}";
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }
    }

    public struct AssessmentResult
    {
        public float score;
        public bool passed;
        public string summary;
        public string blocked;
        public float threshold;
        public float[] weights;
        public string criteria;
        public float processScore01;
        public float orderCorrectness01;
        public float stepOrder01;
        public float errorScore01;
        public float timeScore01;
    }
}
