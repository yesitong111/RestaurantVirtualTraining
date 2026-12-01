using System;
using UnityEngine;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Environment.Water;

namespace RestaurantVirtualTraining.Training.Noodles
{
    /// <summary>
    /// 控制单只米线网篮（NoodleBasket_01）的完整煮制闭环：
    /// Empty -> 装入浸泡米线 (Soaked) -> 水满后降下网篮 -> 煮制计时 (Cooking) -> 切换熟米线 (Cooked) -> 提起网篮。
    /// 通过 IBasketInteractionHandler 委托接入 NoodleBasketInteractable，避免 E 键冲突与重复位移控制。
    /// </summary>
    public class NoodleBasketCookingController : MonoBehaviour, IBasketInteractionHandler
    {
        public enum NoodleCookState
        {
            Empty,
            Soaked,
            Cooking,
            Cooked
        }

        [Header("References")]
        [SerializeField] private NoodleBasketInteractable basketInteractable;
        [SerializeField] private WaterFillController waterFillController;
        [SerializeField] private GameObject soakedNoodleVisual;
        [SerializeField] private GameObject cookedNoodleVisual;

        [Header("Cooking Settings")]
        [Tooltip("米线煮制时间 (秒，演示默认 4 秒，可在 Inspector 调整)")]
        [SerializeField] private float cookDuration = 4f;

        private NoodleCookState _cookState = NoodleCookState.Empty;
        private float _cookElapsed;
        private bool _completedEventFired;

        public NoodleCookState CookState => _cookState;
        public float CookDuration => cookDuration;
        public float CookElapsed => _cookElapsed;
        public float CookRemaining => Mathf.Max(0f, cookDuration - _cookElapsed);
        public NoodleBasketInteractable Basket => basketInteractable;

        public event Action<NoodleCookState> OnCookStateChanged;
        public event Action OnCookingCompleted;

        private void Awake()
        {
            if (basketInteractable == null)
            {
                basketInteractable = GetComponent<NoodleBasketInteractable>();
            }

            if (waterFillController == null)
            {
                waterFillController = FindAnyObjectByType<WaterFillController>();
            }

            // 初始两个米线模型均隐藏
            SetNoodleVisuals(showSoaked: false, showCooked: false);
            _cookState = NoodleCookState.Empty;
            _cookElapsed = 0f;
            _completedEventFired = false;
        }

        private void OnEnable()
        {
            if (basketInteractable != null)
            {
                basketInteractable.SetInteractionHandler(this);
                basketInteractable.OnStateChanged += HandleBasketStateChanged;
            }
        }

        private void OnDisable()
        {
            if (basketInteractable != null)
            {
                basketInteractable.OnStateChanged -= HandleBasketStateChanged;
                basketInteractable.SetInteractionHandler(null);
            }
        }

        private void Update()
        {
            if (_cookState != NoodleCookState.Cooking) return;

            // 仅在热水仍处于 Ready 且网篮处于 Lowered 时推进计时
            if (!IsWaterReady() || basketInteractable == null ||
                basketInteractable.CurrentState != NoodleBasketInteractable.BasketState.Lowered)
            {
                return;
            }

            _cookElapsed += Time.deltaTime;
            if (_cookElapsed >= cookDuration)
            {
                _cookElapsed = cookDuration;
                CompleteCooking();
            }
        }

        private void HandleBasketStateChanged(NoodleBasketInteractable.BasketState newState)
        {
            // 网篮完全降下进入水中，且热水已就绪、米线为 Soaked 状态 -> 自动开始煮制计时
            if (newState == NoodleBasketInteractable.BasketState.Lowered &&
                _cookState == NoodleCookState.Soaked &&
                IsWaterReady())
            {
                StartCooking();
            }
        }

        public bool IsWaterReady()
        {
            return waterFillController != null &&
                   waterFillController.CurrentState == WaterFillController.WaterState.Ready;
        }

