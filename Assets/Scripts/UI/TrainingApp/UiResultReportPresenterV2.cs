using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 把现有结算摘要排成报告。不改计分规则，不另算总分。
    /// </summary>
    public class UiResultReportPresenterV2 : MonoBehaviour
    {
        [SerializeField] private TrainingAppFlowController flow;
        [SerializeField] private TMP_Text summarySource;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text scoreValue;
        [SerializeField] private TMP_Text scoreCaption;
        [SerializeField] private TMP_Text verdictText;
        [SerializeField] private TMP_Text evidenceText;
        [SerializeField] private TMP_Text adviceText;
        [SerializeField] private Image scoreFill;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button backToModulesButton;

        private void Awake()
        {
            if (flow == null) flow = FindAnyObjectByType<TrainingAppFlowController>();
        }

        private void OnEnable()
        {
            if (flow == null) flow = FindAnyObjectByType<TrainingAppFlowController>();
            if (flow != null)
            {
                flow.OnScreenChanged -= HandleScreen;
                flow.OnScreenChanged += HandleScreen;
            }

            BindButtons();
            Refresh();
        }

        private void OnDisable()
        {
            if (flow != null) flow.OnScreenChanged -= HandleScreen;
        }

        private void HandleScreen(TrainingUiScreen screen)
        {
            if (screen == TrainingUiScreen.Result) Refresh();
        }

        private void BindButtons()
        {
            if (flow == null) return;
            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(() => flow.RestartSession());
            }

            if (backToModulesButton != null)
            {
                backToModulesButton.onClick.RemoveAllListeners();
                backToModulesButton.onClick.AddListener(() => flow.ShowModuleSelect());
            }
        }

        public void Refresh()
        {
            if (flow == null) return;
            string summary = flow.LastResultSummary ?? string.Empty;
            if (summarySource != null && !string.IsNullOrEmpty(summary))
                summarySource.text = summary;

            if (titleText != null)
                titleText.text = flow.CurrentMode == TrainingSessionMode.Assessment ? "考核报告" : "培训成绩报告";

            string total = ReadField(summary, "总分：");
            string progress = ReadField(summary, "进度：");
            string errors = ReadField(summary, "错误：");
            if (string.IsNullOrEmpty(errors)) errors = ReadInline(summary, "错误：");
            string time = ReadField(summary, "用时：");
            string result = ReadField(summary, "结果：");
            bool passed = flow.LastPassed;

            float fill = 0f;
            if (!string.IsNullOrEmpty(total) && float.TryParse(total, out float score))
            {
                if (scoreValue != null) scoreValue.text = Mathf.RoundToInt(score).ToString();
                if (scoreCaption != null) scoreCaption.text = "考核总分";
                fill = Mathf.Clamp01(score / 100f);
            }
            else
            {
                string pct = progress.Replace("%", string.Empty).Trim();
                if (scoreValue != null) scoreValue.text = string.IsNullOrEmpty(pct) ? (passed ? "完成" : "未完成") : pct + "%";
                if (scoreCaption != null) scoreCaption.text = "完成度";
                if (float.TryParse(pct, out float p)) fill = Mathf.Clamp01(p / 100f);
                else fill = passed ? 1f : 0.35f;
            }

            if (scoreFill != null) scoreFill.fillAmount = fill;
            if (verdictText != null)
                verdictText.text = string.IsNullOrEmpty(result) ? (passed ? "通过" : "未通过") : result;

            if (evidenceText != null)
            {
                evidenceText.text =
                    "完成情况\n" + (string.IsNullOrEmpty(summary) ? "本次训练已结束。" : summary) +
                    "\n\n正确步骤\n" + (passed ? "关键节点已达到本次结算条件。" : "关键节点尚未全部达到结算条件。") +
                    "\n\n错误步骤\n" + (string.IsNullOrEmpty(errors) ? "本次摘要未单列错误步骤。" : "累计错误 " + errors + " 次。") +
                    "\n\n扣分原因\n" + BuildDeduction(summary, errors, passed);
            }

            if (adviceText != null)
                adviceText.text = BuildAdvice(passed, errors, time);
        }

        private static string BuildDeduction(string summary, string errors, bool passed)
        {
            if (summary.Contains("硬性条件")) return "未满足订单完成的硬性条件。";
            if (!string.IsNullOrEmpty(errors) && errors.Trim() != "0")
                return "操作错误会计入本次错误次数，考核总分以结算摘要为准。";
            if (!passed) return "完成度或考核门槛未达到通过条件。";
            return "本次没有额外扣分记录。";
        }

        private static string BuildAdvice(bool passed, string errors, string time)
        {
            if (passed && (string.IsNullOrEmpty(errors) || errors.Trim() == "0"))
                return "改进建议\n流程已经走通。下一轮可以按同样顺序加快确认，减少停顿。";
            if (!string.IsNullOrEmpty(errors) && errors.Trim() != "0")
                return "改进建议\n先看交互提示再操作。出错后回到当前步骤，不要跳步。";
            if (!string.IsNullOrEmpty(time))
                return "改进建议\n按工位顺序完成鸡汤、汤底和装碗，确认订单完成后再结算。";
            return "改进建议\n重新训练，并按当前任务提示逐步完成。";
        }

        private static string ReadField(string summary, string key)
        {
            if (string.IsNullOrEmpty(summary)) return string.Empty;
            int i = summary.IndexOf(key);
            if (i < 0) return string.Empty;
            int start = i + key.Length;
            int end = summary.IndexOf('\n', start);
            string line = end < 0 ? summary.Substring(start) : summary.Substring(start, end - start);
            int cut = line.IndexOf('　');
            if (cut < 0) cut = line.IndexOf("  ");
            if (cut > 0) line = line.Substring(0, cut);
            return line.Trim();
        }

        private static string ReadInline(string summary, string key)
        {
            if (string.IsNullOrEmpty(summary)) return string.Empty;
            int i = summary.IndexOf(key);
            if (i < 0) return string.Empty;
            int start = i + key.Length;
            int end = start;
            while (end < summary.Length && summary[end] != '\n' && summary[end] != '　') end++;
            return summary.Substring(start, end - start).Trim();
        }
    }
}
