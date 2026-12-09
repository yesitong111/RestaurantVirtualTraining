using System;
using UnityEngine;
using UnityEngine.InputSystem;
using RestaurantVirtualTraining.Player;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 培训/考核主流程：主界面 → 模块/订单 → HUD → 暂停/结果。
    /// 不冻结 Time.timeScale，保证场景内 AutoTest 可并行运行。
    /// </summary>
    public class TrainingAppFlowController : MonoBehaviour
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

        [Header("Boot")]
        [Tooltip("Play 进入时显示主界面；AutoTest 手动触发时不冻结时间")]
        [SerializeField] private bool startAtMainMenu = true;
        [SerializeField] private bool unlockPlayerCursorForMenus = true;
        [Tooltip("菜单打开时隐藏旧 HUD 提示条，避免与培训 UI 叠字")]
        [SerializeField] private bool hideLegacyHudDuringMenus = true;
        [SerializeField] private GameObject legacyHudRoot;

        private TrainingUiScreen _screen = TrainingUiScreen.None;
        private TrainingModuleId _module = TrainingModuleId.None;
        private TrainingSessionMode _mode = TrainingSessionMode.None;
        private BrothOrderDefinition _order;
        private float _sessionStartTime;
        private bool _sessionActive;
        private bool _paused;
        private int _sessionErrors;
        private string _lastResultSummary = string.Empty;
        private bool _lastPassed;

        public TrainingUiScreen CurrentScreen => _screen;
        public TrainingModuleId CurrentModule => _module;
        public TrainingSessionMode CurrentMode => _mode;
        public BrothOrderDefinition CurrentOrder => _order;
        public bool IsSessionActive => _sessionActive;
        public bool IsPaused => _paused;
        public float SessionElapsedSeconds => _sessionActive ? Mathf.Max(0f, Time.time - _sessionStartTime) : 0f;
        public int SessionErrorCount => _sessionErrors;
        public string LastResultSummary => _lastResultSummary;
        public bool LastPassed => _lastPassed;
        public BrothOrderDefinition[] AvailableOrders => availableOrders;

        public event Action<TrainingUiScreen> OnScreenChanged;
        public event Action OnSessionStarted;
        public event Action OnSessionEnded;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            if (brothController == null) brothController = FindAnyObjectByType<BrothPreparationController>();
            if (stockController == null) stockController = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (cookingController == null) cookingController = FindAnyObjectByType<NoodleBasketCookingController>();
            if (servingController == null) servingController = FindAnyObjectByType<NoodleServingController>();
            if (hud == null) hud = GetComponentInChildren<TrainingHudController>(true);

            if ((availableOrders == null || availableOrders.Length == 0) && brothController != null)
            {
                // Broth controller holds orders privately; keep inspector assignment preferred.
            }

            SubscribeControllers();
        }

        private void Start()
        {
            if (player != null && unlockPlayerCursorForMenus)
                player.SetLockCursorOnStart(false);

            if (startAtMainMenu)
                ShowMainMenu();
            else
                EnterFreePlay();
        }

        private void OnDestroy()
        {
            UnsubscribeControllers();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                HandleEscape();

            if (_sessionActive && !_paused && hud != null)
                hud.RefreshFromFlow(this);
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
            if (moduleId == TrainingModuleId.IngredientKnowledge)
            {
                ShowScreen(TrainingUiScreen.IngredientKnowledge);
                SetGameplayForMenu(true);
                return;
            }

            // 岗位考核可先选订单再进入全流程；鸡汤单独模块可不选订单
            if (moduleId == TrainingModuleId.ChickenStock)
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

            _order = availableOrders[index];
            if (brothController != null)
                brothController.TrySelectOrderIndex(index);

            BeginSession();
        }

        public void OnClickBackFromModuleSelect()
        {
            ShowMainMenu();
        }

        public void OnClickBackFromOrderSelect()
        {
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
            _sessionActive = true;
            _paused = false;
            _sessionErrors = 0;
            _sessionStartTime = Time.time;
            _lastPassed = false;
            _lastResultSummary = string.Empty;

            ResetModuleStateForSession();
            ShowScreen(TrainingUiScreen.TrainingHud);
            SetGameplayForMenu(false);
            if (player != null) player.SetCursorLock(true);

            hud?.RefreshFromFlow(this);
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
            _paused = true;
            ShowScreen(TrainingUiScreen.Pause);
            SetGameplayForMenu(true);
        }

        public void ResumeSession()
        {
            if (!_sessionActive) return;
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
            _lastPassed = passed;
            _lastResultSummary = summary ?? string.Empty;
            _paused = false;
            _sessionActive = false;
            ShowScreen(TrainingUiScreen.Result);
            SetGameplayForMenu(true);
            OnSessionEnded?.Invoke();
        }

        public void RequestFinishFromHud()
        {
            bool passed = EvaluatePass();
            CompleteSession(passed, BuildResultSummary(passed));
        }

        public string GetModuleDisplayName(TrainingModuleId id)
        {
            return id switch
            {
                TrainingModuleId.IngredientKnowledge => "食材与设备认知",
                TrainingModuleId.ChickenStock => "鸡汤熬制",
                TrainingModuleId.BrothPrep => "汤底调制",
                TrainingModuleId.NoodleServing => "米线煮制与装碗",
                TrainingModuleId.FullWorkflow => "全流程联训",
                TrainingModuleId.StationAssessment => "岗位考核",
                _ => "未选择"
            };
        }

        public string GetModeDisplayName()
        {
            return _mode switch
            {
                TrainingSessionMode.GuidedTraining => "培训模式",
                TrainingSessionMode.Assessment => "考核模式",
                TrainingSessionMode.Knowledge => "认知学习",
                TrainingSessionMode.FreePlay => "自由练习",
                _ => "—"
            };
        }

        public string GetCurrentTaskText()
        {
            if (_module == TrainingModuleId.ChickenStock && stockController != null)
                return $"鸡汤状态：{stockController.State}";
            if ((_module == TrainingModuleId.BrothPrep || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment) && brothController != null)
                return brothController.GetStepHintText();
            if ((_module == TrainingModuleId.NoodleServing || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment) && cookingController != null)
                return $"米线状态：{cookingController.CookState}";
            return "按提示完成当前岗位操作";
        }

        public string GetCurrentStepHint()
        {
            if (stockController != null &&
                (_module == TrainingModuleId.ChickenStock || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment) &&
                !stockController.IsStockReady)
            {
                if (stockController.HasActiveError) return stockController.LastErrorMessage;
                return $"鸡汤：{stockController.State}（按 E 交互）";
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
                case TrainingUiScreen.IngredientKnowledge:
                case TrainingUiScreen.Instructions:
                case TrainingUiScreen.ModuleSelect:
                case TrainingUiScreen.OrderSelect:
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
            UpdateLegacyHudVisibility(screen);
            OnScreenChanged?.Invoke(screen);
        }

        private void UpdateLegacyHudVisibility(TrainingUiScreen screen)
        {
            if (!hideLegacyHudDuringMenus) return;
            if (legacyHudRoot == null)
            {
                var canvas = GameObject.Find("HUD_Canvas");
                if (canvas != null) legacyHudRoot = canvas;
            }

            if (legacyHudRoot == null) return;

            bool inGameplayHud = screen == TrainingUiScreen.TrainingHud;
            bool inMenuOverlay = screen == TrainingUiScreen.MainMenu ||
                                 screen == TrainingUiScreen.ModuleSelect ||
                                 screen == TrainingUiScreen.OrderSelect ||
                                 screen == TrainingUiScreen.Pause ||
                                 screen == TrainingUiScreen.Result ||
                                 screen == TrainingUiScreen.IngredientKnowledge ||
                                 screen == TrainingUiScreen.Instructions;

            // 菜单层：隐藏旧提示避免叠字；训练中：保留准星与交互提示，关掉旧 StepGuide/Controls
            Transform root = legacyHudRoot.transform;
            SetChildActive(root, "StepGuidePanel", false);
            SetChildActive(root, "ControlsHintPanel", !inMenuOverlay);
            SetChildActive(root, "PauseHintPanel", !inMenuOverlay);
            SetChildActive(root, "Crosshair", inGameplayHud || !inMenuOverlay);
            SetChildActive(root, "InteractionPrompt", inGameplayHud);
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
                (_module == TrainingModuleId.ChickenStock || _module == TrainingModuleId.FullWorkflow ||
                 _module == TrainingModuleId.StationAssessment))
            {
                stockController.ResetTraining();
            }

            if (brothController != null &&
                (_module == TrainingModuleId.BrothPrep || _module == TrainingModuleId.FullWorkflow ||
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

                if (_mode == TrainingSessionMode.Assessment)
                    brothController.SetDebugStartWithStockReady(false);
            }

            if (servingController != null && _mode == TrainingSessionMode.Assessment)
                servingController.SetRequireBrothReady(true);
        }

        private void EndSessionInternal(bool showResult)
        {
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
                                              brothController.State == BrothPreparationState.BrothReady,
                TrainingModuleId.NoodleServing => servingController != null && servingController.HasServedInBowl,
                _ => GetProgress01() >= 0.99f || _sessionErrors == 0
            };
        }

        private string BuildResultSummary(bool passed)
        {
            string orderName = _order != null ? _order.DisplayName : "（无订单）";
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
            if (brothController.State == BrothPreparationState.BrothReady) return 1f;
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
            if (brothController != null)
            {
                brothController.OnBrothReady -= HandleBrothReady;
                brothController.OnBrothReady += HandleBrothReady;
            }

            if (stockController != null)
            {
                stockController.OnStockReady -= HandleStockReady;
                stockController.OnStockReady += HandleStockReady;
            }

            if (servingController != null)
            {
                servingController.OnServingCompleted -= HandleServingCompleted;
                servingController.OnServingCompleted += HandleServingCompleted;
            }
        }

        private void UnsubscribeControllers()
        {
            if (brothController != null) brothController.OnBrothReady -= HandleBrothReady;
            if (stockController != null) stockController.OnStockReady -= HandleStockReady;
            if (servingController != null) servingController.OnServingCompleted -= HandleServingCompleted;
        }

        private void HandleBrothReady()
        {
            if (!_sessionActive || _paused) return;
            if (_module == TrainingModuleId.BrothPrep)
                CompleteSession(true, BuildResultSummary(true));
        }

        private void HandleStockReady()
        {
            if (!_sessionActive || _paused) return;
            if (_module == TrainingModuleId.ChickenStock)
                CompleteSession(true, BuildResultSummary(true));
        }

        private void HandleServingCompleted()
        {
            if (!_sessionActive || _paused) return;
            if (_module == TrainingModuleId.NoodleServing)
                CompleteSession(true, BuildResultSummary(true));
            else if (_module == TrainingModuleId.FullWorkflow || _module == TrainingModuleId.StationAssessment)
            {
                bool passed = EvaluatePass();
                if (passed || _mode == TrainingSessionMode.GuidedTraining)
                    CompleteSession(passed, BuildResultSummary(passed));
            }
        }

        public void NotifyError(string message)
        {
            if (!_sessionActive) return;
            _sessionErrors++;
            hud?.FlashError(message);
        }

        private void LateUpdate()
        {
            // 从各控制器同步错误计数增量（汤底）
            if (!_sessionActive || brothController == null) return;
            if (brothController.Score != null && brothController.Score.errorCount > _sessionErrors)
                _sessionErrors = brothController.Score.errorCount;
        }
    }
}