        private void StartCooking()
        {
            if (_cookState == NoodleCookState.Cooking || _cookState == NoodleCookState.Cooked) return;

            _cookElapsed = 0f;
            _completedEventFired = false;
            SetCookState(NoodleCookState.Cooking);
        }

        private void CompleteCooking()
        {
            if (_completedEventFired) return;
            _completedEventFired = true;

            // 切换为煮熟米线（位于同一 NoodleContentAnchor，无跳动）
            SetNoodleVisuals(showSoaked: false, showCooked: true);
            SetCookState(NoodleCookState.Cooked);
            OnCookingCompleted?.Invoke();
        }

        private void SetNoodleVisuals(bool showSoaked, bool showCooked)
        {
            if (soakedNoodleVisual != null) soakedNoodleVisual.SetActive(showSoaked);
            if (cookedNoodleVisual != null) cookedNoodleVisual.SetActive(showCooked);
        }

        private void SetCookState(NoodleCookState newState)
        {
            if (_cookState == newState) return;
            _cookState = newState;
            OnCookStateChanged?.Invoke(_cookState);
        }

        // ================= IBasketInteractionHandler =================

        public string GetCustomPrompt()
        {
            if (basketInteractable == null || !basketInteractable.IsStationary())
            {
                return string.Empty;
            }

            var bState = basketInteractable.CurrentState;

            switch (_cookState)
            {
                case NoodleCookState.Empty:
                    return bState == NoodleBasketInteractable.BasketState.Lowered
                        ? "[E] Lift Basket"
                        : "[E] Load Soaked Noodles";

                case NoodleCookState.Soaked:
                    if (bState == NoodleBasketInteractable.BasketState.Raised)
                    {
                        return IsWaterReady()
                            ? "[E] Lower Basket to Cook"
                            : "Fill Hot Water First (Use Faucet)";
                    }
                    return IsWaterReady() ? "Starting Cook..." : "Fill Hot Water First (Use Faucet)";

                case NoodleCookState.Cooking:
                    int sec = Mathf.FloorToInt(_cookElapsed);
                    int total = Mathf.RoundToInt(cookDuration);
                    return $"Cooking Noodles  {sec} / {total}s";

                case NoodleCookState.Cooked:
                    return bState == NoodleBasketInteractable.BasketState.Lowered
                        ? "[E] Lift Basket (Cooked!)"
                        : "Noodles Cooked (Ready)";

                default:
                    return string.Empty;
            }
        }

        public bool CanCustomInteract()
        {
            if (basketInteractable == null || !basketInteractable.IsStationary())
            {
                return false;
            }

            // 煮制中允许 HUD 显示倒计时，但不执行提前提起；未满水时同样允许 HUD 显示“请先补水”提示
            return true;
        }

        public void HandleCustomInteract()
        {
            if (basketInteractable == null || !basketInteractable.IsStationary()) return;

            var bState = basketInteractable.CurrentState;

            switch (_cookState)
            {
                case NoodleCookState.Empty:
                    if (bState == NoodleBasketInteractable.BasketState.Lowered)
                    {
                        basketInteractable.RequestLiftOrLower();
                    }
                    else if (bState == NoodleBasketInteractable.BasketState.Raised)
                    {
                        // 第一步：装入浸泡米线
                        SetNoodleVisuals(showSoaked: true, showCooked: false);
                        SetCookState(NoodleCookState.Soaked);
                    }
                    break;

                case NoodleCookState.Soaked:
                    // 第二步：仅在热水 Ready 时允许降下网篮
                    if (bState == NoodleBasketInteractable.BasketState.Raised && IsWaterReady())
                    {
                        basketInteractable.RequestLiftOrLower();
                    }
                    break;

                case NoodleCookState.Cooking:
                    // 煮制中阻止提前提起网篮，避免未煮熟误判
                    break;

                case NoodleCookState.Cooked:
                    // 第五步：煮熟后提起网篮（熟米线跟随移动）
                    if (bState == NoodleBasketInteractable.BasketState.Lowered)
                    {
                        basketInteractable.RequestLiftOrLower();
                    }
                    break;
            }
        }
    }
}
