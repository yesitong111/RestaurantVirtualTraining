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
    [ExecuteAlways]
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
            "注水", "放鸡", "装香料", "浸入", "开机", "通电", "文火", "熬制", "出汤"
        };

        private static readonly string[] BrothLabels =
        {
            "接单", "取勺", "舀汤", "倒入", "料包", "配菜", "主料", "加热", "浇汤"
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
            if (Application.isPlaying)
            {
                dotDone = TrainingView.Green;
                dotActive = new Color32(191,127,32,255);
                dotIdle = TrainingView.Line;
            }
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

        TicketDesk desk;
        private void Update() => Refresh();

        private void Refresh()
        {
            if (stock == null) stock = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (broth == null) broth = FindAnyObjectByType<BrothPreparationController>();

            if (Application.isPlaying && !desk) desk = FindAnyObjectByType<TicketDesk>();
            if (Application.isPlaying && desk && desk.Closing && desk.Closing.Running)
            {
                var job=desk.Closing;
                if(titleText)titleText.text=job.Title;
                if(stationText)stationText.text=job.Count;
                if(stepText)stepText.text=job.Hint;
                if(detailText)detailText.text=job.Detail;
                SetProgress(job.Progress);
                PaintDots(Mathf.FloorToInt(job.Progress*9),9,false);
                return;
            }
            if (Application.isPlaying && desk && desk.State == TicketDesk.Phase.Washing)
            {
                var wash = desk.Wash;
                if (titleText) titleText.text = "餐具清洗与归位";
                if (stationText) stationText.text = wash.Report;
                if (stepText) stepText.text = wash.Hint;
                if (detailText) detailText.text = "右槽洗涤 → 左槽漂洗 · 筷勺集中消毒";
                SetProgress(wash.Progress);
                PaintDots(Mathf.FloorToInt(wash.Progress*9),9,false);
                return;
            }
            if (Application.isPlaying && desk && desk.Active && desk.Shift?.Current != null)
            {
                var shift = desk.Shift;
                if (desk.flow.IsDeliveryExam && desk.flow.Exam!=null)
                {
                    var exam=desk.flow.Exam;
                    if (titleText) titleText.text=desk.flow.CurrentModule==TrainingModuleId.DeliveryIncident ? "错票处置" : "核单送餐";
                    if (stationText) stationText.text="步骤 50 分    规范 35 分    时效 15 分";
                    if (stepText) stepText.text=desk.Next;
                    if (detailText) detailText.text="送达且满 80 分通过";
                    SetProgress(exam.Progress);
                    int count=desk.flow.CurrentModule==TrainingModuleId.DeliveryIncident?8:6;
                    PaintDots(Mathf.RoundToInt(exam.Progress*count),count,false);
                    return;
                }
                int pending = 0, dining = 0, dirty = 0;
                foreach (var order in shift.Orders)
                {
                    if (order.State < TicketDesk.Phase.Eating) pending++;
                    else if (order.State == TicketDesk.Phase.Eating) dining++;
                    else if (order.State != TicketDesk.Phase.Collected) dirty++;
                }
                if (titleText) titleText.text = $"前厅服务   已完成 {shift.Completed}/{shift.Orders.Count}";
                if (stationText) stationText.text = $"待送 {pending}    用餐 {dining}    待清 {dirty}";
                if (stepText) stepText.text = desk.Next;
                if (detailText) detailText.text = desk.Summary;
                SetProgress(shift.Progress);
                PaintDots(Mathf.FloorToInt(shift.Progress*9),9,shift.Completed==shift.Orders.Count);
                return;
            }

            bool stockReady = stock != null && stock.IsStockReady;
            bool stockFocus = stock != null && !stockReady;
            bool brothFocus = broth != null && stockReady;

            if (titleText != null)
                titleText.text = stockFocus ? "开店备汤" : "汤底调制";

            if (stockFocus)
            {
                int idx = StockIndex(stock.State);
                string stage = StockLabels[Mathf.Clamp(idx, 0, StockLabels.Length - 1)];
                string hint = stock.GetStepHintText();
                if (string.IsNullOrWhiteSpace(hint)) hint = $"请完成「{stage}」";
                if (stationText != null) stationText.text = $"岗位：鸡汤熬制 · {stage}";
                if (stepText != null)
                    stepText.text = $"步骤 {idx + 1}/9：{hint}";
                if (detailText != null)
                    detailText.text =
                        "熬汤流程：\n1 注水  2 整鸡入锅  3 装姜蒜大葱\n4 合盖浸入  5 通电  6 文火  7 熬制  8 出汤";
                float p = stock.IsCooking ? stock.CookingProgress : StockProgress01(stock.State);
                SetProgress(p);
                PaintDots(idx, StockLabels.Length, false);
            }
            else if (brothFocus && broth.TicketHint != null)
            {
                if (stationText) stationText.text = "岗位：接单";
                if (stepText) stepText.text = broth.TicketHint;
                if (detailText) detailText.text = "前台核对餐别与桌号，后厨取票挂单后按单制作。";
                SetProgress(0);
                PaintDots(0, 9, false);
            }
            else if (brothFocus)
            {
                int idx = BrothIndex(broth.State);
                string stage = BrothLabels[Mathf.Clamp(idx, 0, BrothLabels.Length - 1)];
                string hint = broth.GetStepHintText();
                if (string.IsNullOrWhiteSpace(hint)) hint = $"请完成「{stage}」";
                if (stationText != null) stationText.text = $"岗位：米线汤底 · {stage}";
                if (stepText != null)
                    stepText.text = $"步骤 {idx + 1}/9：{hint}";
                if (detailText != null)
                {
                    if (broth.ActiveOrder != null)
                    {
                        var o = broth.ActiveOrder;
                        detailText.text =
                            $"订单：{o.DisplayName}\n底汤：现熬鸡汤 · 料包：{o.FlavorLabel} · 主料：{o.MeatLabel}\n公共配菜：青菜 · 木耳丝 · 腐竹 · 鹌鹑蛋 · 番茄×2";
                    }
                    else
                    {
                        detailText.text =
                            "汤底流程：舀鸡汤 → 撕开料包 → 公共配菜 → 主料 → 加热完成\n变体：番茄肥牛 / 土鸡汤 / 麻辣火锅米线（配菜相同）";
                    }
                }
                float p = broth.State == BrothPreparationState.Heating
                    ? Mathf.Clamp01(broth.HeatProgress)
                    : BrothProgress01(broth.State);
                SetProgress(p);
                PaintDots(idx, BrothLabels.Length, broth.State == BrothPreparationState.BrothReady);
            }
            else
            {
                // 待命也给出可读中文，避免空岗位/空步骤
                if (stationText != null) stationText.text = "岗位：鸡汤熬制 · 待开始";
                if (stepText != null) stepText.text = "步骤 1/9：开店备汤，先注水";
                if (detailText != null)
                    detailText.text =
                        "熬汤流程：注水 → 整鸡入锅 → 装葱姜蒜 → 合盖浸入 → 通电 → 文火熬制出汤\n随后进入汤底：番茄肥牛 / 土鸡汤 / 麻辣火锅米线";
                SetProgress(0f);
                PaintDots(0, 9, false);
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
            ChickenStockStateV2.ChickenLoaded => 2,
            ChickenStockStateV2.AromaticsPrepared => 3,
            ChickenStockStateV2.AromaticsPlaced => 4,
            ChickenStockStateV2.WaterFilled => 1,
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
