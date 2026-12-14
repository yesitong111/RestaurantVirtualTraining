using System;
using System.Collections;
using UnityEngine;

namespace RestaurantVirtualTraining.Interaction
{
    /// <summary>
    /// 可选的网篮交互代理接口（用于由 NoodleBasketCookingController 等上层流程接管单只网篮的交互提示与行为，
    /// 避免同一 E 键同时触发多个 IInteractable 组件）。
    /// </summary>
    public interface IBasketInteractionHandler
    {
        string GetCustomPrompt();
        bool CanCustomInteract();
        void HandleCustomInteract();
    }

    /// <summary>
    /// 单个米线网篮的独立升降交互组件。
    /// 仅平移网篮自身根节点（沿 Unity 世界 Y 轴等效本地方向升降 0.160m），不修改设备主体、Anchor 或轴向补偿旋转。
    /// </summary>
    public class NoodleBasketInteractable : MonoBehaviour, IInteractable
    {
        public enum BasketState
        {
            Lowered,
            MovingUp,
            Raised,
            MovingDown
        }

        [Header("Identity")]
        [Tooltip("网篮唯一标识（例如 NoodleBasket_01）")]
        [SerializeField] private string basketId = "NoodleBasket_01";

        [Tooltip("HUD 显示名称（例如 Noodle Basket 01）")]
        [SerializeField] private string displayName = "Noodle Basket 01";

        [Header("Lift Animation Settings")]
        [Tooltip("网篮上升距离 (m)")]
        [SerializeField] private float liftDistance = 0.160f;

        [Tooltip("升降动画持续时间 (s)")]
        [SerializeField] private float moveDuration = 0.55f;

        [Tooltip("平滑缓动曲线")]
        [SerializeField] private AnimationCurve easeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Focus Highlight")]
        [Tooltip("模型轮廓高光叠加 Renderer（使用 InteractionRimHighlight Shader）")]
        [SerializeField] private Renderer highlightRenderer;

        [Tooltip("高亮最大强度")]
        [SerializeField] private float highlightMaxIntensity = 0.95f;

        [Tooltip("高亮呼吸脉冲幅度")]
        [SerializeField] private float pulseAmplitude = 0.18f;

        [Tooltip("高亮呼吸速度")]
        [SerializeField] private float pulseSpeed = 3.2f;

        [Tooltip("高亮平滑淡入淡出速度")]
        [SerializeField] private float fadeSpeed = 10.0f;

        private static readonly int HighlightIntensityId = Shader.PropertyToID("_HighlightIntensity");

        private BasketState _state = BasketState.Lowered;
        private Vector3 _initialLocalPosition;
        private Vector3 _raisedLocalPosition;
        private Coroutine _moveCoroutine;

        private bool _isFocused;
        private float _currentHighlight;
        private MaterialPropertyBlock _mpb;
        private IBasketInteractionHandler _customHandler;
        private float _successPulseUntil;

        /// <summary>当前网篮状态。</summary>
        public BasketState CurrentState => _state;

        /// <summary>网篮唯一标识。</summary>
        public string BasketId => basketId;

        /// <summary>记录的初始本地位置。</summary>
        public Vector3 InitialLocalPosition => _initialLocalPosition;

        /// <summary>网篮状态变化事件（Lowered / MovingUp / Raised / MovingDown）。</summary>
        public event Action<BasketState> OnStateChanged;

        /// <summary>注册或清除自定义交互代理（仅对绑定了煮制流程的网篮启用，其余网篮保持默认行为）。</summary>
        public void SetInteractionHandler(IBasketInteractionHandler handler)
        {
            _customHandler = handler;
        }

        private void Awake()
        {
            CachePositions();
            _mpb = new MaterialPropertyBlock();

            if (highlightRenderer != null)
            {
                ApplyHighlightIntensity(0f);
                highlightRenderer.enabled = false;
            }
        }

