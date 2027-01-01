using System;
using UnityEngine;
using UnityEngine.InputSystem;
using RestaurantVirtualTraining.Player;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;
using RestaurantVirtualTraining.Training.Orders;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 培训/考核主流程：主界面 → 模块/订单 → HUD → 暂停/结果。
    /// 不冻结 Time.timeScale，保证场景内 AutoTest 可并行运行。
    /// </summary>
    public partial class TrainingAppFlowController : MonoBehaviour
    {
        public const string ProjectTitle = "米线餐饮岗位虚拟仿真培训系统";

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject moduleSelectPanel;
        [SerializeField] private GameObject orderSelectPanel;
        [SerializeField] private GameObject trainingHudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private GameObject ingredientKnowledgePanel;
        [SerializeField] private GameObject instructionsPanel;

        [Header("HUD")]
        [SerializeField] private TrainingHudController hud;

        [Header("Scene Controllers")]
        [SerializeField] private FirstPersonController player;
        [SerializeField] private BrothPreparationController brothController;
        [SerializeField] private ChickenStockPreparationControllerV2 stockController;
        [SerializeField] private NoodleBasketCookingController cookingController;
        [SerializeField] private NoodleServingController servingController;

        [Header("Orders")]
        [SerializeField] private BrothOrderDefinition[] availableOrders;
        [SerializeField] private SharedOrderSessionData sharedOrderSession;
        [SerializeField] private AssessmentScoringRules assessmentRules;
        [SerializeField] private OrderCompletionTracker orderTracker;

        [Header("Boot")]
        [Tooltip("Play 进入时显示主界面；AutoTest 手动触发时不冻结时间")]
        [SerializeField] private bool startAtMainMenu = true;
        [SerializeField] private bool unlockPlayerCursorForMenus = true;
        [Tooltip("菜单打开时隐藏旧 HUD 提示条，避免与培训 UI 叠字")]
        [SerializeField] private bool hideLegacyHudDuringMenus = true;
        [SerializeField] private GameObject legacyHudRoot;
        private CanvasGroup _trainingHudGroup;
        private Canvas _legacyHudCanvas;
        private GameObject _crosshairOverlayCanvas;

        private TrainingUiScreen _screen = TrainingUiScreen.None;
        private TrainingModuleId _module = TrainingModuleId.None;
        private TrainingSessionMode _mode = TrainingSessionMode.None;
        private BrothOrderDefinition _order;
        private float _sessionStartTime;
        private bool _sessionActive;
        private TicketDesk desk;
        public bool IsDeliveryExam => _module is TrainingModuleId.DeliveryCheck or TrainingModuleId.DeliveryIncident;
        public bool FrontOnly => IsDeliveryExam || _module is TrainingModuleId.FrontService or TrainingModuleId.CounterOrder;
        internal DeliveryExam Exam { get; private set; }
        private AssessmentPanel assessmentPanel;
        public bool IsCleaning => _module is TrainingModuleId.CleanHall or TrainingModuleId.CleanKitchen or TrainingModuleId.CloseStore;
        public bool WashOnly => _module == TrainingModuleId.Dishwashing;
        private bool WithTickets => desk && (WashOnly || FrontOnly || _module == TrainingModuleId.FullWorkflow || _module == TrainingModuleId.StationAssessment);
        public string Receipt => desk && desk.Active ? desk.Summary : null;
        public void ShowTicket(string text) => hud?.FlashError(text);
        private bool _paused;
        private int _sessionErrors;
        private string _lastResultSummary = string.Empty;
        private bool _lastPassed;

        public TrainingUiScreen CurrentScreen => _screen;
        public TrainingModuleId CurrentModule => _module;
        public TrainingSessionMode CurrentMode => _mode;
        public BrothOrderDefinition CurrentOrder => FrontOnly && desk ? desk.Shift.Current?.Item : _order;
        public bool IsSessionActive => _sessionActive;
        public bool IsPaused => _paused;
        public float SessionElapsedSeconds => _sessionActive ? Mathf.Max(0f, (_paused ? pausedSince : Time.time) - _sessionStartTime) : 0f;
        public int SessionErrorCount => _sessionErrors;
        public string LastResultSummary => _lastResultSummary;
        public bool LastPassed => _lastPassed;
        public BrothOrderDefinition[] AvailableOrders => availableOrders;
        public SharedOrderSessionData SharedOrderSession => sharedOrderSession;
        public OrderCompletionTracker OrderTracker => orderTracker;

        public event Action<TrainingUiScreen> OnScreenChanged;
        internal event Action OnReviewEscape;
        public event Action OnSessionStarted;
        public event Action OnSessionRestarting;
        public System.Collections.Generic.IReadOnlyList<string> BrothErrorLog => brothController?.Score?.errorLog;
        public event Action OnSessionEnded;
        public event Action OnOrderCompleted;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            desk = GetComponent<TicketDesk>();
            if (brothController == null) brothController = FindAnyObjectByType<BrothPreparationController>();
            if (stockController == null) stockController = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (cookingController == null) cookingController = FindAnyObjectByType<NoodleBasketCookingController>();
            if (servingController == null) servingController = FindAnyObjectByType<NoodleServingController>();
            if (hud == null) hud = GetComponentInChildren<TrainingHudController>(true);
            if (orderTracker == null) orderTracker = GetComponent<OrderCompletionTracker>();
            if (orderTracker == null) orderTracker = gameObject.AddComponent<OrderCompletionTracker>();

            // 认知 / 操作说明面板：保证控制器存在（主菜单按钮已可进入）
            TrainingUiPanelBootstrap.EnsurePanels();
            if (GetComponent<TrainingUiPanelBootstrap>() == null)
                gameObject.AddComponent<TrainingUiPanelBootstrap>();

            StudioIngredients.Install();
            SubscribeControllers();
            WireOrderTracker();
        }

        private void Start()
        {
            if (player != null && unlockPlayerCursorForMenus)
                player.SetLockCursorOnStart(false);

            var sample = hud ? hud.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
            if (desk && mainMenuPanel && sample)
                assessmentPanel = new AssessmentPanel(this, mainMenuPanel.transform.parent, sample.font);
            gameObject.AddComponent<StepGuide>().Bind(this, stockController, brothController,
                cookingController, servingController, sample ? sample.font : null);

            if (startAtMainMenu)
                ShowMainMenu();
            else
                EnterFreePlay();
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            if (mainMenuPanel) EmployeeLogin.Mount(mainMenuPanel, this);
#endif
            if (mainMenuPanel)
            {
                TrainingView.Apply(mainMenuPanel.transform.parent);
                ProcedurePlayer.Mount(mainMenuPanel.transform,this);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeControllers();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (!Reviewing) HandleEscape();
                else OnReviewEscape?.Invoke();
            }

            if (_sessionActive && !_paused)
            {
                if (IsDeliveryExam && Exam.Tick()) return;
                if (_screen == TrainingUiScreen.CheckReceipts) assessmentPanel?.UpdateClock();
                orderTracker?.SetElapsedFromFlow(SessionElapsedSeconds);
                if (sharedOrderSession != null)
                    _sessionErrors = Mathf.Max(_sessionErrors, sharedOrderSession.ErrorCount);
                hud?.RefreshFromFlow(this);
            }
        }

        public void ConfigureOrderSystem(SharedOrderSessionData session, AssessmentScoringRules rules)
        {
            sharedOrderSession = session;
            assessmentRules = rules;
            WireOrderTracker();
        }

        public void ConfigurePanels(
            GameObject mainMenu,
            GameObject moduleSelect,
            GameObject orderSelect,
            GameObject trainingHud,
            GameObject pause,
            GameObject result,
            GameObject knowledge,
            GameObject instructions,
            TrainingHudController hudController)
        {
            mainMenuPanel = mainMenu;
            moduleSelectPanel = moduleSelect;
            orderSelectPanel = orderSelect;
            trainingHudPanel = trainingHud;
            pausePanel = pause;
            resultPanel = result;
            ingredientKnowledgePanel = knowledge;
            instructionsPanel = instructions;
            hud = hudController;
        }

        public void SetAvailableOrders(BrothOrderDefinition[] orders)
        {
            availableOrders = orders;
        }

        public void BindSceneControllers(
            FirstPersonController fp,
            BrothPreparationController broth,
            ChickenStockPreparationControllerV2 stock,
            NoodleBasketCookingController cooking,
            NoodleServingController serving)
        {
            UnsubscribeControllers();
            player = fp;
            brothController = broth;
            stockController = stock;
            cookingController = cooking;
            servingController = serving;
            SubscribeControllers();
        }

        // ---------- Main menu actions ----------

        public void OnClickStartTraining()
        {
            _mode = TrainingSessionMode.GuidedTraining;
            ShowModuleSelect();
        }

        public void OnClickIngredientKnowledge()
        {
            _mode = TrainingSessionMode.Knowledge;
            _module = TrainingModuleId.IngredientKnowledge;
            ShowScreen(TrainingUiScreen.IngredientKnowledge);
            SetGameplayForMenu(true);
        }

        public void OnClickNoodlePractice()
        {
            _mode = TrainingSessionMode.GuidedTraining;
            _module = TrainingModuleId.NoodleServing;
            ShowOrderSelect();
        }

        public void ChooseAssessment()
        {
            if (assessmentPanel == null) { OnClickStationAssessment(); return; }
            _mode = TrainingSessionMode.Assessment;
            ShowScreen(TrainingUiScreen.AssessmentSelect);
            SetGameplayForMenu(true);
        }

        internal void CompareReceipts()
        {
            ShowScreen(TrainingUiScreen.CheckReceipts);
            SetGameplayForMenu(true);
            if (player) player.SetCursorLock(false);
        }

        public void OnClickStationAssessment()
        {
            _mode = TrainingSessionMode.Assessment;
            _module = TrainingModuleId.StationAssessment;
            ShowModuleSelect();
        }

        public void OnClickInstructions()
        {
            ShowScreen(TrainingUiScreen.Instructions);
            SetGameplayForMenu(true);
        }

        public void OnClickExitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void OnClickBackToMainMenu()
        {
            EndSessionInternal(showResult: false);
            ShowMainMenu();
        }

        // ---------- Module / Order ----------

        public void OnSelectModule(TrainingModuleId moduleId)
        {
            _module = moduleId;
            if (IsDeliveryExam) _mode = TrainingSessionMode.Assessment;
            if (moduleId == TrainingModuleId.IngredientKnowledge)
            {
                ShowScreen(TrainingUiScreen.IngredientKnowledge);
                SetGameplayForMenu(true);
                return;
            }

            // 开店备汤独立于顾客下单。
            if (moduleId == TrainingModuleId.ChickenStock || IsCleaning || WithTickets)
            {
                _order = null;
                BeginSession();
                return;
            }

            ShowOrderSelect();
        }

        public void OnSelectOrderIndex(int index)
        {
            if (availableOrders == null || index < 0 || index >= availableOrders.Length)
                return;

            if (_sessionActive)
            {
                if (!WithTickets || desk.State != TicketDesk.Phase.Selecting || !availableOrders[index] ||
                    !brothController.TrySelectOrderIndex(index)) return;
                _order = availableOrders[index];
                orderTracker.BeginTracking(_order);
                sharedOrderSession?.SyncErrorCount(_sessionErrors);
                desk.Issue(_order);
                ResumeFromCounter();
                return;
            }
            _order = availableOrders[index];
            if (brothController != null)
                brothController.TrySelectOrderIndex(index);

            BeginSession();
        }

        public void OnClickBackFromModuleSelect()
        {
            ShowMainMenu();
        }

        internal void OpenTerminal()
        {
            ShowOrderSelect();
            SetActive(orderSelectPanel,false);
            if (player) player.SetCursorLock(false);
        }

        internal void ResumeFromCounter()
        {
            ShowScreen(TrainingUiScreen.TrainingHud);
            SetGameplayForMenu(false);
            if (player) player.SetCursorLock(true);
        }

        public void OnClickBackFromOrderSelect()
        {
            if (desk && desk.TakingOrder)
            {
                desk.Cancel();
                ResumeFromCounter();
                return;
            }
            if (_mode == TrainingSessionMode.Assessment || _module == TrainingModuleId.None ||
                _module == TrainingModuleId.StationAssessment || _module == TrainingModuleId.FullWorkflow)
                ShowModuleSelect();
            else if (_module == TrainingModuleId.NoodleServing)
                ShowMainMenu();
            else
                ShowModuleSelect();
        }

        // ---------- Session / Pause / Result ----------

        public void BeginSession()
        {
            StopTrace();
            if (_sessionActive) OnSessionRestarting?.Invoke();
            recording=false;
            Independent=false;
            Trace = new PracticeTrace { mode=_mode==TrainingSessionMode.Assessment?"岗位考核":"岗位练习" };
            _sessionActive = true;
            _paused = false;
            _sessionErrors = 0;
            _sessionStartTime = Time.time;
            _lastPassed = false;
            _lastResultSummary = string.Empty;

            if (WithTickets) _order = null;
            if (desk) desk.ResetDesk(WithTickets);
            Exam = IsDeliveryExam ? new DeliveryExam(this, desk) : null;
            ResetModuleStateForSession();
            WireOrderTracker();
            if (WithTickets || IsCleaning)
            {
                orderTracker.StopTracking();
                sharedOrderSession?.BeginSession(null);
            }
            else orderTracker?.BeginTracking(_order);

            ShowScreen(TrainingUiScreen.TrainingHud);
            SetGameplayForMenu(false);
            if (player != null) player.SetCursorLock(true);
            if (IsCleaning) desk.Closing.Begin(_module);
            else if (WashOnly) desk.BeginWash(true);
            else if (FrontOnly)
            {
                desk.Shift.Begin(availableOrders);
            }

            hud?.RefreshFromFlow(this);
            recording=_mode!=TrainingSessionMode.FreePlay;
            OnSessionStarted?.Invoke();
        }

        public void EnterFreePlay()
        {
            _mode = TrainingSessionMode.FreePlay;
            _module = TrainingModuleId.FullWorkflow;
            _sessionActive = true;
            _paused = false;
            _sessionStartTime = Time.time;
            ShowScreen(TrainingUiScreen.TrainingHud);
            SetGameplayForMenu(false);
            if (player != null) player.SetCursorLock(true);
        }

        public void ShowMainMenu()
        {
            StopTrace();
            Exam = null;
            if (desk) desk.ResetDesk(false);
            orderTracker?.StopTracking();
            _mode = TrainingSessionMode.None;
            _module = TrainingModuleId.None;
            _order = null;
            _sessionActive = false;
            _paused = false;
            ShowScreen(TrainingUiScreen.MainMenu);
            SetGameplayForMenu(true);
        }

        public void ShowModuleSelect()
        {
            if (_screen == TrainingUiScreen.Result && (IsDeliveryExam || _module == TrainingModuleId.StationAssessment))
            {
                ChooseAssessment();
                return;
            }
            ShowScreen(TrainingUiScreen.ModuleSelect);
            SetGameplayForMenu(true);
        }

        public void ShowOrderSelect()
        {
            ShowScreen(TrainingUiScreen.OrderSelect);
            SetGameplayForMenu(true);
        }

        public void TogglePause()
        {
            if (!_sessionActive) return;
            if (_paused) ResumeSession();
            else PauseSession();
        }

        public void PauseSession()
        {
            if (!_sessionActive || _paused) return;
            if (_screen == TrainingUiScreen.CheckReceipts) return;
            Exam?.Pause();
            pausedSince=Time.time;
            _paused = true;
            ShowScreen(TrainingUiScreen.Pause);
            PauseMenuReadability.ApplyIfPresent();
            SetGameplayForMenu(true);
        }

        public void ResumeSession()
        {
            if (!_sessionActive) return;
            if (_screen == TrainingUiScreen.CheckReceipts) return;
            Exam?.Resume();
            if (_paused) _sessionStartTime+=Time.time-pausedSince;
            _paused = false;
            ShowScreen(TrainingUiScreen.TrainingHud);
            SetGameplayForMenu(false);
            if (player != null) player.SetCursorLock(true);
        }

        public void RestartSession()
        {
            BeginSession();
        }

        public void CompleteSession(bool passed, string summary)
        {
            if (!_sessionActive) return;
            StopTrace();
            _lastPassed = passed;
            _lastResultSummary = summary ?? string.Empty;
            _paused = false;
            _sessionActive = false;
            orderTracker?.StopTracking();
            ShowScreen(TrainingUiScreen.Result);
            SetGameplayForMenu(true);
            OnSessionEnded?.Invoke();
        }

        /// <summary>
        /// HUD「结束并结算」：全流程/考核禁止仅靠按钮完成订单；
        /// 必须已触发 OrderCompleted（汤底+米线+装碗）才结算。
        /// </summary>
        public void RequestFinishFromHud()
        {
            if (IsDeliveryExam) { hud?.FlashError("核对两联，送达正确桌位后自动结算"); return; }
            if (IsCleaning) { hud?.FlashError(desk.Closing.Hint); return; }
            if (servingController && (servingController.CanPourSoup || servingController.PouringSoup))
            {
                hud?.FlashError("请完成浇汤后再结算");
                return;
            }
            if (desk && desk.Active && desk.State != TicketDesk.Phase.Collected)
            {
                hud?.FlashError(desk.Next ?? "请按小票完成制作与前台核单");
                return;
            }
            if (RequiresOrderCompletedGate())
            {
                orderTracker?.SetElapsedFromFlow(SessionElapsedSeconds);
                if (orderTracker == null || !orderTracker.CanDeclareOrderCompleted)
                {
                    hud?.FlashError("请先备好汤底、煮熟米线并完成装碗");
                    return;
                }

                var assessed = orderTracker.EvaluateNow();
                RecordAssessment(assessed);
                CompleteSession(assessed.passed, string.IsNullOrEmpty(Receipt) ? assessed.summary : Receipt + "\n" + assessed.summary);
                return;
            }

            // 单模块培训：仍按模块节点结算（不冒充 OrderCompleted）
            bool passed = EvaluatePass();
            CompleteSession(passed, BuildResultSummary(passed));
        }

        private bool RequiresOrderCompletedGate()
        {
            return _mode == TrainingSessionMode.Assessment ||
                   _module == TrainingModuleId.FullWorkflow ||
                   _module == TrainingModuleId.StationAssessment;
        }

        public string GetModuleDisplayName(TrainingModuleId id)
        {
            return id switch
            {
                TrainingModuleId.IngredientKnowledge => "食材与设备认知",
                TrainingModuleId.ChickenStock => "鸡汤熬制",
                TrainingModuleId.BrothPrep => "汤底调制",
                TrainingModuleId.NoodleServing => "米线煮制与装碗",
                TrainingModuleId.CounterOrder => "吧台点餐",
                TrainingModuleId.FrontService => "前厅服务",
                TrainingModuleId.DeliveryCheck => "单项考核 · 核单送餐",
                TrainingModuleId.DeliveryIncident => "突发考核 · 错票处置",
                TrainingModuleId.CleanHall => "前厅打扫",
                TrainingModuleId.CleanKitchen => "后厨打扫",
                TrainingModuleId.CloseStore => "打烊综合联训",
                TrainingModuleId.Dishwashing => "餐具清洗",
                TrainingModuleId.FullWorkflow => "全流程联训",
                TrainingModuleId.StationAssessment => "岗位考核",
                _ => "未选择"
            };
        }

        public string GetModeDisplayName()
        {
            return _mode switch
            {
                TrainingSessionMode.GuidedTraining => Independent ? "独立练习" : "引导练习",
                TrainingSessionMode.Assessment => "考核模式",
                TrainingSessionMode.Knowledge => "认知学习",
                TrainingSessionMode.FreePlay => "自由练习",
                _ => "—"
            };
        }

        public string GetCurrentTaskText()
        {
            if (IsCleaning) return desk.Closing.Title;
            if (servingController && servingController.CanPourSoup) return "米线已装碗，浇入左炉汤底和配菜";
            if (servingController && servingController.PouringSoup) return "正在浇汤并将汤锅放回左炉";
            if (desk && desk.Active && desk.Next != null) return desk.Next;
            if (desk && desk.Active && brothController.State == BrothPreparationState.BrothReady) return "煮米线并装碗";
            if (_module == TrainingModuleId.ChickenStock && stockController != null)
                return stockController.GetStepHintText();
            if ((_module == TrainingModuleId.BrothPrep || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment) && brothController != null)
                return brothController.GetStepHintText();
            if ((_module == TrainingModuleId.NoodleServing || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment) && cookingController != null)
                return "米线煮制与装碗";
            return "按提示完成当前岗位操作";
        }

        public string GetCurrentStepHint()
        {
            if (IsCleaning) return desk.Closing.Hint;
            if (servingController && servingController.CanPourSoup) return "对准出餐碗按 [E] 浇汤";
            if (servingController && servingController.PouringSoup) return "等待汤锅复位";
            if (desk && desk.Active && (WashOnly || FrontOnly || stockController.IsStockReady) && desk.Next != null) return desk.Next;
            if (stockController != null &&
                (_module == TrainingModuleId.ChickenStock || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment) &&
                !stockController.IsStockReady)
            {
                if (stockController.HasActiveError) return stockController.LastErrorMessage;
                return stockController.GetStepHintText();
            }

            if (brothController != null &&
                (_module == TrainingModuleId.BrothPrep || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment) &&
                brothController.State != BrothPreparationState.BrothReady)
            {
                return brothController.GetStepHintText();
            }

            if (cookingController != null)
            {
                if (servingController != null && servingController.IsServing)
                    return "正在将熟米线装入出餐碗…";
                if (cookingController.IsNoodleReady)
                    return "米线已就绪：对准出餐碗按 [E] 装碗";
                return $"米线：{cookingController.CookState}";
            }

            return "对准可交互物体按 [E]";
        }

        public float GetProgress01()
        {
            if (IsDeliveryExam && Exam != null) return Exam.Progress;
            switch (_module)
            {
                case TrainingModuleId.ChickenStock:
                    if (stockController == null) return 0f;
                    if (stockController.IsStockReady) return 1f;
                    if (stockController.IsCooking) return 0.55f + 0.4f * stockController.CookingProgress;
                    return Mathf.Clamp01(((int)stockController.State) / 8f);
                case TrainingModuleId.BrothPrep:
                    return BrothProgress01();
                case TrainingModuleId.NoodleServing:
                    return NoodleProgress01();
                case TrainingModuleId.CounterOrder:
                case TrainingModuleId.FrontService:
                    return .64f * desk.Shift.Progress + .36f * desk.Wash.Progress;
                case TrainingModuleId.CleanHall:
                case TrainingModuleId.CleanKitchen:
                case TrainingModuleId.CloseStore:
                    return desk.Closing.Progress;
                case TrainingModuleId.Dishwashing:
                    return desk.Wash.Progress;
                case TrainingModuleId.FullWorkflow:
                case TrainingModuleId.StationAssessment:
                    return (StockProgress01() + BrothProgress01() + NoodleProgress01()) / 3f;
                default:
                    return 0f;
            }
        }

        // ---------- internals ----------

        private void HandleEscape()
        {
            switch (_screen)
            {
                case TrainingUiScreen.TrainingHud:
                    PauseSession();
                    break;
                case TrainingUiScreen.Pause:
                    ResumeSession();
                    break;
                case TrainingUiScreen.OrderSelect:
                    OnClickBackFromOrderSelect();
                    break;
                case TrainingUiScreen.IngredientKnowledge:
                case TrainingUiScreen.Instructions:
                case TrainingUiScreen.AssessmentSelect:
                case TrainingUiScreen.ModuleSelect:
                case TrainingUiScreen.Result:
                    ShowMainMenu();
                    break;
            }
        }

        private void ShowScreen(TrainingUiScreen screen)
        {
            _screen = screen;
            SetActive(mainMenuPanel, screen == TrainingUiScreen.MainMenu);
            SetActive(moduleSelectPanel, screen == TrainingUiScreen.ModuleSelect);
            SetActive(orderSelectPanel, screen == TrainingUiScreen.OrderSelect);
            SetActive(trainingHudPanel, screen == TrainingUiScreen.TrainingHud || screen == TrainingUiScreen.Pause);
            SetActive(pausePanel, screen == TrainingUiScreen.Pause);
            SetActive(resultPanel, screen == TrainingUiScreen.Result);
            SetActive(ingredientKnowledgePanel, screen == TrainingUiScreen.IngredientKnowledge);
            SetActive(instructionsPanel, screen == TrainingUiScreen.Instructions);
            bool showTrainingHud = screen == TrainingUiScreen.TrainingHud || screen == TrainingUiScreen.Pause;
            ApplyTrainingHudCanvas(showTrainingHud);
            UpdateLegacyHudVisibility(screen);
            assessmentPanel?.Show(screen);
            OnScreenChanged?.Invoke(screen);
        }

        private void ApplyTrainingHudCanvas(bool visible)
        {
            if (trainingHudPanel == null) return;
            if (_trainingHudGroup == null)
                _trainingHudGroup = trainingHudPanel.GetComponent<CanvasGroup>();
            if (_trainingHudGroup == null)
                _trainingHudGroup = trainingHudPanel.AddComponent<CanvasGroup>();

            _trainingHudGroup.alpha = visible ? 1f : 0f;
            _trainingHudGroup.interactable = visible;
            _trainingHudGroup.blocksRaycasts = visible;

            // 独立 Canvas：菜单态关闭绘制，避免 Overlay 残留训练条。
            var hudCanvas = trainingHudPanel.GetComponent<Canvas>();
            if (hudCanvas == null)
            {
                hudCanvas = trainingHudPanel.AddComponent<Canvas>();
                hudCanvas.overrideSorting = true;
                hudCanvas.sortingOrder = 40;
                if (trainingHudPanel.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
                    trainingHudPanel.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            hudCanvas.enabled = visible;

            var nested = trainingHudPanel.GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < nested.Length; i++)
            {
                if (nested[i] != null) nested[i].enabled = visible;
            }

            var renderers = trainingHudPanel.GetComponentsInChildren<CanvasRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].cull = !visible;
            }
        }

        private void UpdateLegacyHudVisibility(TrainingUiScreen screen)
        {
            if (!hideLegacyHudDuringMenus) return;
            if (legacyHudRoot == null)
            {
                var canvas = GameObject.Find("HUD_Canvas");
                if (canvas != null) legacyHudRoot = canvas;
            }

            bool inGameplayHud = screen == TrainingUiScreen.TrainingHud;

            if (legacyHudRoot != null)
            {
                if (_legacyHudCanvas == null)
                    _legacyHudCanvas = legacyHudRoot.GetComponent<Canvas>();
                if (_legacyHudCanvas != null)
                    _legacyHudCanvas.enabled = false;

                // 菜单层：隐藏旧提示避免叠字；训练中：保留交互提示，关掉旧 StepGuide/Controls
                Transform root = legacyHudRoot.transform;
                SetChildActive(root, "StepGuidePanel", false);
                SetChildActive(root, "ControlsHintPanel", false);
                SetChildActive(root, "PauseHintPanel", false);
                SetChildActive(root, "Crosshair", inGameplayHud);
                SetChildActive(root, "InteractionPrompt", inGameplayHud);
            }

            if (_crosshairOverlayCanvas == null)
                _crosshairOverlayCanvas = GameObject.Find("CrosshairOverlayCanvas");
            if (_crosshairOverlayCanvas != null)
            {
                var overlayCanvas = _crosshairOverlayCanvas.GetComponent<Canvas>();
                if (overlayCanvas != null) overlayCanvas.enabled = inGameplayHud;
                var visible = _crosshairOverlayCanvas.transform.Find("VisibleCrosshair");
                if (visible != null) SetActive(visible.gameObject, inGameplayHud);
            }
        }

        private static void SetChildActive(Transform root, string childName, bool active)
        {
            var child = root.Find(childName);
            if (child != null) SetActive(child.gameObject, active);
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }

        private void SetGameplayForMenu(bool menuOpen)
        {
            if (player == null) return;
            player.SetGameplayEnabled(!menuOpen);
        }

        private void ResetModuleStateForSession()
        {
            if (stockController != null &&
                (IsCleaning || _module == TrainingModuleId.ChickenStock || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment))
            {
                stockController.ResetTraining();
            }

            if (brothController != null &&
                (IsCleaning || WashOnly || FrontOnly || _module == TrainingModuleId.BrothPrep || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment || _module == TrainingModuleId.NoodleServing))
            {
                if (_order != null && availableOrders != null)
                {
                    int idx = Array.IndexOf(availableOrders, _order);
                    if (idx >= 0) brothController.TrySelectOrderIndex(idx);
                    else brothController.ResetTraining(keepOrderIndex: true);
                }
                else
                {
                    brothController.ResetTraining(keepOrderIndex: true);
                }

                if (_mode == TrainingSessionMode.Assessment && !IsDeliveryExam)
                    brothController.SetDebugStartWithStockReady(false);
            }

            if (servingController != null)
            {
                servingController.ResetForTraining();
                servingController.SetBrothController(brothController);
                servingController.SetRequireBrothReady(WithTickets || _module == TrainingModuleId.BrothPrep || _mode == TrainingSessionMode.Assessment);
            }
        }

        private void EndSessionInternal(bool showResult)
        {
            StopTrace();
            _sessionActive = false;
            _paused = false;
            if (showResult)
                ShowScreen(TrainingUiScreen.Result);
            OnSessionEnded?.Invoke();
        }

        private bool EvaluatePass()
        {
            if (_mode == TrainingSessionMode.Assessment)
            {
                bool stockOk = stockController == null || stockController.IsStockReady;
                bool brothOk = brothController == null || brothController.State == BrothPreparationState.BrothReady;
                bool noodleOk = cookingController == null || cookingController.IsNoodleReady ||
                                (servingController != null && servingController.HasServedInBowl);
                int maxErrors = 3;
                return stockOk && brothOk && noodleOk && _sessionErrors <= maxErrors;
            }

            // 培训模式：完成当前模块关键节点即可
            return _module switch
            {
                TrainingModuleId.ChickenStock => stockController != null && stockController.IsStockReady,
                TrainingModuleId.BrothPrep => brothController != null &&
                                              brothController.State == BrothPreparationState.BrothReady &&
                                              (!servingController || servingController.HasServedInBowl),
                TrainingModuleId.NoodleServing => servingController != null && servingController.HasServedInBowl,
                _ => GetProgress01() >= 0.99f || _sessionErrors == 0
            };
        }

        private string BuildResultSummary(bool passed)
        {
            string orderName = WashOnly ? desk.Wash.Report : FrontOnly ? desk.Shift.Report + "\n" + desk.Wash.Report : _order != null ? _order.DisplayName : "（无订单）";
            return
                $"{GetModeDisplayName()} · {GetModuleDisplayName(_module)}\n" +
                $"订单：{orderName}\n" +
                $"用时：{FormatTime(SessionElapsedSeconds)}\n" +
                $"错误：{_sessionErrors}\n" +
                $"进度：{Mathf.RoundToInt(GetProgress01() * 100f)}%\n" +
                $"结果：{(passed ? "通过" : "未通过")}";
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int m = total / 60;
            int s = total % 60;
            return $"{m:00}:{s:00}";
        }

        private float StockProgress01()
        {
            if (stockController == null) return 0f;
            if (stockController.IsStockReady) return 1f;
            if (stockController.IsCooking) return 0.6f + 0.35f * stockController.CookingProgress;
            return Mathf.Clamp01(((int)stockController.State) / 8f);
        }

        private float BrothProgress01()
        {
            if (brothController == null) return 0f;
            if (brothController.State == BrothPreparationState.BrothReady)
                return _module == TrainingModuleId.BrothPrep && servingController && !servingController.HasServedInBowl ? .92f : 1f;
            if (brothController.State == BrothPreparationState.Heating)
                return 0.75f + 0.2f * brothController.HeatProgress;
            return Mathf.Clamp01(((int)brothController.State) / 9f);
        }

        private float NoodleProgress01()
        {
            if (servingController != null && servingController.HasServedInBowl) return 1f;
            if (cookingController == null) return 0f;
            if (cookingController.IsNoodleReady) return 0.85f;
            return cookingController.CookState switch
            {
                NoodleBasketCookingController.NoodleCookState.Empty => 0.1f,
                NoodleBasketCookingController.NoodleCookState.Soaked => 0.35f,
                NoodleBasketCookingController.NoodleCookState.Cooking => 0.35f +
                    0.4f * Mathf.Clamp01(cookingController.CookElapsed /
                                         Mathf.Max(0.1f, cookingController.CookDuration)),
                NoodleBasketCookingController.NoodleCookState.Cooked => 0.75f,
                _ => 0f
            };
        }

        private void SubscribeControllers()
        {
            UnsubscribeControllers();
            if (stockController) stockController.EquipmentUsed += EquipmentUsed;
            if (brothController && brothController.TomatoDicing) brothController.TomatoDicing.OnStateChanged += TomatoChanged;
            if (stockController) stockController.OnStateChanged += StockChanged;
            if (stockController) stockController.OperationRejected += StockMiss;
            if (brothController) brothController.OnStateChanged += BrothChanged;
            if (brothController) brothController.OperationRejected += BrothMiss;
            if (cookingController) cookingController.OnCookStateChanged += BasketChanged;
            if (servingController) servingController.OnServingStarted += ServingStarted;

            if (brothController) brothController.OnBrothReady += HandleBrothReady;
            if (stockController) stockController.OnStockReady += HandleStockReady;
            if (servingController) servingController.OnServingCompleted += HandleServingCompleted;
        }

        private void UnsubscribeControllers()
        {
            if (stockController) stockController.EquipmentUsed -= EquipmentUsed;
            if (brothController && brothController.TomatoDicing) brothController.TomatoDicing.OnStateChanged -= TomatoChanged;
            if (stockController) stockController.OnStateChanged -= StockChanged;
            if (stockController) stockController.OperationRejected -= StockMiss;
            if (brothController) brothController.OnStateChanged -= BrothChanged;
            if (brothController) brothController.OperationRejected -= BrothMiss;
            if (cookingController) cookingController.OnCookStateChanged -= BasketChanged;
            if (servingController) servingController.OnServingStarted -= ServingStarted;

            if (brothController != null) brothController.OnBrothReady -= HandleBrothReady;
            if (stockController != null) stockController.OnStockReady -= HandleStockReady;
            if (servingController != null) servingController.OnServingCompleted -= HandleServingCompleted;
        }

        private void HandleBrothReady()
        {
            if (!_sessionActive || _paused) return;
            if (_module == TrainingModuleId.BrothPrep && !RequiresOrderCompletedGate())
            {
                if (servingController && brothController.PotVisual && brothController.PotVisual.transfer)
                    servingController.PreparePracticeBowl();
                else CompleteSession(true, BuildResultSummary(true));
            }
        }

        private void HandleStockReady()
        {
            if (!_sessionActive || _paused) return;
            if (_module == TrainingModuleId.ChickenStock && !RequiresOrderCompletedGate())
                CompleteSession(true, BuildResultSummary(true));
        }

        private void HandleServingCompleted()
        {
            LogStep("serve.end","完成装碗与浇汤");
            if (!_sessionActive || _paused) return;
            if ((_module == TrainingModuleId.NoodleServing || _module == TrainingModuleId.BrothPrep) && !RequiresOrderCompletedGate())
            {
                CompleteSession(true, BuildResultSummary(true));
                return;
            }

            // 全流程/考核：装碗只是 OrderCompleted 三条件之一，不在此强制结算
            orderTracker?.SetElapsedFromFlow(SessionElapsedSeconds);
        }

        private void WireOrderTracker()
        {
            if (orderTracker == null) return;
            orderTracker.Configure(
                sharedOrderSession,
                assessmentRules,
                stockController,
                brothController,
                cookingController,
                servingController);
            orderTracker.OnOrderCompleted -= HandleOrderCompleted;
            orderTracker.OnOrderCompleted += HandleOrderCompleted;
        }

        private void HandleOrderCompleted()
        {
            OnOrderCompleted?.Invoke();
            if (!_sessionActive || _paused) return;
            if (!RequiresOrderCompletedGate()) return;

            orderTracker?.SetElapsedFromFlow(SessionElapsedSeconds);
            var assessed = orderTracker != null
                ? orderTracker.EvaluateNow()
                : new AssessmentResult
                {
                    passed = true,
                    score = 100f,
                    summary = BuildResultSummary(true)
                };

            if (desk && desk.Active)
            {
                desk.ReadyForPickup();
                return;
            }
            // 自动弹出结果：得分写入结果面板
            RecordAssessment(assessed);
            CompleteSession(assessed.passed, assessed.summary);
        }

        public void NotifyError(string message)
        {
            if (!_sessionActive) return;
            LogStep("operation",message,"",0,GetCurrentStepHint());
            hud?.FlashError(message);
        }

        private void LateUpdate()
        {
            if (!_sessionActive || brothController == null) return;
            if (!FrontOnly && !WashOnly && !IsCleaning && _module!=TrainingModuleId.ChickenStock &&
                brothController.Score != null && brothController.Score.errorCount > _sessionErrors)
                _sessionErrors = brothController.Score.errorCount;
        }
    }
}
