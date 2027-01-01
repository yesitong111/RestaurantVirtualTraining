using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 米线汤底调制 V1 流程总控：订单 → 舀汤 → 料包 → 配菜 → 肉类 → 加热 → BrothReady。
    /// </summary>
    public class BrothPreparationController : MonoBehaviour
    {
        [Header("Orders")]
        [SerializeField] private BrothOrderDefinition[] availableOrders;
        [SerializeField] private int startingOrderIndex;
        [SerializeField] private bool cycleOrderOnReset = true;

        [Header("Stock Gate")]
        [Tooltip("开发/单模块演示：跳过真实鸡汤 V2，假定鸡汤已就绪。生产与联调请关闭，改读 stockController.IsStockReady。")]
        [SerializeField] private bool debugStartWithStockReady = false;
        [SerializeField] private ChickenStock.ChickenStockPreparationControllerV2 stockController;

        [Header("Timing")]
        [SerializeField] private float heatDurationSeconds = 7f;
        [SerializeField] private float errorMessageDuration = 2.4f;

        [Header("Visuals")]
        [SerializeField] private BrothPotVisualController potVisual;

        [Header("Tomato Dicing")]
        [Tooltip("若绑定，则加入公共配菜前必须先完成番茄切配并放入配菜容器。")]
        [SerializeField] private TomatoDicingController tomatoDicing;
        [SerializeField] private bool requireTomatoDicedForToppings = true;

        [Header("Events")]
        [SerializeField] private UnityEvent<BrothPreparationState> onStateChangedUnity;
        [SerializeField] private UnityEvent onBrothReadyUnity;

        private BrothPreparationState _state = BrothPreparationState.OrderShown;
        private BrothOrderDefinition _activeOrder;
        private int _orderIndex;
        private bool _isBusy;
        private bool _ladleHeld;
        private bool _ladleHasStock;
        private float _heatElapsed;
        private float _heatProgress;
        private string _lastError = string.Empty;
        private float _errorTimer;
        private float _sessionStartTime;
        private Coroutine _heatRoutine;
        private readonly BrothPreparationScore _score = new BrothPreparationScore();

        public BrothPreparationState State => _state;
        public BrothOrderDefinition ActiveOrder => _activeOrder;
        public BrothPreparationScore Score => _score;
        public bool IsBusy => _isBusy;
        public bool IsLadleHeld => _ladleHeld;
        public bool LadleHasStock => _ladleHasStock;
        public bool IsStockReady => debugStartWithStockReady || (stockController != null && stockController.IsStockReady);
        public bool DebugStartWithStockReady => debugStartWithStockReady;
        public ChickenStock.ChickenStockPreparationControllerV2 StockController => stockController;
        public float HeatProgress => _heatProgress;
        public float HeatDurationSeconds => heatDurationSeconds;
        public string LastErrorMessage => _lastError;
        public bool HasActiveError => _errorTimer > 0f && !string.IsNullOrEmpty(_lastError);
        public BrothPotVisualController PotVisual => potVisual;
        public TomatoDicingController TomatoDicing => tomatoDicing;
        public bool RequireTomatoDicedForToppings => requireTomatoDicedForToppings;
        public bool IsTomatoReadyForToppings =>
            tomatoDicing == null || !requireTomatoDicedForToppings || tomatoDicing.IsReadyForToppings;

        public event Action<BrothPreparationState> OnStateChanged;
        public event Action OnBrothReady;
        public event Action OnTrainingReset;
        public event Action<float> OnHeatProgressChanged;
        public event Action OnOrderChanged;

        private void Awake()
        {
            if (stockController == null)
                stockController = FindAnyObjectByType<ChickenStock.ChickenStockPreparationControllerV2>();
            if (potVisual == null)
                potVisual = FindAnyObjectByType<BrothPotVisualController>();
            if (tomatoDicing == null)
                tomatoDicing = FindAnyObjectByType<TomatoDicingController>();

            _orderIndex = Mathf.Clamp(startingOrderIndex, 0, Mathf.Max(0, (availableOrders?.Length ?? 1) - 1));
            ResetTraining(keepOrderIndex: true);
        }

        private void Update()
        {
            if (_errorTimer > 0f)
            {
                _errorTimer -= Time.deltaTime;
                if (_errorTimer <= 0f) _lastError = string.Empty;
            }

            if (_state != BrothPreparationState.BrothReady && _state != BrothPreparationState.OrderShown)
                _score.elapsedSeconds = Mathf.Max(0f, Time.time - _sessionStartTime);
        }

        public void Configure(
            BrothOrderDefinition[] orders,
            BrothPotVisualController visual,
            ChickenStock.ChickenStockPreparationControllerV2 stock,
            bool debugStockReady)
        {
            availableOrders = orders;
            potVisual = visual;
            stockController = stock;
            debugStartWithStockReady = debugStockReady;
        }

        public void SetDebugStartWithStockReady(bool enabled)
        {
            debugStartWithStockReady = enabled;
        }

        public void SetStockController(ChickenStock.ChickenStockPreparationControllerV2 stock)
        {
            stockController = stock;
        }

        public void SetAvailableOrders(BrothOrderDefinition[] orders)
        {
            availableOrders = orders;
        }

        public void SetTomatoDicing(TomatoDicingController dicing, bool requireReady = true)
        {
            tomatoDicing = dicing;
            requireTomatoDicedForToppings = requireReady;
            tomatoDicing?.BindBrothController(this);
        }

        public void SetRequireTomatoDicedForToppings(bool require)
        {
            requireTomatoDicedForToppings = require;
        }

        public bool TrySelectOrderIndex(int index)
        {
            if (availableOrders == null || availableOrders.Length == 0) return false;
            if (index < 0 || index >= availableOrders.Length) return false;
            _orderIndex = index;
            ResetTraining(keepOrderIndex: true);
            return true;
        }

        public string TicketHint { get; set; }

        public string GetStepHintText()=>GetStepHintText(true);

        internal string GetStepHintText(bool includeError)
        {
            if (TicketHint != null) return TicketHint;
            if (includeError && HasActiveError) return _lastError;
            if (_activeOrder == null) return "未配置订单";

            switch (_state)
            {
                case BrothPreparationState.OrderShown:
                case BrothPreparationState.AwaitLadlePickup:
                    return $"订单：{_activeOrder.DisplayName}。拿起长柄汤勺。";
                case BrothPreparationState.AwaitStockScoop:
                    if (stockController && stockController.IsLidClosed && !debugStartWithStockReady) return "先开锅盖，再舀一勺鸡汤。";
                    return IsStockReady ? "对准鸡汤设备舀取鸡汤。" : "鸡汤尚未熬制完成，无法舀取。";
                case BrothPreparationState.AwaitStockPour:
                    return "将鸡汤倒入汤底锅。";
                case BrothPreparationState.AwaitSeasoning:
                    return _isBusy ? "正在撕包、倒入锅中…" : $"从电磁炉中层小料格取{_activeOrder.FlavorLabel}料包。";
                case BrothPreparationState.AwaitSharedToppings:
                    if (tomatoDicing != null && requireTomatoDicedForToppings && !tomatoDicing.IsReadyForToppings)
                        return "配菜前先完成番茄切配：" + tomatoDicing.GetStepHint();
                    return "加入公共配菜（青菜、番茄两片、腐竹、鹌鹑蛋、木耳丝）。";
                case BrothPreparationState.AwaitMeat:
                    return $"选择{_activeOrder.MeatLabel}。";
                case BrothPreparationState.AwaitHeatStart:
                    return "启动左侧电磁炉加热。";
                case BrothPreparationState.Heating:
                    return $"汤底加热中：{Mathf.RoundToInt(_heatProgress * 100f)}%";
                case BrothPreparationState.BrothReady:
                    if (potVisual && potVisual.transfer)
                    {
                        if (potVisual.transfer.Pouring) return "正在将汤底和配菜浇入碗中";
                        if (!potVisual.transfer.Finished) return "左炉汤底已好，熟米线入碗后对准碗按 E 浇汤";
                    }
                    return $"汤底调制完成：{_activeOrder.DisplayName}";
                default:
                    return string.Empty;
            }
        }

        public event Action<string> OperationRejected;

        public void ShowError(string message)
        {
            OperationRejected?.Invoke(message);
            _lastError = message;
            _errorTimer = errorMessageDuration;
            _score.RecordError(message);
        }

        public bool TryPickupLadle()
        {
            if (TicketHint != null) return false;
            if (_isBusy) return false;
            if (_state != BrothPreparationState.OrderShown && _state != BrothPreparationState.AwaitLadlePickup)
            {
                if (_ladleHeld)
                {
                    ShowError("汤勺已拿在手上");
                    return false;
                }

                ShowError("当前步骤不能拿起汤勺");
                return false;
            }

            _ladleHeld = true;
            SetState(BrothPreparationState.AwaitStockScoop);
            return true;
        }

        public bool TryScoopStock()
        {
            if (_isBusy) return false;
            if (!_ladleHeld)
            {
                ShowError("请先拿起汤勺");
                return false;
            }

            if (_ladleHasStock)
            {
                ShowError("汤勺中已有鸡汤");
                return false;
            }

            if (_state != BrothPreparationState.AwaitStockScoop)
            {
                ShowError("当前不能舀取鸡汤");
                return false;
            }

            if (!IsStockReady)
            {
                ShowError("鸡汤尚未熬制完成，无法舀取");
                return false;
            }

            if (stockController && !debugStartWithStockReady && stockController.IsLidClosed)
            {
                ShowError("请打开鸡汤机锅盖再舀汤");
                return false;
            }
            _ladleHasStock = true;
            _score.scoopedStock = true;
            SetState(BrothPreparationState.AwaitStockPour);
            return true;
        }

        public bool TryPourStock()
        {
            if (_isBusy) return false;
            if (!_ladleHeld || !_ladleHasStock)
            {
                ShowError("汤勺中没有鸡汤");
                return false;
            }

            if (_state != BrothPreparationState.AwaitStockPour)
            {
                ShowError("当前不能倒入鸡汤");
                return false;
            }

            _ladleHasStock = false;
            _score.pouredStock = true;
            potVisual?.ShowBaseStock();
            SetState(BrothPreparationState.AwaitSeasoning);
            return true;
        }

        // 取包前核对配方，动作期间锁定同一口锅，重置由 OnTrainingReset 中止动画。
        internal bool BeginPacket(BrothFlavorType flavor)
        {
            if (_isBusy || _state != BrothPreparationState.AwaitSeasoning || !_activeOrder) return false;
            if (_activeOrder.RequiredFlavor != flavor) return TrySelectSeasoning(flavor);
            _isBusy = true;
            return true;
        }

        internal void FinishPacket(BrothFlavorType flavor)
        {
            _isBusy = false;
            TrySelectSeasoning(flavor);
        }

        public bool TrySelectSeasoning(BrothFlavorType flavor)
        {
            if (_isBusy) return false;
            if (_state != BrothPreparationState.AwaitSeasoning)
            {
                ShowError("当前不能选择调味料包");
                return false;
            }

            if (_activeOrder == null) return false;
            if (flavor != _activeOrder.RequiredFlavor)
            {
                ShowError($"口味不符：订单需要{_activeOrder.FlavorLabel}料包");
                return false;
            }

            _score.choseCorrectSeasoning = true;
            potVisual?.ApplySeasoning(flavor);
            SetState(BrothPreparationState.AwaitSharedToppings);
            return true;
        }

        public bool TryAddSharedToppings()
        {
            if (_isBusy) return false;
            if (_state != BrothPreparationState.AwaitSharedToppings)
            {
                ShowError("当前不能加入公共配菜");
                return false;
            }

            if (tomatoDicing != null && requireTomatoDicedForToppings && !tomatoDicing.IsReadyForToppings)
            {
                ShowError("请先完成番茄切配并放入配菜容器");
                return false;
            }

            _score.dicedTomatoReady = tomatoDicing == null || tomatoDicing.IsReadyForToppings;
            _score.addedSharedToppings = true;
            potVisual?.ShowSharedToppings();
            SetState(BrothPreparationState.AwaitMeat);
            return true;
        }

        public bool TrySelectMeat(BrothMeatType meat)
        {
            if (_isBusy) return false;
            if (_state != BrothPreparationState.AwaitMeat)
            {
                ShowError("当前不能选择肉类");
                return false;
            }

            if (_activeOrder == null) return false;
            if (meat != _activeOrder.RequiredMeat)
            {
                ShowError($"肉类不符：订单需要{_activeOrder.MeatLabel}");
                return false;
            }

            _score.choseCorrectMeat = true;
            potVisual?.ShowMeat(meat);
            SetState(BrothPreparationState.AwaitHeatStart);
            return true;
        }

        public bool TryStartHeating()
        {
            if (_isBusy) return false;
            if (_state != BrothPreparationState.AwaitHeatStart)
            {
                if (_state < BrothPreparationState.AwaitHeatStart)
                {
                    ShowError("请先完成鸡汤、料包、配菜与肉类后再加热");
                    return false;
                }

                if (_state == BrothPreparationState.Heating)
                {
                    ShowError("正在加热中");
                    return false;
                }

                if (_state == BrothPreparationState.BrothReady)
                {
                    ShowError("汤底已完成");
                    return false;
                }

                ShowError("当前不能启动加热");
                return false;
            }

            _score.startedHeatInOrder = true;
            if (_heatRoutine != null) StopCoroutine(_heatRoutine);
            _heatRoutine = StartCoroutine(HeatRoutine());
            return true;
        }

        public void ResetTraining(bool keepOrderIndex = false)
        {
            if (_heatRoutine != null)
            {
                StopCoroutine(_heatRoutine);
                _heatRoutine = null;
            }

            _isBusy = false;
            _ladleHeld = false;
            _ladleHasStock = false;
            _heatElapsed = 0f;
            _heatProgress = 0f;
            _lastError = string.Empty;
            _errorTimer = 0f;

            if (!keepOrderIndex && cycleOrderOnReset && availableOrders != null && availableOrders.Length > 0)
                _orderIndex = (_orderIndex + 1) % availableOrders.Length;

            _activeOrder = (availableOrders != null && availableOrders.Length > 0)
                ? availableOrders[Mathf.Clamp(_orderIndex, 0, availableOrders.Length - 1)]
                : null;

            _score.Reset(_activeOrder);
            _sessionStartTime = Time.time;
            potVisual?.ResetVisuals();
            SetState(BrothPreparationState.AwaitLadlePickup, force: true);
            // Keep OrderShown semantics for UI: we land on AwaitLadlePickup after order is visible.
            OnOrderChanged?.Invoke();
            OnTrainingReset?.Invoke();
            OnHeatProgressChanged?.Invoke(0f);
        }

        private IEnumerator HeatRoutine()
        {
            _isBusy = true;
            _heatElapsed = 0f;
            _heatProgress = 0f;
            SetState(BrothPreparationState.Heating);
            potVisual?.BeginHeating();
            _isBusy = false;

            float duration = Mathf.Max(0.5f, heatDurationSeconds);
            while (_heatElapsed < duration)
            {
                _heatElapsed += Time.deltaTime;
                _heatProgress = Mathf.Clamp01(_heatElapsed / duration);
                OnHeatProgressChanged?.Invoke(_heatProgress);
                potVisual?.SetHeatingProgress(_heatProgress);
                yield return null;
            }

            _heatProgress = 1f;
            OnHeatProgressChanged?.Invoke(1f);
            potVisual?.CompleteHeating(_activeOrder != null ? _activeOrder.RequiredFlavor : BrothFlavorType.Original);
            _score.completed = true;
            _score.elapsedSeconds = Mathf.Max(0f, Time.time - _sessionStartTime);
            SetState(BrothPreparationState.BrothReady);
            OnBrothReady?.Invoke();
            onBrothReadyUnity?.Invoke();
            _heatRoutine = null;
        }

        private void SetState(BrothPreparationState next, bool force = false)
        {
            if (!force && _state == next) return;
            _state = next;
            OnStateChanged?.Invoke(_state);
            onStateChangedUnity?.Invoke(_state);
        }
    }
}
