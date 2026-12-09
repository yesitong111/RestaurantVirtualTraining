using System;
using System.Collections.Generic;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;

namespace RestaurantVirtualTraining.Training.Orders
{
    /// <summary>
    /// 共享订单会话数据（ScriptableObject）：阶段、完成状态、错误、耗时、得分。
    /// 运行时由 OrderCompletionTracker / 培训流程写入；考核结果面板读取。
    /// </summary>
    [CreateAssetMenu(
        fileName = "SharedOrderSession",
        menuName = "RestaurantVirtualTraining/Orders/Shared Order Session Data")]
    public class SharedOrderSessionData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string orderId = string.Empty;
        [SerializeField] private string displayName = string.Empty;

        [Header("Progress")]
        [SerializeField] private OrderStage completedStages = OrderStage.None;
        [SerializeField] private bool orderCompleted;
        [SerializeField] private bool assessmentPassed;
        [SerializeField] private float score;
        [SerializeField] private float elapsedSeconds;
        [SerializeField] private int errorCount;
        [SerializeField] private bool stepOrderValid = true;

        [Header("Detail")]
        [SerializeField] private bool choseCorrectSeasoning = true;
        [SerializeField] private bool choseCorrectMeat = true;
        [SerializeField] private List<string> stageLog = new List<string>();
        [SerializeField] private List<string> errorLog = new List<string>();
        [TextArea] [SerializeField] private string resultSummary = string.Empty;

        public string OrderId => orderId;
        public string DisplayName => displayName;
        public OrderStage CompletedStages => completedStages;
        public bool IsOrderCompleted => orderCompleted;
        public bool AssessmentPassed => assessmentPassed;
        public float Score => score;
        public float ElapsedSeconds => elapsedSeconds;
        public int ErrorCount => errorCount;
        public bool StepOrderValid => stepOrderValid;
        public bool ChoseCorrectSeasoning => choseCorrectSeasoning;
        public bool ChoseCorrectMeat => choseCorrectMeat;
        public IReadOnlyList<string> StageLog => stageLog;
        public IReadOnlyList<string> ErrorLog => errorLog;
        public string ResultSummary => resultSummary;

        public event Action OnChanged;
        public event Action OnOrderCompleted;

        public void BeginSession(BrothOrderDefinition order)
        {
            orderId = order != null ? order.OrderId : string.Empty;
            displayName = order != null ? order.DisplayName : "（无订单）";
            completedStages = OrderStage.None;
            orderCompleted = false;
            assessmentPassed = false;
            score = 0f;
            elapsedSeconds = 0f;
            errorCount = 0;
            stepOrderValid = true;
            choseCorrectSeasoning = true;
            choseCorrectMeat = true;
            stageLog.Clear();
            errorLog.Clear();
            resultSummary = string.Empty;
            stageLog.Add($"[{Time.time:0.00}] 会话开始：{displayName}");
            OnChanged?.Invoke();
        }

        public void SetElapsedSeconds(float seconds)
        {
            elapsedSeconds = Mathf.Max(0f, seconds);
        }

        public void SyncErrorCount(int count)
        {
            errorCount = Mathf.Max(errorCount, Mathf.Max(0, count));
            OnChanged?.Invoke();
        }

        public void RecordError(string message)
        {
            errorCount++;
            if (!string.IsNullOrEmpty(message))
                errorLog.Add($"[{Time.time:0.00}] {message}");
            OnChanged?.Invoke();
        }

        public void MarkStepOrderInvalid(string reason)
        {
            if (!stepOrderValid) return;
            stepOrderValid = false;
            stageLog.Add($"[{Time.time:0.00}] 步骤顺序异常：{reason}");
            OnChanged?.Invoke();
        }

        public void SetOrderCorrectness(bool seasoningOk, bool meatOk)
        {
            choseCorrectSeasoning = seasoningOk;
            choseCorrectMeat = meatOk;
            OnChanged?.Invoke();
        }

        /// <summary>标记阶段。若已达到订单完成掩码则触发 OrderCompleted（幂等）。</summary>
        public bool TryMarkStage(OrderStage stage, string note = null)
        {
            if (stage == OrderStage.None) return false;
            if ((completedStages & stage) == stage) return false;

            // 粗粒度步骤顺序：装碗前应先有米线就绪；汤底前建议鸡汤（仅记警告）
            if (stage == OrderStage.Served && (completedStages & OrderStage.NoodleReady) == 0)
                MarkStepOrderInvalid("装碗时米线尚未标记为就绪");

            completedStages |= stage;
            stageLog.Add($"[{Time.time:0.00}] 阶段完成：{stage}" +
                         (string.IsNullOrEmpty(note) ? string.Empty : $"（{note}）"));
            OnChanged?.Invoke();

            if (!orderCompleted && completedStages.HasAll(OrderStageExtensions.OrderCompletedMask))
            {
                orderCompleted = true;
                stageLog.Add($"[{Time.time:0.00}] OrderCompleted（汤底+米线+装碗）");
                OnOrderCompleted?.Invoke();
                OnChanged?.Invoke();
                return true;
            }

            return false;
        }

        public void ApplyAssessmentResult(float finalScore, bool passed, string summary)
        {
            score = finalScore;
            assessmentPassed = passed;
            resultSummary = summary ?? string.Empty;
            OnChanged?.Invoke();
        }

        public string BuildProgressLine()
        {
            return $"阶段 {completedStages.ToChineseFlags()} | 错误 {errorCount} | 用时 {elapsedSeconds:0}s | 得分 {score:0}";
        }
    }
}
