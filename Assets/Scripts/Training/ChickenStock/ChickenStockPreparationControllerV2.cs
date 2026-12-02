using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 真实门店鸡汤预制流程总控（V2）：
    /// Empty→…→WaterFilled→PowerOn→SimmerModeSelected→Cooking→StockReady。
    /// 香料篮放入后全程浸泡；液位仅由本控制器驱动，颜色/油花由 ChickenBrothVisualController 驱动。
    /// </summary>
    public class ChickenStockPreparationControllerV2 : MonoBehaviour
    {
        [Header("Chicken")]
        [SerializeField] private Transform wholeChicken;
        [SerializeField] private Transform chickenStagingPoint;
        [SerializeField] private Transform chickenLoadTarget;
        [SerializeField] private float chickenMoveDuration = 0.7f;

        [Header("Aromatics Basket")]
        [SerializeField] private Transform aromaticsBasketRoot;
        [SerializeField] private Transform basketRestAnchor;
        [SerializeField] private Transform basketLiftTarget;
        [SerializeField] private GameObject aromaticsIngredientSet;
        [SerializeField] private float basketMoveDuration = 0.85f;

        [Header("Water Level (height only)")]
        [SerializeField] private Transform brothVolume;
        [SerializeField] private Transform brothSurface;
        [SerializeField] private GameObject waterStreamVisual;
        [SerializeField] private ParticleSystem waterStreamParticles;
        [SerializeField] private float waterFillDuration = 3.5f;
        [SerializeField] private float emptyVolumeScaleY = 0.002f;
        [SerializeField] private float filledVolumeScaleY = 0.07f;
        [SerializeField] private float emptySurfaceLocalY = 0.70f;
        [SerializeField] private float filledSurfaceLocalY = 0.76f;

        [Header("Lid (gate flag, not a workflow state)")]
        [SerializeField] private Transform lidPivot;
        [SerializeField] private Vector3 lidOpenLocalEuler = Vector3.zero;
        [SerializeField] private Vector3 lidClosedLocalEuler = new Vector3(70f, 0f, 0f);
        [SerializeField] private float lidMoveDuration = 0.8f;

        [Header("Cooking")]
        [SerializeField] private float cookDuration = 9f;
        [Tooltip("开发演示用炖煮目标温度（℃）。仅为 Inspector 可调演示参数，不是已确认的门店工艺标准。")]
        [SerializeField] private float targetTemperatureCelsius = 92f;
        [SerializeField] private ChickenBrothVisualController brothVisual;
        [SerializeField] private Renderer powerIndicatorRenderer;
        [SerializeField] private Renderer heatIndicatorRenderer;
        [SerializeField] private Color indicatorOffColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        [SerializeField] private Color powerOnColor = new Color(0.25f, 0.85f, 1f, 1f);
        [SerializeField] private Color heatOnColor = new Color(1f, 0.45f, 0.15f, 1f);
        [SerializeField] private TMPPanelDisplay panelDisplay;

        [Header("Feedback")]
        [SerializeField] private float errorMessageDuration = 2.2f;

        [Header("Events")]
        [SerializeField] private UnityEvent<ChickenStockStateV2> onStateChangedUnity;
        [SerializeField] private UnityEvent onStockReadyUnity;

        [Serializable]
        public class TMPPanelDisplay
        {
            public TMPro.TMP_Text statusText;
            public GameObject displayRoot;
        }

        private ChickenStockStateV2 _state = ChickenStockStateV2.Empty;
        private bool _isCooking;
        private bool _isStockReady;
        private bool _isBusy;
        private bool _faucetOpen;
        private bool _lidClosed;
        private bool _completionFired;
        private float _waterProgress;
        private float _cookElapsed;
        private float _cookingProgress;
        private string _lastErrorMessage = string.Empty;
        private float _errorMessageTimer;
        private Coroutine _activeRoutine;
        private Vector3 _chickenStagingWorldPos;
        private Quaternion _chickenStagingWorldRot;
        private Vector3 _chickenLoadWorldPos;
        private Quaternion _chickenLoadWorldRot;
        private Vector3 _brothVolumeBaseLocalPos;
        private Vector3 _brothVolumeBaseLocalScale;
        private Vector3 _brothSurfaceBaseLocalPos;
        private Vector3 _brothSurfaceBaseLocalScale;
        private MaterialPropertyBlock _indicatorMpb;
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorIdLegacy = Shader.PropertyToID("_Color");

        public ChickenStockStateV2 State => _state;
        public bool IsCooking => _isCooking;
        public bool IsStockReady => _isStockReady;
        public bool IsBusy => _isBusy;
        public bool IsFaucetOpen => _faucetOpen;
        public bool IsLidClosed => _lidClosed;
        public float WaterProgress => _waterProgress;
        public float CookDuration => cookDuration;
        public float CookElapsed => _cookElapsed;
        public float CookingProgress => _cookingProgress;
        public float TargetTemperatureCelsius => targetTemperatureCelsius;
        public string LastErrorMessage => _lastErrorMessage;
        public bool HasActiveError => _errorMessageTimer > 0f && !string.IsNullOrEmpty(_lastErrorMessage);
        public ChickenBrothVisualController BrothVisual => brothVisual;

        public event Action<ChickenStockStateV2> OnStateChanged;
        public event Action OnStockReady;
        public event Action OnTrainingReset;
        public event Action<float> OnCookingProgressChanged;

        private void Awake()
        {
            CacheTransforms();
            ApplyInitialVisuals();
            SetState(ChickenStockStateV2.Empty, force: true);
        }

        private void Update()
        {
            if (_errorMessageTimer > 0f)
            {
                _errorMessageTimer -= Time.deltaTime;
                if (_errorMessageTimer <= 0f) _lastErrorMessage = string.Empty;
            }

            if (_faucetOpen && _state < ChickenStockStateV2.WaterFilled)
            {
                float speed = 1f / Mathf.Max(0.1f, waterFillDuration);
                _waterProgress = Mathf.MoveTowards(_waterProgress, 1f, Time.deltaTime * speed);
                ApplyWaterLevel(_waterProgress);
                if (_waterProgress >= 0.999f)
                {
                    _waterProgress = 1f;
                    ApplyWaterLevel(1f);
                    SetFaucetVisual(false);
                    _faucetOpen = false;
                    brothVisual?.ApplyFreshWater();
                    TryAdvanceTo(ChickenStockStateV2.WaterFilled);
                }
            }

            if (_state == ChickenStockStateV2.Cooking)
            {
                _cookElapsed += Time.deltaTime;
                float p = Mathf.Clamp01(_cookElapsed / Mathf.Max(0.1f, cookDuration));
                SetCookingProgress(p);
                if (_cookElapsed >= cookDuration)
                {
                    _cookElapsed = cookDuration;
                    SetCookingProgress(1f);
                    CompleteCooking();
                }
            }
        }

        public string GetStepHintText()
        {
            if (HasActiveError) return _lastErrorMessage;

            switch (_state)
            {
                case ChickenStockStateV2.Empty:
                    return "Add Whole Chicken";
                case ChickenStockStateV2.ChickenLoaded:
                    return "Load Aromatics";
                case ChickenStockStateV2.AromaticsPrepared:
                    return "Place Aromatics Basket into Stock";
                case ChickenStockStateV2.AromaticsPlaced:
                    return "Fill with Water";
                case ChickenStockStateV2.WaterFilled:
                    return "Power On";
                case ChickenStockStateV2.PowerOn:
                    return "Select Simmer Mode";
                case ChickenStockStateV2.SimmerModeSelected:
                    return _lidClosed
                        ? "Start Chicken Stock Preparation"
                        : "Close Lid, then Start Chicken Stock Preparation";
                case ChickenStockStateV2.Cooking:
                    return $"Cooking Chicken Stock: {Mathf.RoundToInt(_cookingProgress * 100f)}%";
                case ChickenStockStateV2.StockReady:
                    return "Chicken Stock Ready\n鸡汤预制完成，可供后续汤底制作使用。";
                default:
                    return string.Empty;
            }
        }

        public void ShowError(string message)
        {
            _lastErrorMessage = message;
            _errorMessageTimer = errorMessageDuration;
        }

        public bool TryLoadChicken()
        {
            if (_isBusy) return false;
            if (_state != ChickenStockStateV2.Empty)
            {
                ShowError(_state >= ChickenStockStateV2.ChickenLoaded ? "Chicken Already Loaded" : "Add Chicken First");
                return false;
            }

            StartTrackedRoutine(LoadChickenRoutine());
            return true;
        }

        public bool TryPrepareAromatics()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockStateV2.ChickenLoaded)
            {
                ShowError("Add Chicken First");
                return false;
            }

            if (_state != ChickenStockStateV2.ChickenLoaded)
            {
                ShowError(_state >= ChickenStockStateV2.AromaticsPrepared ? "Aromatics Already Loaded" : "Load Aromatics First");
                return false;
            }

            if (aromaticsIngredientSet != null) aromaticsIngredientSet.SetActive(true);
            TryAdvanceTo(ChickenStockStateV2.AromaticsPrepared);
            return true;
        }

        public bool TryPlaceBasket()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockStateV2.AromaticsPrepared)
            {
                ShowError(_state < ChickenStockStateV2.ChickenLoaded ? "Add Chicken First" : "Load Aromatics First");
                return false;
            }

            if (_state != ChickenStockStateV2.AromaticsPrepared)
            {
                ShowError("Aromatics Basket Already Placed");
                return false;
            }

            StartTrackedRoutine(PlaceBasketRoutine());
            return true;
        }

        /// <summary>V2 流程禁止提起香料篮。</summary>
        public bool TryLiftBasket()
        {
            ShowError("Keep Aromatics Basket in Stock");
            return false;
        }

        public bool TryToggleFaucet()
        {
            if (_isBusy) return false;

            if (_state < ChickenStockStateV2.AromaticsPlaced)
            {
                if (_state < ChickenStockStateV2.ChickenLoaded) ShowError("Add Chicken First");
                else if (_state < ChickenStockStateV2.AromaticsPrepared) ShowError("Load Aromatics First");
                else ShowError("Place Aromatics Basket First");
                return false;
            }

            if (_state >= ChickenStockStateV2.WaterFilled && _waterProgress >= 0.999f)
            {
                if (_faucetOpen)
                {
                    _faucetOpen = false;
                    SetFaucetVisual(false);
                }

                return true;
            }

            if (_faucetOpen)
            {
                _faucetOpen = false;
                SetFaucetVisual(false);
                return true;
            }

            _faucetOpen = true;
            SetFaucetVisual(true);
            // 注水过程中保持清水视觉
            if (_waterProgress <= 0.001f)
            {
                brothVisual?.SetWaterVisible(true);
                brothVisual?.ApplyFreshWater();
            }

            return true;
        }

        public bool TryToggleLid()
        {
            if (_isBusy) return false;

            if (_state == ChickenStockStateV2.Cooking)
            {
                ShowError("Wait Until Cooking Is Complete");
                return false;
            }

            if (_state < ChickenStockStateV2.WaterFilled)
            {
                ShowError("Fill Water First");
                return false;
            }

            if (_lidClosed)
            {
                if (_state == ChickenStockStateV2.StockReady ||
                    _state == ChickenStockStateV2.WaterFilled ||
                    _state == ChickenStockStateV2.PowerOn ||
                    _state == ChickenStockStateV2.SimmerModeSelected)
                {
                    // 开机/选模式阶段已关盖则允许保持；完成后可打开检查
                    if (_state == ChickenStockStateV2.StockReady)
                    {
                        StartTrackedRoutine(MoveLidRoutine(close: false));
                        return true;
                    }

                    ShowError("Lid Already Closed");
                    return false;
                }
            }

            StartTrackedRoutine(MoveLidRoutine(close: !_lidClosed));
            return true;
        }

        public bool TryPowerOn()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockStateV2.WaterFilled)
            {
                if (_state < ChickenStockStateV2.ChickenLoaded) ShowError("Add Chicken First");
                else if (_state < ChickenStockStateV2.AromaticsPrepared) ShowError("Load Aromatics First");
                else if (_state < ChickenStockStateV2.AromaticsPlaced) ShowError("Place Aromatics Basket First");
                else ShowError("Fill Water First");
                return false;
            }

            if (_state != ChickenStockStateV2.WaterFilled)
            {
                ShowError(_state > ChickenStockStateV2.WaterFilled ? "Already Powered On" : "Fill Water First");
                return false;
            }

            SetPowerIndicator(true);
            SetHeatIndicator(false);
            SetPanelText($"ON  {targetTemperatureCelsius:0}C");
            TryAdvanceTo(ChickenStockStateV2.PowerOn);
            return true;
        }

        public bool TrySelectSimmerMode()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockStateV2.PowerOn)
            {
                ShowError(_state < ChickenStockStateV2.WaterFilled ? "Fill Water First" : "Power On First");
                return false;
            }

            if (_state != ChickenStockStateV2.PowerOn)
            {
                ShowError(_state > ChickenStockStateV2.PowerOn ? "Simmer Mode Already Selected" : "Power On First");
                return false;
            }

            SetPanelText($"SIMMER  {targetTemperatureCelsius:0}C");
            TryAdvanceTo(ChickenStockStateV2.SimmerModeSelected);
            return true;
        }

        public bool TryStartCooking()
        {
            if (_isBusy) return false;

            if (_state == ChickenStockStateV2.Cooking)
            {
                ShowError("Already Cooking");
                return false;
            }

            if (_state >= ChickenStockStateV2.StockReady)
            {
                ShowError("Chicken Stock Already Prepared");
                return false;
            }

            if (_state < ChickenStockStateV2.ChickenLoaded) { ShowError("Add Chicken First"); return false; }
            if (_state < ChickenStockStateV2.AromaticsPrepared) { ShowError("Load Aromatics First"); return false; }
            if (_state < ChickenStockStateV2.AromaticsPlaced) { ShowError("Place Aromatics Basket First"); return false; }
            if (_state < ChickenStockStateV2.WaterFilled) { ShowError("Fill Water First"); return false; }
            if (_state < ChickenStockStateV2.PowerOn) { ShowError("Power On First"); return false; }
            if (_state < ChickenStockStateV2.SimmerModeSelected) { ShowError("Select Simmer Mode First"); return false; }
            if (!_lidClosed) { ShowError("Close Lid First"); return false; }

            _cookElapsed = 0f;
            _completionFired = false;
            _isCooking = true;
            SetCookingProgress(0f);
            SetHeatIndicator(true);
            SetPanelText($"HEATING  {targetTemperatureCelsius:0}C");
            TryAdvanceTo(ChickenStockStateV2.Cooking);
            return true;
        }

        public void ResetTraining()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            if (_indicatorMpb == null || (wholeChicken != null && chickenLoadTarget != null && _chickenLoadWorldPos == Vector3.zero))
            {
                CacheTransforms();
            }

            _isBusy = false;
            _isCooking = false;
            _isStockReady = false;
            _faucetOpen = false;
            _lidClosed = false;
            _completionFired = false;
            _waterProgress = 0f;
            _cookElapsed = 0f;
            _cookingProgress = 0f;
            _lastErrorMessage = string.Empty;
            _errorMessageTimer = 0f;

            SetFaucetVisual(false);
            SetPowerIndicator(false);
            SetHeatIndicator(false);
            SetPanelText(string.Empty);
            ApplyWaterLevel(0f);
            brothVisual?.ResetVisuals();

            if (aromaticsIngredientSet != null) aromaticsIngredientSet.SetActive(false);

            if (wholeChicken != null)
            {
                wholeChicken.SetPositionAndRotation(_chickenStagingWorldPos, _chickenStagingWorldRot);
                wholeChicken.gameObject.SetActive(false);
            }

            // 初始香料篮在抬起位等待装入后放入；完成后保持浸泡，仅 Reset 时回到抬起位
            if (aromaticsBasketRoot != null && basketLiftTarget != null)
            {
                aromaticsBasketRoot.position = basketLiftTarget.position;
                aromaticsBasketRoot.rotation = basketLiftTarget.rotation;
            }

            if (lidPivot != null)
            {
                lidPivot.localRotation = Quaternion.Euler(lidOpenLocalEuler);
            }

            SetState(ChickenStockStateV2.Empty, force: true);
            OnTrainingReset?.Invoke();
        }

        private void CompleteCooking()
        {
            if (_completionFired) return;
            _completionFired = true;
            _isCooking = false;
            _isStockReady = true;
            SetCookingProgress(1f);
            brothVisual?.ApplyStockReady();
            SetHeatIndicator(false);
            SetPowerIndicator(true);
            SetPanelText("READY");
            SetState(ChickenStockStateV2.StockReady);
            OnStockReady?.Invoke();
            onStockReadyUnity?.Invoke();
        }

        private void SetCookingProgress(float progress01)
        {
            progress01 = Mathf.Clamp01(progress01);
            if (Mathf.Abs(progress01 - _cookingProgress) < 0.00005f) return;
            _cookingProgress = progress01;
            brothVisual?.ApplyCookingProgress(_cookingProgress);
            OnCookingProgressChanged?.Invoke(_cookingProgress);
        }

        private IEnumerator LoadChickenRoutine()
        {
            _isBusy = true;
            if (wholeChicken != null)
            {
                wholeChicken.gameObject.SetActive(true);
                Vector3 startPos = wholeChicken.position;
                Quaternion startRot = wholeChicken.rotation;
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / Mathf.Max(0.05f, chickenMoveDuration);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    wholeChicken.SetPositionAndRotation(
                        Vector3.Lerp(startPos, _chickenLoadWorldPos, e),
                        Quaternion.Slerp(startRot, _chickenLoadWorldRot, e));
                    yield return null;
                }

                wholeChicken.SetPositionAndRotation(_chickenLoadWorldPos, _chickenLoadWorldRot);
            }

            TryAdvanceTo(ChickenStockStateV2.ChickenLoaded);
            _isBusy = false;
            _activeRoutine = null;
        }

        private IEnumerator PlaceBasketRoutine()
        {
            _isBusy = true;
            if (aromaticsBasketRoot != null && basketRestAnchor != null)
            {
                Vector3 start = aromaticsBasketRoot.position;
                Quaternion startRot = aromaticsBasketRoot.rotation;
                Vector3 end = basketRestAnchor.position;
                Quaternion endRot = basketRestAnchor.rotation;
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / Mathf.Max(0.05f, basketMoveDuration);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    aromaticsBasketRoot.SetPositionAndRotation(
                        Vector3.Lerp(start, end, e),
                        Quaternion.Slerp(startRot, endRot, e));
                    yield return null;
                }

                aromaticsBasketRoot.SetPositionAndRotation(end, endRot);
            }

            TryAdvanceTo(ChickenStockStateV2.AromaticsPlaced);
            _isBusy = false;
            _activeRoutine = null;
        }

        private IEnumerator MoveLidRoutine(bool close)
        {
            _isBusy = true;
            if (lidPivot != null)
            {
                Quaternion start = lidPivot.localRotation;
                Quaternion end = Quaternion.Euler(close ? lidClosedLocalEuler : lidOpenLocalEuler);
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / Mathf.Max(0.05f, lidMoveDuration);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    lidPivot.localRotation = Quaternion.Slerp(start, end, e);
                    yield return null;
                }

                lidPivot.localRotation = end;
            }

            _lidClosed = close;
            _isBusy = false;
            _activeRoutine = null;
        }

        private void TryAdvanceTo(ChickenStockStateV2 next)
        {
            if (next == _state) return;
            if ((int)next != (int)_state + 1) return;
            SetState(next);
        }

        private void SetState(ChickenStockStateV2 next, bool force = false)
        {
            if (!force && next == _state) return;
            _state = next;
            if (_state == ChickenStockStateV2.StockReady) _isStockReady = true;
            OnStateChanged?.Invoke(_state);
            onStateChangedUnity?.Invoke(_state);
        }

        private void StartTrackedRoutine(IEnumerator routine)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(routine);
        }

        private void CacheTransforms()
        {
            if (wholeChicken != null)
            {
                _chickenLoadWorldPos = chickenLoadTarget != null ? chickenLoadTarget.position : wholeChicken.position;
                _chickenLoadWorldRot = chickenLoadTarget != null ? chickenLoadTarget.rotation : wholeChicken.rotation;
                if (chickenStagingPoint != null)
                {
                    _chickenStagingWorldPos = chickenStagingPoint.position;
                    _chickenStagingWorldRot = chickenStagingPoint.rotation;
                }
                else
                {
                    _chickenStagingWorldPos = _chickenLoadWorldPos + new Vector3(-0.55f, 0.05f, 0.25f);
                    _chickenStagingWorldRot = _chickenLoadWorldRot;
                }
            }

            if (brothVolume != null)
            {
                _brothVolumeBaseLocalPos = brothVolume.localPosition;
                _brothVolumeBaseLocalScale = brothVolume.localScale;
                if (filledVolumeScaleY <= 0.001f)
                {
                    filledVolumeScaleY = Mathf.Max(0.01f, _brothVolumeBaseLocalScale.y);
                }
            }

            if (brothSurface != null)
            {
                _brothSurfaceBaseLocalPos = brothSurface.localPosition;
                _brothSurfaceBaseLocalScale = brothSurface.localScale;
                if (Mathf.Abs(filledSurfaceLocalY - emptySurfaceLocalY) < 0.0001f)
                {
                    filledSurfaceLocalY = _brothSurfaceBaseLocalPos.y;
                    emptySurfaceLocalY = filledSurfaceLocalY - 0.06f;
                }
            }

            _indicatorMpb = new MaterialPropertyBlock();
        }

        private void ApplyInitialVisuals()
        {
            if (aromaticsIngredientSet != null) aromaticsIngredientSet.SetActive(false);
            if (wholeChicken != null)
            {
                wholeChicken.SetPositionAndRotation(_chickenStagingWorldPos, _chickenStagingWorldRot);
                wholeChicken.gameObject.SetActive(false);
            }

            if (aromaticsBasketRoot != null && basketLiftTarget != null)
            {
                aromaticsBasketRoot.position = basketLiftTarget.position;
                aromaticsBasketRoot.rotation = basketLiftTarget.rotation;
            }

            if (lidPivot != null) lidPivot.localRotation = Quaternion.Euler(lidOpenLocalEuler);
            ApplyWaterLevel(0f);
            SetFaucetVisual(false);
            SetPowerIndicator(false);
            SetHeatIndicator(false);
            SetPanelText(string.Empty);
            brothVisual?.ResetVisuals();
        }

        private void ApplyWaterLevel(float progress01)
        {
            progress01 = Mathf.Clamp01(progress01);
            bool visible = progress01 > 0.01f;

            if (brothVolume != null)
            {
                if (brothVolume.gameObject.activeSelf != visible) brothVolume.gameObject.SetActive(visible);
                float yScale = Mathf.Lerp(emptyVolumeScaleY, filledVolumeScaleY, progress01);
                float yPos = _brothVolumeBaseLocalPos.y - (filledVolumeScaleY - yScale) * 0.5f;
                brothVolume.localScale = new Vector3(_brothVolumeBaseLocalScale.x, yScale, _brothVolumeBaseLocalScale.z);
                brothVolume.localPosition = new Vector3(_brothVolumeBaseLocalPos.x, yPos, _brothVolumeBaseLocalPos.z);
            }

            if (brothSurface != null)
            {
                if (brothSurface.gameObject.activeSelf != visible) brothSurface.gameObject.SetActive(visible);
                float y = Mathf.Lerp(emptySurfaceLocalY, filledSurfaceLocalY, progress01);
                brothSurface.localPosition = new Vector3(_brothSurfaceBaseLocalPos.x, y, _brothSurfaceBaseLocalPos.z);
                brothSurface.localScale = new Vector3(
                    _brothSurfaceBaseLocalScale.x,
                    Mathf.Max(0.0001f, _brothSurfaceBaseLocalScale.y),
                    _brothSurfaceBaseLocalScale.z);
            }

            if (visible && brothVisual != null && _state <= ChickenStockStateV2.SimmerModeSelected)
            {
                brothVisual.SetWaterVisible(true);
                brothVisual.ApplyFreshWater();
            }
            else if (!visible)
            {
                brothVisual?.SetWaterVisible(false);
            }
        }

        private void SetFaucetVisual(bool active)
        {
            if (waterStreamVisual != null) waterStreamVisual.SetActive(active);
            if (waterStreamParticles != null)
            {
                if (active) waterStreamParticles.Play();
                else waterStreamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void SetPowerIndicator(bool on) => SetIndicator(powerIndicatorRenderer, on ? powerOnColor : indicatorOffColor);
        private void SetHeatIndicator(bool on) => SetIndicator(heatIndicatorRenderer, on ? heatOnColor : indicatorOffColor);

        private void SetIndicator(Renderer rend, Color c)
        {
            if (rend == null) return;
            if (_indicatorMpb == null) _indicatorMpb = new MaterialPropertyBlock();
            rend.GetPropertyBlock(_indicatorMpb);
            _indicatorMpb.SetColor(ColorId, c);
            _indicatorMpb.SetColor(ColorIdLegacy, c);
            rend.SetPropertyBlock(_indicatorMpb);
        }

        private void SetPanelText(string text)
        {
            if (panelDisplay == null) return;
            if (panelDisplay.displayRoot != null)
            {
                bool on = !string.IsNullOrEmpty(text);
                if (panelDisplay.displayRoot.activeSelf != on) panelDisplay.displayRoot.SetActive(on);
            }

            if (panelDisplay.statusText != null) panelDisplay.statusText.text = text ?? string.Empty;
        }
    }
}
