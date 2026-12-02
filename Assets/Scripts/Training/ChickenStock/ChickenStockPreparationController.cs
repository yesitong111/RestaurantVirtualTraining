using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 鸡汤预制流程总控：状态顺序流转、动画/计时/液位、重置与对外事件。
    /// 交互入口由各 IInteractable 组件调用本控制器，避免多脚本争夺同一 Transform。
    /// </summary>
    public class ChickenStockPreparationController : MonoBehaviour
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
        [SerializeField] private Transform detachableHook;
        [SerializeField] private GameObject aromaticsIngredientSet;
        [SerializeField] private float basketMoveDuration = 0.85f;

        [Header("Water / Broth")]
        [SerializeField] private Transform brothVolume;
        [SerializeField] private Transform brothSurface;
        [SerializeField] private Transform waterOutletAnchor;
        [SerializeField] private Transform waterFlowTarget;
        [SerializeField] private GameObject waterStreamVisual;
        [SerializeField] private ParticleSystem waterStreamParticles;
        [SerializeField] private float waterFillDuration = 3.5f;
        [SerializeField] private float emptyVolumeScaleY = 0.002f;
        [SerializeField] private float filledVolumeScaleY = 0.07f;
        [SerializeField] private float emptySurfaceLocalY = 0.70f;
        [SerializeField] private float filledSurfaceLocalY = 0.76f;

        [Header("Lid")]
        [SerializeField] private Transform lidPivot;
        [SerializeField] private Vector3 lidOpenLocalEuler = Vector3.zero;
        [SerializeField] private Vector3 lidClosedLocalEuler = new Vector3(-105f, 0f, 0f);
        [SerializeField] private float lidMoveDuration = 0.8f;

        [Header("Cooking")]
        [SerializeField] private float cookDuration = 9f;
        [SerializeField] private Renderer indicatorLightRenderer;
        [SerializeField] private Color indicatorOffColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        [SerializeField] private Color indicatorOnColor = new Color(0.2f, 0.95f, 0.35f, 1f);
        [SerializeField] private ParticleSystem steamParticles;
        [SerializeField] private ParticleSystem bubbleParticles;
        [SerializeField] private float surfaceRippleAmplitude = 0.0015f;
        [SerializeField] private float surfaceRippleSpeed = 4.5f;

        [Header("Feedback")]
        [SerializeField] private float errorMessageDuration = 2.2f;

        [Header("Events")]
        [SerializeField] private UnityEvent<ChickenStockState> onStateChangedUnity;
        [SerializeField] private UnityEvent onStockReadyUnity;

        private ChickenStockState _state = ChickenStockState.Empty;
        private bool _isCooking;
        private bool _isStockReady;
        private bool _isBusy;
        private bool _faucetOpen;
        private float _waterProgress;
        private float _cookElapsed;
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
        private float _surfaceRippleBaseY;
        private MaterialPropertyBlock _indicatorMpb;
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorIdLegacy = Shader.PropertyToID("_Color");

        public ChickenStockState State => _state;
        public bool IsCooking => _isCooking;
        public bool IsStockReady => _isStockReady;
        public bool IsBusy => _isBusy;
        public bool IsFaucetOpen => _faucetOpen;
        public float WaterProgress => _waterProgress;
        public float CookDuration => cookDuration;
        public float CookElapsed => _cookElapsed;
        public string LastErrorMessage => _lastErrorMessage;
        public bool HasActiveError => _errorMessageTimer > 0f && !string.IsNullOrEmpty(_lastErrorMessage);

        public event Action<ChickenStockState> OnStateChanged;
        public event Action OnStockReady;
        public event Action OnTrainingReset;

        private void Awake()
        {
            CacheTransforms();
            ApplyInitialVisuals();
            SetState(ChickenStockState.Empty, force: true);
        }

        private void Update()
        {
            if (_errorMessageTimer > 0f)
            {
                _errorMessageTimer -= Time.deltaTime;
                if (_errorMessageTimer <= 0f)
                {
                    _lastErrorMessage = string.Empty;
                }
            }

            if (_faucetOpen && _state < ChickenStockState.WaterFilled)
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
                    TryAdvanceTo(ChickenStockState.WaterFilled);
                }
            }

            if (_state == ChickenStockState.Cooking)
            {
                _cookElapsed += Time.deltaTime;
                ApplySurfaceRipple(true);
                if (_cookElapsed >= cookDuration)
                {
                    _cookElapsed = cookDuration;
                    CompleteCooking();
                }
            }
            else
            {
                ApplySurfaceRipple(false);
            }
        }

        public string GetStepHintText()
        {
            if (HasActiveError)
            {
                return _lastErrorMessage;
            }

            switch (_state)
            {
                case ChickenStockState.Empty:
                    return "Add Whole Chicken";
                case ChickenStockState.ChickenLoaded:
                    return "Load Ginger, Garlic and Spring Onion";
                case ChickenStockState.AromaticsPrepared:
                    return "Place Aromatics Basket into Stock";
                case ChickenStockState.AromaticsPlaced:
                    return "Fill Water";
                case ChickenStockState.WaterFilled:
                    return "Close Lid";
                case ChickenStockState.LidClosed:
                    return "Start Chicken Stock Preparation";
                case ChickenStockState.Cooking:
                    int sec = Mathf.FloorToInt(_cookElapsed);
                    int total = Mathf.RoundToInt(cookDuration);
                    return $"Cooking Chicken Stock: {sec} / {total}s";
                case ChickenStockState.StockReady:
                    return "Lift Aromatics Basket";
                case ChickenStockState.AromaticsRemoved:
                    return "Chicken Stock Ready";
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
            if (_state != ChickenStockState.Empty)
            {
                ShowError(_state >= ChickenStockState.ChickenLoaded ? "Chicken Already Loaded" : "Add Chicken First");
                return false;
            }

            StartTrackedRoutine(LoadChickenRoutine());
            return true;
        }

        public bool TryPrepareAromatics()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockState.ChickenLoaded)
            {
                ShowError("Add Chicken First");
                return false;
            }

            if (_state != ChickenStockState.ChickenLoaded)
            {
                ShowError(_state >= ChickenStockState.AromaticsPrepared ? "Aromatics Already Loaded" : "Load Aromatics First");
                return false;
            }

            if (aromaticsIngredientSet != null)
            {
                aromaticsIngredientSet.SetActive(true);
            }

            TryAdvanceTo(ChickenStockState.AromaticsPrepared);
            return true;
        }

        public bool TryPlaceBasket()
        {
            if (_isBusy) return false;
            if (_state < ChickenStockState.AromaticsPrepared)
            {
                ShowError(_state < ChickenStockState.ChickenLoaded ? "Add Chicken First" : "Load Aromatics First");
                return false;
            }

            if (_state != ChickenStockState.AromaticsPrepared)
            {
                ShowError("Aromatics Basket Already Placed");
                return false;
            }

            StartTrackedRoutine(MoveBasketRoutine(toRest: true, ChickenStockState.AromaticsPlaced));
            return true;
        }

        public bool TryToggleFaucet()
        {
            if (_isBusy) return false;

            if (_state < ChickenStockState.AromaticsPlaced)
            {
                if (_state < ChickenStockState.ChickenLoaded) ShowError("Add Chicken First");
                else if (_state < ChickenStockState.AromaticsPrepared) ShowError("Load Aromatics First");
                else ShowError("Place Aromatics Basket First");
                return false;
            }

            if (_state >= ChickenStockState.WaterFilled && _waterProgress >= 0.999f)
            {
                // 已满：允许关闭视觉，不允许继续涨水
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
            return true;
        }

        public bool TryToggleLid()
        {
            if (_isBusy) return false;

            if (_state == ChickenStockState.WaterFilled)
            {
                StartTrackedRoutine(MoveLidRoutine(close: true, ChickenStockState.LidClosed));
                return true;
            }

            if (_state == ChickenStockState.StockReady || _state == ChickenStockState.AromaticsRemoved)
            {
                // 熬制完成后允许重新打开翻盖（不回退业务状态）
                StartTrackedRoutine(MoveLidRoutine(close: false, keepState: true));
                return true;
            }

            if (_state == ChickenStockState.LidClosed)
            {
                ShowError("Lid Already Closed");
                return false;
            }

            if (_state == ChickenStockState.Cooking)
            {
                ShowError("Wait Until Cooking Is Complete");
                return false;
            }

            if (_state < ChickenStockState.WaterFilled)
            {
                ShowError("Fill Water First");
                return false;
            }

            return false;
        }

        public bool TryStartCooking()
        {
            if (_isBusy) return false;

            if (_state == ChickenStockState.Cooking)
            {
                ShowError("Already Cooking");
                return false;
            }

            if (_state > ChickenStockState.LidClosed)
            {
                ShowError("Chicken Stock Already Prepared");
                return false;
            }

            if (_state < ChickenStockState.ChickenLoaded) { ShowError("Add Chicken First"); return false; }
            if (_state < ChickenStockState.AromaticsPrepared) { ShowError("Load Aromatics First"); return false; }
            if (_state < ChickenStockState.AromaticsPlaced) { ShowError("Place Aromatics Basket First"); return false; }
            if (_state < ChickenStockState.WaterFilled) { ShowError("Fill Water First"); return false; }
            if (_state < ChickenStockState.LidClosed) { ShowError("Close Lid First"); return false; }

            _cookElapsed = 0f;
            _isCooking = true;
            SetIndicator(true);
            SetCookingVfx(true);
            TryAdvanceTo(ChickenStockState.Cooking);
            return true;
        }

        public bool TryLiftBasket()
        {
            if (_isBusy) return false;

            if (_state == ChickenStockState.Cooking)
            {
                ShowError("Wait Until Cooking Is Complete");
                return false;
            }

            if (_state != ChickenStockState.StockReady)
            {
                if (_state < ChickenStockState.StockReady) ShowError("Wait Until Cooking Is Complete");
                else ShowError("Aromatics Basket Already Lifted");
                return false;
            }

            StartTrackedRoutine(MoveBasketRoutine(toRest: false, ChickenStockState.AromaticsRemoved));
            return true;
        }

        public void ResetTraining()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            // Edit Mode / 首次调用时 Awake 可能尚未执行
            if (_indicatorMpb == null || (wholeChicken != null && _chickenLoadWorldPos == Vector3.zero && chickenLoadTarget != null))
            {
                CacheTransforms();
            }

            _isBusy = false;
            _isCooking = false;
            _isStockReady = false;
            _faucetOpen = false;
            _waterProgress = 0f;
            _cookElapsed = 0f;
            _lastErrorMessage = string.Empty;
            _errorMessageTimer = 0f;

            SetFaucetVisual(false);
            SetCookingVfx(false);
            SetIndicator(false);
            ApplyWaterLevel(0f);

            if (aromaticsIngredientSet != null)
            {
                aromaticsIngredientSet.SetActive(false);
            }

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

            if (lidPivot != null)
            {
                lidPivot.localRotation = Quaternion.Euler(lidOpenLocalEuler);
            }

            SetState(ChickenStockState.Empty, force: true);
            OnTrainingReset?.Invoke();
        }

        private void CompleteCooking()
        {
            _isCooking = false;
            SetCookingVfx(false);
            SetIndicator(false);
            _isStockReady = true;
            SetState(ChickenStockState.StockReady);
            OnStockReady?.Invoke();
            onStockReadyUnity?.Invoke();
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

            TryAdvanceTo(ChickenStockState.ChickenLoaded);
            _isBusy = false;
            _activeRoutine = null;
        }

        private IEnumerator MoveBasketRoutine(bool toRest, ChickenStockState successState)
        {
            _isBusy = true;
            if (aromaticsBasketRoot != null)
            {
                Transform target = toRest ? basketRestAnchor : basketLiftTarget;
                if (target != null)
                {
                    // 使用 Anchor 世界坐标，自动适配设备场景均匀缩放
                    Vector3 start = aromaticsBasketRoot.position;
                    Quaternion startRot = aromaticsBasketRoot.rotation;
                    Vector3 end = target.position;
                    Quaternion endRot = target.rotation;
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
            }

            // DetachableHook 留在 PerforatedTray，不随篮移动
            TryAdvanceTo(successState);
            _isBusy = false;
            _activeRoutine = null;
        }

        private IEnumerator MoveLidRoutine(bool close, ChickenStockState successState = ChickenStockState.Empty, bool keepState = false)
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

            if (!keepState)
            {
                TryAdvanceTo(successState);
            }

            _isBusy = false;
            _activeRoutine = null;
        }

        private void TryAdvanceTo(ChickenStockState next)
        {
            // 严格顺序：仅允许前进到下一状态（或强制重置）
            if (next == _state) return;
            if ((int)next != (int)_state + 1)
            {
                return;
            }

            SetState(next);
        }

        private void SetState(ChickenStockState next, bool force = false)
        {
            if (!force && next == _state) return;
            _state = next;
            if (_state == ChickenStockState.StockReady || _state == ChickenStockState.AromaticsRemoved)
            {
                _isStockReady = true;
            }

            OnStateChanged?.Invoke(_state);
            onStateChangedUnity?.Invoke(_state);
        }

        private void StartTrackedRoutine(IEnumerator routine)
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }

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
                    // 无 staging 时：以装载点旁侧作为待装载位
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
                _surfaceRippleBaseY = _brothSurfaceBaseLocalPos.y;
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
            if (aromaticsIngredientSet != null)
            {
                aromaticsIngredientSet.SetActive(false);
            }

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

            if (lidPivot != null)
            {
                lidPivot.localRotation = Quaternion.Euler(lidOpenLocalEuler);
            }

            ApplyWaterLevel(0f);
            SetFaucetVisual(false);
            SetCookingVfx(false);
            SetIndicator(false);
        }

        private void ApplyWaterLevel(float progress01)
        {
            progress01 = Mathf.Clamp01(progress01);
            bool visible = progress01 > 0.01f;

            if (brothVolume != null)
            {
                if (brothVolume.gameObject.activeSelf != visible)
                {
                    brothVolume.gameObject.SetActive(visible);
                }

                float yScale = Mathf.Lerp(emptyVolumeScaleY, filledVolumeScaleY, progress01);
                float yPos = _brothVolumeBaseLocalPos.y - (filledVolumeScaleY - yScale) * 0.5f;
                brothVolume.localScale = new Vector3(_brothVolumeBaseLocalScale.x, yScale, _brothVolumeBaseLocalScale.z);
                brothVolume.localPosition = new Vector3(_brothVolumeBaseLocalPos.x, yPos, _brothVolumeBaseLocalPos.z);
            }

            if (brothSurface != null)
            {
                if (brothSurface.gameObject.activeSelf != visible)
                {
                    brothSurface.gameObject.SetActive(visible);
                }

                float y = Mathf.Lerp(emptySurfaceLocalY, filledSurfaceLocalY, progress01);
                _surfaceRippleBaseY = y;
                brothSurface.localPosition = new Vector3(_brothSurfaceBaseLocalPos.x, y, _brothSurfaceBaseLocalPos.z);
                brothSurface.localScale = new Vector3(
                    _brothSurfaceBaseLocalScale.x,
                    Mathf.Max(0.0001f, _brothSurfaceBaseLocalScale.y),
                    _brothSurfaceBaseLocalScale.z);
            }
        }

        private void ApplySurfaceRipple(bool enabled)
        {
            if (brothSurface == null || _waterProgress < 0.5f) return;
            float y = _surfaceRippleBaseY;
            if (enabled)
            {
                y += Mathf.Sin(Time.time * surfaceRippleSpeed) * surfaceRippleAmplitude;
            }

            Vector3 p = brothSurface.localPosition;
            brothSurface.localPosition = new Vector3(p.x, y, p.z);
        }

        private void SetFaucetVisual(bool active)
        {
            if (waterStreamVisual != null)
            {
                waterStreamVisual.SetActive(active);
            }

            if (waterStreamParticles != null)
            {
                if (active) waterStreamParticles.Play();
                else waterStreamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void SetCookingVfx(bool active)
        {
            if (steamParticles != null)
            {
                if (active) steamParticles.Play();
                else steamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (bubbleParticles != null)
            {
                if (active) bubbleParticles.Play();
                else bubbleParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void SetIndicator(bool on)
        {
            if (indicatorLightRenderer == null) return;
            if (_indicatorMpb == null) _indicatorMpb = new MaterialPropertyBlock();
            indicatorLightRenderer.GetPropertyBlock(_indicatorMpb);
            Color c = on ? indicatorOnColor : indicatorOffColor;
            _indicatorMpb.SetColor(ColorId, c);
            _indicatorMpb.SetColor(ColorIdLegacy, c);
            indicatorLightRenderer.SetPropertyBlock(_indicatorMpb);
        }
    }
}
