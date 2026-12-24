using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>将主界面/模块/订单/暂停/结果按钮绑定到 TrainingAppFlowController。</summary>
    public class TrainingMenuButtonBinder : MonoBehaviour
    {
        [SerializeField] private TrainingAppFlowController flow;

        [Header("Main Menu")]
        [SerializeField] private Button startTrainingButton;
        [SerializeField] private Button ingredientButton;
        [SerializeField] private Button noodlePracticeButton;
        [SerializeField] private Button assessmentButton;
        [SerializeField] private Button instructionsButton;
        [SerializeField] private Button exitButton;

        [Header("Module Select")]
        [SerializeField] private Button moduleChickenStockButton;
        [SerializeField] private Button moduleBrothButton;
        [SerializeField] private Button moduleNoodleButton;
        [SerializeField] private Button moduleFullWorkflowButton;
        [SerializeField] private Button moduleBackButton;

        [Header("Order Select")]
        [SerializeField] private Button[] orderButtons;
        [SerializeField] private TMP_Text[] orderLabels;
        [SerializeField] private Button orderBackButton;

        [Header("Pause")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button pauseToMenuButton;

        [Header("Result")]
        [SerializeField] private TMP_Text resultSummaryText;
        [SerializeField] private Button resultRetryButton;
        [SerializeField] private Button resultMenuButton;

        [Header("Info Panels")]
        [SerializeField] private Button knowledgeCloseButton;
        [SerializeField] private Button instructionsCloseButton;

        private void Awake()
        {
            if (flow == null) flow = GetComponentInParent<TrainingAppFlowController>();
            BindAll();
        }

        private void OnEnable()
        {
            if (flow != null)
            {
                flow.OnScreenChanged -= HandleScreenChanged;
                flow.OnScreenChanged += HandleScreenChanged;
                RefreshOrderLabels();
                RefreshResult();
            }
        }

        private void OnDisable()
        {
            if (flow != null)
                flow.OnScreenChanged -= HandleScreenChanged;
        }

        public void Configure(
            TrainingAppFlowController appFlow,
            Button start,
            Button ingredient,
            Button noodle,
            Button assessment,
            Button instructions,
            Button exit,
            Button chicken,
            Button broth,
            Button noodleModule,
            Button fullFlow,
            Button moduleBack,
            Button[] orders,
            TMP_Text[] orderTexts,
            Button orderBack,
            Button resume,
            Button restart,
            Button pauseMenu,
            TMP_Text resultSummary,
            Button resultRetry,
            Button resultMenu,
            Button knowledgeClose,
            Button instructionsClose)
        {
            flow = appFlow;
            startTrainingButton = start;
            ingredientButton = ingredient;
            noodlePracticeButton = noodle;
            assessmentButton = assessment;
            instructionsButton = instructions;
            exitButton = exit;
            moduleChickenStockButton = chicken;
            moduleBrothButton = broth;
            moduleNoodleButton = noodleModule;
            moduleFullWorkflowButton = fullFlow;
            moduleBackButton = moduleBack;
            orderButtons = orders;
            orderLabels = orderTexts;
            orderBackButton = orderBack;
            resumeButton = resume;
            restartButton = restart;
            pauseToMenuButton = pauseMenu;
            resultSummaryText = resultSummary;
            resultRetryButton = resultRetry;
            resultMenuButton = resultMenu;
            knowledgeCloseButton = knowledgeClose;
            instructionsCloseButton = instructionsClose;
            BindAll();
            RefreshOrderLabels();
        }

        Button frontService, washing, counter;

        void BindFrontService()
        {
            if (!moduleFullWorkflowButton || !moduleBackButton) return;
            if (!frontService)
            {
                frontService = Instantiate(moduleFullWorkflowButton, moduleFullWorkflowButton.transform.parent);
                frontService.name = "Btn_Module_FrontService";
                frontService.GetComponentInChildren<TMP_Text>(true).text = "前厅服务";
                frontService.transform.SetSiblingIndex(moduleFullWorkflowButton.transform.GetSiblingIndex());
                washing = Instantiate(moduleFullWorkflowButton, moduleFullWorkflowButton.transform.parent);
                washing.name = "Btn_Module_Dishwashing";
                washing.GetComponentInChildren<TMP_Text>(true).text = "餐具清洗";
                washing.transform.SetSiblingIndex(moduleFullWorkflowButton.transform.GetSiblingIndex());
                counter = Instantiate(frontService,frontService.transform.parent);
                counter.name = "Btn_Module_CounterOrder";
                counter.GetComponentInChildren<TMP_Text>(true).text = "吧台点餐";
                var actions = new[] { counter, frontService, washing, moduleFullWorkflowButton, moduleBackButton };
                for (int i = 0; i < actions.Length; i++)
                {
                    var rect = (RectTransform)actions[i].transform;
                    rect.anchorMin = new Vector2(.012f + .197f*i,.06f);
                    rect.anchorMax = new Vector2(.196f + .197f*i,.06f);
                    rect.sizeDelta = new Vector2(0,52);
                }
            }
            Bind(counter, () => flow.OnSelectModule(TrainingModuleId.CounterOrder));
            Bind(washing, () => flow.OnSelectModule(TrainingModuleId.Dishwashing));
            Bind(frontService, () => flow.OnSelectModule(TrainingModuleId.FrontService));
        }

        private void BindAll()
        {
            Bind(startTrainingButton, () => flow?.OnClickStartTraining());
            Bind(ingredientButton, () => flow?.OnClickIngredientKnowledge());
            Bind(noodlePracticeButton, () => flow?.OnClickNoodlePractice());
            Bind(assessmentButton, () => flow?.OnClickStationAssessment());
            Bind(instructionsButton, () => flow?.OnClickInstructions());
            Bind(exitButton, () => flow?.OnClickExitApplication());

            Bind(moduleChickenStockButton, () => flow?.OnSelectModule(TrainingModuleId.ChickenStock));
            Bind(moduleBrothButton, () => flow?.OnSelectModule(TrainingModuleId.BrothPrep));
            Bind(moduleNoodleButton, () => flow?.OnSelectModule(TrainingModuleId.NoodleServing));
            Bind(moduleFullWorkflowButton, () => flow?.OnSelectModule(TrainingModuleId.FullWorkflow));
            BindFrontService();
            Bind(moduleBackButton, () => flow?.OnClickBackFromModuleSelect());

            if (orderButtons != null)
            {
                for (int i = 0; i < orderButtons.Length; i++)
                {
                    int captured = i;
                    Bind(orderButtons[i], () => flow?.OnSelectOrderIndex(captured));
                }
            }

            Bind(orderBackButton, () => flow?.OnClickBackFromOrderSelect());
            Bind(resumeButton, () => flow?.ResumeSession());
            Bind(restartButton, () => flow?.RestartSession());
            Bind(pauseToMenuButton, () => flow?.OnClickBackToMainMenu());
            Bind(resultRetryButton, () => flow?.RestartSession());
            Bind(resultMenuButton, () => flow?.OnClickBackToMainMenu());
            Bind(knowledgeCloseButton, () => flow?.ShowMainMenu());
            Bind(instructionsCloseButton, () => flow?.ShowMainMenu());
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private void HandleScreenChanged(TrainingUiScreen screen)
        {
            if (screen == TrainingUiScreen.OrderSelect) RefreshOrderLabels();
            if (screen == TrainingUiScreen.Result) RefreshResult();
        }

        private void RefreshOrderLabels()
        {
            if (flow == null || orderLabels == null) return;
            var orders = flow.AvailableOrders;
            for (int i = 0; i < orderLabels.Length; i++)
            {
                if (orderLabels[i] == null) continue;
                if (orders != null && i < orders.Length && orders[i] != null)
                    orderLabels[i].text = orders[i].DisplayName;
                else
                    orderLabels[i].text = $"订单 {i + 1}";
            }
        }

        private void RefreshResult()
        {
            if (resultSummaryText == null || flow == null) return;
            resultSummaryText.text = string.IsNullOrEmpty(flow.LastResultSummary)
                ? "本次训练已结束。"
                : flow.LastResultSummary;
        }
    }
}