        private void Update()
        {
            if (highlightRenderer == null) return;

            bool successPulse = Time.unscaledTime < _successPulseUntil;
            bool shouldHighlight = successPulse || (_isFocused && CanInteract());
            float target = 0f;
            if (shouldHighlight)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmplitude;
                float max = successPulse ? Mathf.Min(1f, highlightMaxIntensity + 0.2f) : highlightMaxIntensity;
                target = max * pulse;
            }

            _currentHighlight = Mathf.MoveTowards(_currentHighlight, target, Time.deltaTime * fadeSpeed);

            if (_currentHighlight > 0.001f)
            {
                if (!highlightRenderer.enabled) highlightRenderer.enabled = true;
                ApplyHighlightIntensity(_currentHighlight);
            }
            else if (highlightRenderer.enabled)
            {
                ApplyHighlightIntensity(0f);
                highlightRenderer.enabled = false;
            }
        }

        private void ApplyHighlightIntensity(float intensity)
        {
            highlightRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(HighlightIntensityId, intensity);
            highlightRenderer.SetPropertyBlock(_mpb);
        }

        private void CachePositions()
        {
            _initialLocalPosition = transform.localPosition;

            Vector3 localUp = transform.parent != null
                ? transform.parent.InverseTransformDirection(Vector3.up).normalized
                : Vector3.up;

            _raisedLocalPosition = _initialLocalPosition + localUp * liftDistance;
        }

        public string GetTargetName()
        {
            return displayName;
        }

        public string GetInteractionPrompt()
        {
            if (_customHandler != null)
            {
                return _customHandler.GetCustomPrompt();
            }

            switch (_state)
            {
                case BasketState.Lowered:
                    return "[E] Lift Basket";
                case BasketState.Raised:
                    return "[E] Lower Basket";
                default:
                    return string.Empty;
            }
        }

        public bool CanInteract()
        {
            if (_customHandler != null)
            {
                return _customHandler.CanCustomInteract();
            }

            return IsStationary();
        }

        public bool IsStationary()
        {
            return _state == BasketState.Lowered || _state == BasketState.Raised;
        }

        public void Interact()
        {
            if (_customHandler != null)
            {
                if (_customHandler.CanCustomInteract())
                {
                    _customHandler.HandleCustomInteract();
                }
                return;
            }

            RequestLiftOrLower();
        }

        /// <summary>执行一次标准网篮升降动画（供默认交互或上层煮制流程复用，确保单一 Transform 控制源）。</summary>
        public void RequestLiftOrLower()
        {
            if (!IsStationary()) return;

            if (_state == BasketState.Lowered)
            {
                StartMove(BasketState.MovingUp, BasketState.Raised, _initialLocalPosition, _raisedLocalPosition);
            }
            else if (_state == BasketState.Raised)
            {
                StartMove(BasketState.MovingDown, BasketState.Lowered, _raisedLocalPosition, _initialLocalPosition);
            }
        }

        public void OnFocusEnter()
        {
            _isFocused = true;
        }

        public void OnFocusExit()
        {
            _isFocused = false;
        }

        /// <summary>
        /// P3 手感：状态机成功事件触发的短时高光脉冲（不改升降逻辑、不碰 timeScale）。
        /// </summary>
        public void PlaySuccessPulse(float durationSeconds = 0.8f)
        {
            _successPulseUntil = Time.unscaledTime + Mathf.Max(0.1f, durationSeconds);
        }

        private void StartMove(BasketState movingState, BasketState endState, Vector3 fromPos, Vector3 toPos)
        {
            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
            }

            _moveCoroutine = StartCoroutine(MoveRoutine(movingState, endState, fromPos, toPos));
        }

        private IEnumerator MoveRoutine(BasketState movingState, BasketState endState, Vector3 fromPos, Vector3 toPos)
        {
            SetState(movingState);
            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, moveDuration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eval = easeCurve != null ? easeCurve.Evaluate(t) : t;
                transform.localPosition = Vector3.LerpUnclamped(fromPos, toPos, eval);
                yield return null;
            }

            transform.localPosition = toPos;
            _moveCoroutine = null;
            SetState(endState);
        }

        private void SetState(BasketState newState)
        {
            if (_state == newState) return;
            _state = newState;
            OnStateChanged?.Invoke(_state);
        }
    }
}
