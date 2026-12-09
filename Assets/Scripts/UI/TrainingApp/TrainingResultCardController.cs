using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.Training.Orders;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 考核/训练成绩卡：用真实 AssessmentResult + 会话字段填充暂停无关的结果面板。
    /// </summary>
    public class TrainingResultCardController : MonoBehaviour
    {
        [SerializeField] private TrainingAppFlowController flow;

        [Header("Header")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text verdictText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text summaryText;

        [Header("Session meta")]
        [SerializeField] private TMP_Text modeModuleText;
        [SerializeField] private TMP_Text orderText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text errorText;

        [Header("Score bars (0-1 fill Images)")]
        [SerializeField] private Image processFill;
        [SerializeField] private Image orderFill;
        [SerializeField] private Image stepFill;
        [SerializeField] private Image errorFill;
        [SerializeField] private Image timeFill;

        [Header("Score labels")]
        [SerializeField] private TMP_Text processLabel;
        [SerializeField] private TMP_Text orderScoreLabel;
        [SerializeField] private TMP_Text stepLabel;
        [SerializeField] private TMP_Text errorScoreLabel;
        [SerializeField] private TMP_Text timeScoreLabel;

        [Header("Colors")]
        [SerializeField] private Color passColor = new Color(0.45f, 0.82f, 0.48f, 1f);
        [SerializeField] private Color failColor = new Color(0.92f, 0.42f, 0.32f, 1f);
        [SerializeField] private Color accentFill = new Color(0.92f, 0.55f, 0.18f, 1f);

        public void Configure(TrainingAppFlowController appFlow)
        {
            flow = appFlow;
        }

        public void BindRefs(
            TMP_Text title,
            TMP_Text verdict,
            TMP_Text score,
            TMP_Text summary,
            TMP_Text modeModule,
            TMP_Text order,
            TMP_Text time,
            TMP_Text errors,
            Image process,
            Image orderCorrect,
            Image step,
            Image errorScore,
            Image timeScore,
            TMP_Text processLbl,
            TMP_Text orderLbl,
            TMP_Text stepLbl,
            TMP_Text errorLbl,
            TMP_Text timeLbl)
        {
            titleText = title;
            verdictText = verdict;
            scoreText = score;
            summaryText = summary;
            modeModuleText = modeModule;
            orderText = order;
            timeText = time;
            errorText = errors;
            processFill = process;
            orderFill = orderCorrect;
            stepFill = step;
            errorFill = errorScore;
            timeFill = timeScore;
            processLabel = processLbl;
            orderScoreLabel = orderLbl;
            stepLabel = stepLbl;
            errorScoreLabel = errorLbl;
            timeScoreLabel = timeLbl;
        }

        public void Refresh()
        {
            if (flow == null) flow = GetComponentInParent<TrainingAppFlowController>();
            if (flow == null) return;

            bool passed = flow.LastPassed;
            AssessmentResult result = flow.HasLastAssessment
                ? flow.LastAssessment
                : default;

            if (titleText != null)
                titleText.text = flow.CurrentMode == TrainingSessionMode.Assessment ? "考核成绩卡" : "训练结果";

            if (verdictText != null)
            {
                verdictText.text = passed ? "通过" : "未通过";
                verdictText.color = passed ? passColor : failColor;
            }

            float score = flow.HasLastAssessment ? result.score : (passed ? 80f : 45f);
            if (scoreText != null)
            {
                scoreText.text = $"{score:0}";
                scoreText.color = passed ? passColor : failColor;
            }

            if (modeModuleText != null)
                modeModuleText.text = $"{flow.GetModeDisplayName()} · {flow.GetModuleDisplayName(flow.CurrentModule)}";

            if (orderText != null)
            {
                var order = flow.CurrentOrder;
                orderText.text = order != null ? $"订单：{order.DisplayName}" : "订单：（无）";
            }

            // 结算后会话已结束，用摘要/评估里的字段；时间与错误优先读 LastResultSummary 旁路
            if (timeText != null || errorText != null)
                ApplyMetaFromSummary(flow.LastResultSummary);

            if (summaryText != null)
            {
                summaryText.text = string.IsNullOrEmpty(flow.LastResultSummary)
                    ? "本次训练已结束。"
                    : flow.LastResultSummary;
            }

            if (!flow.HasLastAssessment) return;

            SetBar(processFill, processLabel, "流程", result.processScore01);
            SetBar(orderFill, orderScoreLabel, "订单正确", result.orderCorrectness01);
            SetBar(stepFill, stepLabel, "顺序", result.stepOrder01);
            SetBar(errorFill, errorScoreLabel, "错误控制", result.errorScore01);
            SetBar(timeFill, timeScoreLabel, "耗时", result.timeScore01);
        }

        private void ApplyMetaFromSummary(string summary)
        {
            string time = "—";
            string errors = "—";
            if (!string.IsNullOrEmpty(summary))
            {
                foreach (var line in summary.Replace('\r', '\n').Split('\n'))
                {
                    var t = line.Trim();
                    if (t.StartsWith("用时"))
                    {
                        // "用时：00:12" or "用时：00:12　错误：0"
                        int ei = t.IndexOf('错');
                        time = ei > 0 ? t.Substring(0, ei).Trim().TrimEnd('　', ' ') : t;
                        if (ei > 0) errors = t.Substring(ei).Trim();
                    }
                    else if (t.StartsWith("错误"))
                    {
                        errors = t;
                    }
                }
            }

            if (timeText != null) timeText.text = time.StartsWith("用时") ? time : $"用时：{time}";
            if (errorText != null) errorText.text = errors.StartsWith("错误") ? errors : $"错误：{errors}";
        }

        private void SetBar(Image fill, TMP_Text label, string name, float value01)
        {
            float v = Mathf.Clamp01(value01);
            if (fill != null)
            {
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = v;
                fill.color = accentFill;
            }

            if (label != null)
                label.text = $"{name} {v * 100f:0}";
        }
    }
}
