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
        [SerializeField] private TMP_Text correctText;
        [SerializeField] private TMP_Text errorStepsText;
        [SerializeField] private TMP_Text deductionText;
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
            if (verdictText) verdictText.color = flow.LastPassed ? Color.white : TrainingView.Amber;
            if (backToModulesButton && backToModulesButton.GetComponentInChildren<TMP_Text>() is TMP_Text back)
                back.text = flow.IsDeliveryExam || flow.CurrentModule == TrainingModuleId.StationAssessment
                    ? "返回考核选择" : "返回模块选择";

            string total = ReadField(summary, "总分：");
            if (string.IsNullOrEmpty(total)) total = ReadInline(summary, "总分：");
            string progress = ReadField(summary, "进度：");
            string errors = ReadField(summary, "错误：");
            if (string.IsNullOrEmpty(errors)) errors = ReadInline(summary, "错误：");
            string time = ReadField(summary, "用时：");
            string order = ReadField(summary, flow.IsCleaning ? "任务：" : "订单：");
            string result = ReadField(summary, "结果：");
            string modeLine = FirstLine(summary);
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

            string completion = BuildCompletion(summary, modeLine, order, time, errors, progress, total);
            string correct = passed ? "已完成本次任务。" : "本次任务尚未达到通过要求。";
            string errorLine = string.IsNullOrEmpty(errors) ? "本次摘要未单列错误步骤。" : "累计错误 " + errors.Trim() + " 次。";
            string deduction = BuildDeduction(summary, errors, passed);

            if(flow.IsCleaning)
            {
                correct=passed ? "分区清洁与工具归位均已完成。" : "请检查清洁区域和工具归位情况。";
                deduction=flow.SessionErrorCount>0?"选错工具或顺序，每次扣 5 分。":"无操作扣分。";
            }
            if (flow.IsDeliveryExam && flow.Exam != null)
            {
                completion=$"{modeLine}    {ReadField(summary,"情景：")}\n{order}\n用时 {time}    完成度 {progress}";
                correct=flow.Exam.Evidence;
                errorLine=flow.Exam.Mistake;
                deduction=flow.Exam.Breakdown;
            }
            if (flow.Trace?.rule=="station-v1")
            {
                var grade=flow.Trace;
                deduction=string.Join("  ",System.Array.ConvertAll(new[]{0,1,2,3,4},i=>
                    $"{grade.labels[i]} {grade.earned[i]:0.#}/{grade.possible[i]:0.#}"));
                if (!string.IsNullOrEmpty(grade.blocked)) errorLine=grade.blocked;
            }
            if (correctText != null && errorStepsText != null && deductionText != null)
            {
                if (evidenceText != null) evidenceText.text = "<b>完成情况</b>\n" + completion;
                correctText.text = "<b>操作进度</b>\n" + correct;
                errorStepsText.text = "<b>操作失误</b>\n" + errorLine;
                deductionText.text = (flow.IsDeliveryExam ? "<b>分项得分</b>\n" : "<b>评分说明</b>\n") + deduction;
            }
            else if (evidenceText != null)
            {
                evidenceText.text =
                    "完成情况\n" + completion +
                    "\n\n正确步骤\n" + correct +
                    "\n\n错误步骤\n" + errorLine +
                    "\n\n扣分原因\n" + deduction;
            }

            if (adviceText != null)
                adviceText.text = flow.IsDeliveryExam || flow.IsCleaning ? ReadField(summary,"建议：") : BuildAdvice(passed, errors, time);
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

        private static string BuildCompletion(string summary, string modeLine, string order, string time, string errors, string progress, string total)
        {
            if (string.IsNullOrEmpty(summary)) return "本次训练已结束。";
            var sb = new System.Text.StringBuilder();
            if (!string.IsNullOrEmpty(modeLine)) sb.AppendLine(modeLine);
            sb.Append(summary.Contains("任务：") ? "任务：" : "订单：").Append(string.IsNullOrEmpty(order) ? "—" : order).Append('\n');
            if (!string.IsNullOrEmpty(time)) sb.Append("用时：").Append(time).Append('\n');
            if (!string.IsNullOrEmpty(errors)) sb.Append("错误：").Append(errors.Trim()).Append('\n');
            if (!string.IsNullOrEmpty(progress)) sb.Append("进度：").Append(progress).Append('\n');
            if (!string.IsNullOrEmpty(total)) sb.Append("总分：").Append(total.Trim()).Append('\n');
            return sb.ToString().TrimEnd();
        }

        private static string FirstLine(string summary)
        {
            if (string.IsNullOrEmpty(summary)) return string.Empty;
            int end = summary.IndexOf('\n');
            return (end < 0 ? summary : summary.Substring(0, end)).Trim();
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
