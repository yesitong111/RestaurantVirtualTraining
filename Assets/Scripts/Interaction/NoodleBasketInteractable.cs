using System.Collections;
using UnityEngine;

namespace RestaurantVirtualTraining.Interaction
{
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
        [Tooltip("手柄交互点高亮提示物体（视线聚焦时显示）")]
        [SerializeField] private GameObject focusIndicator;

        [Tooltip("高亮提示轻微呼吸脉冲幅度")]
        [SerializeField] private float pulseAmplitude = 0.12f;

        [Tooltip("高亮提示呼吸速度")]
        [SerializeField] private float pulseSpeed = 4.0f;

        private BasketState _state = BasketState.Lowered;
        private Vector3 _initialLocalPosition;
        private Vector3 _raisedLocalPosition;
        private Coroutine _moveCoroutine;
        private bool _isFocused;
        private Vector3 _indicatorBaseScale = Vector3.one;

        /// <summary>当前网篮状态。</summary>
        public BasketState CurrentState => _state;

        /// <summary>网篮唯一标识。</summary>
        public string BasketId => basketId;

        /// <summary>记录的初始本地位置。</summary>
        public Vector3 InitialLocalPosition => _initialLocalPosition;

        private void Awake()
        {
            CachePositions();
            if (focusIndicator != null)
            {
                _indicatorBaseScale = focusIndicator.transform.localScale;
                focusIndicator.SetActive(false);
            }
        }

        private void Update()
        {
            if (focusIndicator == null) return;

            bool shouldShow = _isFocused && CanInteract();
            if (focusIndicator.activeSelf != shouldShow)
            {
                focusIndicator.SetActive(shouldShow);
                if (!shouldShow)
                {
                    focusIndicator.transform.localScale = _indicatorBaseScale;
                }
            }

            if (shouldShow)
            {
                float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmplitude;
                focusIndicator.transform.localScale = _indicatorBaseScale * pulse;
            }
        }

        public void OnFocusEnter()
        {
            _isFocused = true;
        }

        public void OnFocusExit()
        {
            _isFocused = false;
            if (focusIndicator != null)
            {
                focusIndicator.SetActive(false);
                focusIndicator.transform.localScale = _indicatorBaseScale;
            }
        }

        private void CachePositions()
        {
            _initialLocalPosition = transform.localPosition;

            // 将 Unity 世界向上方向 (0, 1, 0) 精确映射到当前父级（BasketAnchor）的本地方向，
            // 确保网篮严格沿 Unity 世界 +Y 轴竖直升降，不受父级 FBX 轴向补偿旋转影响。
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
            return _state == BasketState.Lowered || _state == BasketState.Raised;
        }

        public void Interact()
        {
            if (!CanInteract()) return;

            if (_state == BasketState.Lowered)
            {
                StartMove(BasketState.MovingUp, BasketState.Raised, _initialLocalPosition, _raisedLocalPosition);
            }
            else if (_state == BasketState.Raised)
            {
                StartMove(BasketState.MovingDown, BasketState.Lowered, _raisedLocalPosition, _initialLocalPosition);
            }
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
            _state = movingState;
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
            _state = endState;
            _moveCoroutine = null;
        }
    }
}
