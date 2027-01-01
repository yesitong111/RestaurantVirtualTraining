using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Training.Orders;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>训练中 HUD：模块/订单/任务/步骤/E 提示/进度/时间/错误。</summary>
    public class TrainingHudController : MonoBehaviour
    {
        [SerializeField] private TMP_Text moduleText;
        [SerializeField] private TMP_Text orderText;
        [SerializeField] private TMP_Text taskText;
        [SerializeField] private TMP_Text stepText;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text errorText;
        [SerializeField] private TMP_Text modeText;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private TMP_Text progressLabel;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button finishButton;
        [SerializeField] private TrainingAppFlowController flow;

        private float _errorFlashTimer;
        private string _flashMessage = string.Empty;

        public void Configure(
            TrainingAppFlowController appFlow,
            TMP_Text module,
            TMP_Text order,
            TMP_Text task,
            TMP_Text step,
            TMP_Text prompt,
            TMP_Text time,
            TMP_Text error,
            TMP_Text mode,
            Slider progress,
            TMP_Text progressPct,
            Button pause,
            Button finish)
        {
            flow = appFlow;
            moduleText = module;
            orderText = order;
            taskText = task;
            stepText = step;
            promptText = prompt;
            timeText = time;
            errorText = error;
            modeText = mode;
            progressSlider = progress;
            progressLabel = progressPct;
            pauseButton = pause;
            finishButton = finish;
            WireButtons();
        }

        private void Awake()
        {
            if (flow == null) flow = GetComponentInParent<TrainingAppFlowController>();
            WireButtons();
        }

        private void WireButtons()
        {
            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(OnPauseClicked);
                pauseButton.onClick.AddListener(OnPauseClicked);
            }

            if (finishButton != null)
            {
                finishButton.onClick.RemoveListener(OnFinishClicked);
                finishButton.onClick.AddListener(OnFinishClicked);
            }
        }

        InteractionController aim;
        TextMeshProUGUI receipt;

        void ShowPaper(string body,bool kitchen = false)
        {
            if (!receipt && body == null) return;
            if (!receipt)
            {
                var panel = new GameObject("Receipt comparison",typeof(RectTransform),typeof(Image));
                panel.transform.SetParent(transform,false);
                var background = panel.GetComponent<Image>();
                background.color = new Color(.99f,.972f,.91f,.98f);
                background.raycastTarget = false;
                var rect = background.rectTransform;
                rect.anchorMin = new Vector2(.035f,.23f);
                rect.anchorMax = new Vector2(.30f,.65f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                receipt = new GameObject("Order details",typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                receipt.transform.SetParent(rect,false);
                receipt.rectTransform.anchorMin = Vector2.zero;
                receipt.rectTransform.anchorMax = Vector2.one;
                receipt.rectTransform.offsetMin = new Vector2(14,10);
                receipt.rectTransform.offsetMax = new Vector2(-14,-10);
                receipt.font = orderText.font;
                receipt.color = new Color(.15f,.13f,.11f);
                receipt.alignment = TextAlignmentOptions.MidlineLeft;
                receipt.textWrappingMode = TextWrappingModes.NoWrap;
                receipt.enableAutoSizing = true;
                receipt.fontSizeMin = 11;
                receipt.fontSizeMax = 25;
                receipt.raycastTarget = false;
            }
            receipt.transform.parent.gameObject.SetActive(body!=null);
            if (body!=null)
            {
                var sheet = (RectTransform)receipt.transform.parent;
                sheet.anchorMin = new Vector2(.025f,kitchen ? .25f : .13f);
                sheet.anchorMax = new Vector2(.315f,kitchen ? .72f : .87f);
                receipt.text = body;
            }
        }

        void PreviewReceipt()
        {
            if (!aim) aim = FindAnyObjectByType<InteractionController>();
            if (!aim || aim.CurrentTarget is not TicketPoint p || !p.CanInteract())
            {
                ShowPaper(null);
                return;
            }
            var shift = p.desk.Shift;
            ShowPaper(p.kind switch
            {
                TicketPoint.Kind.CounterCopy => shift.Orders[p.table].Receipt.Front,
                TicketPoint.Kind.BowlCopy => (shift.Orders[p.table].KitchenCopy ?? shift.Orders[p.table].Receipt).Kitchen,
                TicketPoint.Kind.Kitchen => p.desk.kitchenText.text,
                TicketPoint.Kind.Front => p.desk.frontText.text,
                _ => null
            },p.kind is TicketPoint.Kind.Kitchen or TicketPoint.Kind.BowlCopy);
        }

        private void Update()
        {
            PreviewReceipt();
            if (_errorFlashTimer > 0f)
                _errorFlashTimer -= Time.deltaTime;
        }

        public void RefreshFromFlow(TrainingAppFlowController app)
        {
            if (app == null) return;
            flow = app;

            if (modeText != null) modeText.text = app.GetModeDisplayName();
            if (moduleText != null) moduleText.text = app.GetModuleDisplayName(app.CurrentModule);
            if (orderText != null)
            {
                orderText.text = !string.IsNullOrEmpty(app.Receipt) ? app.Receipt : app.CurrentOrder != null
                    ? $"订单：{app.CurrentOrder.DisplayName}"
                    : "";
            }

            if (taskText != null) taskText.text = app.GetCurrentTaskText();
            string step = app.Independent ? "独立操作中，按 H 申请指引" :
                app.CurrentMode==TrainingSessionMode.Assessment ? "请独立完成考核，结算后查看操作记录" : app.GetCurrentStepHint();
            if (stepText != null) stepText.text = $"步骤：{step}";
            if (promptText != null) promptText.text = app.CurrentMode==TrainingSessionMode.Assessment ? "W A S D   移动       鼠标   视角       E   交互       Esc   暂停" : "W A S D   移动       鼠标   视角       E   交互       H   指引       Esc   暂停";

            if (timeText != null)
                timeText.text = app.IsDeliveryExam && app.Exam!=null ? app.Exam.Clock :
                    $"时间 {TrainingAppFlowController.FormatTime(app.SessionElapsedSeconds)}";

            if (errorText != null)
            {
                errorText.color = _errorFlashTimer > 0f ? TrainingView.Amber : TrainingView.Mint;
                if (_errorFlashTimer > 0f && !string.IsNullOrEmpty(_flashMessage))
                    errorText.text = _flashMessage;
                else
                    errorText.text = $"错误 {app.SessionErrorCount}";
            }

            float p = Mathf.Clamp01(app.GetProgress01());
            var session = app.SharedOrderSession;
            if (session != null && app.OrderTracker != null && app.OrderTracker.IsTracking)
            {
                // 全流程进度以订单三阶段为准
                int bits = 0;
                var stages = session.CompletedStages;
                if ((stages & RestaurantVirtualTraining.Training.Orders.OrderStage.BrothReady) != 0) bits++;
                if ((stages & RestaurantVirtualTraining.Training.Orders.OrderStage.NoodleReady) != 0) bits++;
                if ((stages & RestaurantVirtualTraining.Training.Orders.OrderStage.Served) != 0) bits++;
                p = bits / 3f;
                var desk = app.GetComponent<TicketDesk>();
                if (desk && desk.Active && desk.Table > 0)
                {
                    float service = Mathf.InverseLerp((int)TicketDesk.Phase.Ready,
                        (int)TicketDesk.Phase.Washing,(int)desk.State);
                    service = .6f * service + .4f * desk.Wash.Progress;
                    p = .7f*p + .3f*service;
                }
                if (promptText != null)
                {
                    promptText.text = session.IsOrderCompleted
                        ? desk && desk.Active ? desk.Next : "装碗完成"
                        : app.CurrentOrder == null ? "W A S D   移动       鼠标   视角       E   交互       H   指引       Esc   暂停" :
                          $"订单进度  {OrderStageExtensions.ToChineseFlags(session.CompletedStages)}     E  交互     H  指引     Esc  暂停";
                }
            }

            if (progressSlider != null) progressSlider.value = p;
            if (progressLabel != null) progressLabel.text = $"{Mathf.RoundToInt(p * 100f)}%";
        }

        public void FlashError(string message)
        {
            _flashMessage = string.IsNullOrEmpty(message) ? "操作错误" : message;
            _errorFlashTimer = 2.2f;
            if (errorText != null) errorText.text = _flashMessage;
        }

        private void OnPauseClicked()
        {
            flow?.TogglePause();
        }

        private void OnFinishClicked()
        {
            flow?.RequestFinishFromHud();
        }
    }
}
