using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 熬汤+加料产品面板：复用 TrainingUI_Canvas / StepGuidePanel 区域，UGUI+TMP，不另开 Canvas。
    /// 显示鸡汤工位与汤底工位步骤轨、当前动作与进度。
    /// </summary>
    public class BrothStockProductPanelUI : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationControllerV2 stock;
        [SerializeField] private BrothPreparationController broth;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text stationText;
        [SerializeField] private TMP_Text stepText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Image[] stepDots;
        [SerializeField] private Color dotIdle = new Color(0.35f, 0.38f, 0.42f, 0.85f);
        [SerializeField] private Color dotActive = new Color(0.95f, 0.72f, 0.28f, 1f);
        [SerializeField] private Color dotDone = new Color(0.35f, 0.72f, 0.42f, 1f);

        private static readonly string[] StockLabels =
        {
            "空锅", "装鸡", "香料", "入篮", "注水", "通电", "文火", "熬制", "出汤"
        };

        private static readonly string[] BrothLabels =
        {
            "接单", "取勺", "舀汤", "倒入", "料包", "配菜", "主料", "加热", "完成"
        };

        public void Configure(
            ChickenStockPreparationControllerV2 stockCtrl,
            BrothPreparationController brothCtrl,
            TMP_Text title,
            TMP_Text station,
            TMP_Text step,
            TMP_Text detail,
            TMP_Text progressLabel,
            Slider slider,
            Image[] dots)
        {
            stock = stockCtrl;
            broth = brothCtrl;
            titleText = title;
            stationText = station;
            stepText = step;
            detailText = detail;
            progressText = progressLabel;
            progressSlider = slider;
            stepDots = dots;
        }

        private void OnEnable()
        {
            if (stock == null) stock = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (broth == null) broth = FindAnyObjectByType<BrothPreparationController>();
            if (stock != null)
            {
                stock.OnStateChanged += OnStockState;
                stock.OnCookingProgressChanged += OnStockProgress;
                stock.OnTrainingReset += Refresh;
            }
            if (broth != null)
            {
                broth.OnStateChanged += OnBrothState;
                broth.OnHeatProgressChanged += OnBrothProgress;
                broth.OnOrderChanged += Refresh;
                broth.OnTrainingReset += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (stock != null)
            {
                stock.OnStateChanged -= OnStockState;
                stock.OnCookingProgressChanged -= OnStockProgress;
                stock.OnTrainingReset -= Refresh;
            }
            if (broth != null)
            {
                broth.OnStateChanged -= OnBrothState;
                broth.OnHeatProgressChanged -= OnBrothProgress;
                broth.OnOrderChanged -= Refresh;
                broth.OnTrainingReset -= Refresh;
            }
        }

        private void OnStockState(ChickenStockStateV2 _) => Refresh();
        private void OnStockProgress(float _) => Refresh();
        private void OnBrothState(BrothPreparationState _) => Refresh();
        private void OnBrothProgress(float _) => Refresh();

        private void Update() => Refresh();

        private void Refresh()
        {
            bool stockFocus = stock != null && !stock.IsStockReady;
            bool brothFocus = broth != null && stock != null && stock.IsStockReady;

            if (titleText != null)
                titleText.text = "米线汤底工位";

            if (stockFocus)
            {
                if (stationText != null) stationText.text = "工位 · 鸡汤熬制";
                if (stepText != null) stepText.text = stock.GetStepHintText();
                if (detailText != null)
                    detailText.text = "流程：切块熟鸡 → 葱姜蒜香料盒 → 注水通电 → 文火熬制";
                float p = stock.IsCooking ? stock.CookingProgress : StockProgress01(stock.State);
                SetProgress(p);
                PaintDots(StockIndex(stock.State), StockLabels.Length, stock.IsStockReady);
            }
            else if (brothFocus || (broth != null && stock != null && stock.IsStockReady))
            {
                if (stationText != null) stationText.text = "工位 · 米线汤底";
                if (stepText != null) stepText.text = broth != null ? broth.GetStepHintText() : "—";
                if (detailText != null && broth != null && broth.ActiveOrder != null)
                {
                    var o = broth.ActiveOrder;
                    detailText.text =
                        $"订单：{o.DisplayName}\n底汤：现熬鸡汤  ·  料包：{o.FlavorLabel}  ·  主料：{o.MeatLabel}\n公共配菜：青菜 · 木耳丝 · 鹌鹑蛋 · 番茄";
                }
                else if (detailText != null)
                    detailText.text = "舀取鸡汤 → 撕开料包 → 公共配菜 → 主料 → 加热";
                float p = broth != null && broth.State == BrothPreparationState.Heating
                    ? Mathf.Clamp01(broth.HeatProgress)
                    : BrothProgress01(broth != null ? broth.State : BrothPreparationState.OrderShown);
                SetProgress(p);
                if (broth != null)
                    PaintDots(BrothIndex(broth.State), BrothLabels.Length, broth.State == BrothPreparationState.BrothReady);
            }
            else
            {
                if (stationText != null) stationText.text = "工位 · 待命";
                if (stepText != null) stepText.text = "选择鸡汤或汤底工位开始";
                if (detailText != null) detailText.text = "番茄肥牛 / 土鸡米线：配菜相同，主料与料包不同";
                SetProgress(0f);
                PaintDots(-1, 9, false);
            }
        }

        private void SetProgress(float p01)
        {
            p01 = Mathf.Clamp01(p01);
            if (progressSlider != null) progressSlider.value = p01;
            if (progressText != null) progressText.text = $"{Mathf.RoundToInt(p01 * 100f)}%";
        }

        private void PaintDots(int activeIndex, int count, bool allDone)
        {
            if (stepDots == null) return;
            for (int i = 0; i < stepDots.Length; i++)
            {
                if (stepDots[i] == null) continue;
                if (allDone || (activeIndex >= 0 && i < activeIndex))
                    stepDots[i].color = dotDone;
                else if (i == activeIndex)
                    stepDots[i].color = dotActive;
                else
                    stepDots[i].color = dotIdle;
            }
        }

        private static int StockIndex(ChickenStockStateV2 s) => s switch
        {
            ChickenStockStateV2.Empty => 0,
            ChickenStockStateV2.ChickenLoaded => 1,
            ChickenStockStateV2.AromaticsPrepared => 2,
            ChickenStockStateV2.AromaticsPlaced => 3,
            ChickenStockStateV2.WaterFilled => 4,
            ChickenStockStateV2.PowerOn => 5,
            ChickenStockStateV2.SimmerModeSelected => 6,
            ChickenStockStateV2.Cooking => 7,
            ChickenStockStateV2.StockReady => 8,
            _ => 0
        };

        private static float StockProgress01(ChickenStockStateV2 s) => StockIndex(s) / 8f;

        private static int BrothIndex(BrothPreparationState s) => s switch
        {
            BrothPreparationState.OrderShown => 0,
            BrothPreparationState.AwaitLadlePickup => 1,
            BrothPreparationState.AwaitStockScoop => 2,
            BrothPreparationState.AwaitStockPour => 3,
            BrothPreparationState.AwaitSeasoning => 4,
            BrothPreparationState.AwaitSharedToppings => 5,
            BrothPreparationState.AwaitMeat => 6,
            BrothPreparationState.AwaitHeatStart => 7,
            BrothPreparationState.Heating => 7,
            BrothPreparationState.BrothReady => 8,
            _ => 0
        };

        private static float BrothProgress01(BrothPreparationState s) => BrothIndex(s) / 8f;
    }
}
