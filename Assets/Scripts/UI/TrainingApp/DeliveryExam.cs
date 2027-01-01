using System.Linq;
using UnityEngine;
using Phase = RestaurantVirtualTraining.UI.TrainingApp.TicketDesk.Phase;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // 每轮独立。仅在出餐时替换随碗的纸联，保留原订单、前台联和实际餐品。
    internal sealed class DeliveryExam
    {
        internal enum Issue { None, Serial, Table, Dish }
        readonly TrainingAppFlowController flow;
        readonly TicketDesk desk;
        readonly bool incident;
        readonly int limit;
        float start, pausedAt, elapsed;
        bool running, paused, finished, delivered, corrected;
        Issue discrepancy;
        readonly System.Collections.Generic.List<string> log = new();
        int wrongTable;
        internal string Details => string.Join("\n",log);
        internal void Record(string code,string message)
        {
            if (code=="deliver") wrongTable++;
            log.Add($"[{TrainingAppFlowController.FormatTime(Elapsed)}] {message}");
        }
        int Total => incident ? 8 : 6;
        int? finalSteps;
        int Steps => finalSteps ?? (delivered ? Total : (corrected ? 2 : 0) + (desk.State switch
        {
            Phase.Match => 1, Phase.Cutlery => 2, Phase.SetSpoon => 3,
            Phase.Pickup => 4, Phase.Deliver => 5, _ => 0
        }));
        internal float Progress => (float)Steps / Total;
        internal float Elapsed => !running || finished ? elapsed :
            Mathf.Clamp((paused ? pausedAt : Time.time)-start,0,limit);
        internal string Clock => !running ? "备餐中" :
            "剩余 " + TrainingAppFlowController.FormatTime(Mathf.CeilToInt(limit-Elapsed));
        internal string Breakdown { get; private set; }
        internal string Advice { get; private set; }
        internal string Mistake { get; private set; }
        internal string Evidence { get; private set; }

        public DeliveryExam(TrainingAppFlowController owner, TicketDesk counter)
        {
            flow = owner;
            desk = counter;
            incident = flow.CurrentModule == TrainingModuleId.DeliveryIncident;
            limit = incident ? 180 : 120;
        }

        internal OrderReceipt Start(OrderReceipt receipt)
        {
            running = true;
            flow.LogStep("exam.start","出餐，开始计时");
            start = Time.time;
            if (!incident) return receipt;
            var other = flow.AvailableOrders.FirstOrDefault(d => d && d.DisplayName != receipt.Item.DisplayName);
            discrepancy = (Issue)Random.Range(1,other ? 4 : 3);
            return new OrderReceipt(discrepancy==Issue.Serial ? receipt.Id+"B" : receipt.Id,
                discrepancy==Issue.Table ? (receipt.Table==1 ? 2 : 1) : receipt.Table,
                discrepancy==Issue.Dish ? other : receipt.Item,false,0,"扫码支付",System.DateTime.Now,desk.storeName);
        }

        internal void Pause()
        {
            if (!running || paused) return;
            paused = true;
            pausedAt = Time.time;
        }

        internal void Resume()
        {
            if (!paused) return;
            start += Time.time-pausedAt;
            paused = false;
        }

        internal bool Tick()
        {
            if (!running || finished || Elapsed < limit) return false;
            Finish(false);
            return true;
        }

        internal string Decide(Issue choice)
        {
            if (finished || flow.CurrentScreen != TrainingUiScreen.CheckReceipts || Tick()) return "";
            Issue actual = corrected ? Issue.None : discrepancy;
            if (choice != actual)
            {
                string lastError = choice==Issue.None ? "两联不符时尝试放行" :
                    actual==Issue.None ? "两联一致时误报异常" : "未找准两联差异";
                flow.LogStep("check",lastError,"Serve",0,actual switch {
                    Issue.Table=>"桌号不同，退回后重新核对两联", Issue.Serial=>"单号不同，退回后重新核对两联",
                    Issue.Dish=>"餐品不同，退回后重新核对两联", _=>"确认单号、桌号、餐品一致后放行" });
                flow.ShowTicket(lastError);
                return lastError+"。请逐项比对后重新处理。";
            }
            if (actual != Issue.None)
            {
                flow.LogStep("check","识别"+(actual==Issue.Dish?"餐品":actual==Issue.Table?"桌号":"单号")+"差异，退回重开","Serve");
                corrected = true;
                desk.Shift.Reissue();
                flow.ShowTicket("已通知后厨更换错票，请回出餐口重新核单");
            }
            else desk.Shift.Release(desk.Shift.Current);
            flow.ResumeFromCounter();
            return "";
        }

        internal void Deliver()
        {
            if (finished || Tick() || desk.State!=Phase.Deliver || (incident && !corrected)) return;
            flow.LogStep("deliver",$"送达 {desk.Table:00} 桌","Serve",2);
            Finish(true);
        }

        void Finish(bool success)
        {
            elapsed = Elapsed;
            finished = true;
            delivered = success;
            finalSteps = Steps;
            int errors = flow.SessionErrorCount;
            int steps = Mathf.RoundToInt(50 * Progress);
            int quality = Mathf.Max(0,Mathf.RoundToInt(35*Progress)-10*errors);
            int milliseconds=Mathf.FloorToInt(elapsed*1000);
            int speed = success ? Mathf.RoundToInt(15*Mathf.Clamp01(2-2f*milliseconds/(limit*1000))) : 0;
            int score = steps + quality + speed;
            bool passed = success && score>=80;
            string result = passed ? "通过" : success ? "未通过" : "超时未送达";
            Evidence = $"完成 {Steps}/{Total} 步" + (corrected ? "，已退回错票" : "");
            Mistake = $"核单失误 {errors-wrongTable} 次    送错桌 {wrongTable} 次" + (!success ? "    未按时送达" : "");
            Breakdown = $"步骤 {steps}/50　规范 {quality}/35　时效 {speed}/15";
            Advice = !success ? "在出餐口读后厨联，再到吧台核单。配齐筷勺后按桌号送达。" :
                errors>wrongTable ? "逐项核对单号、桌号和餐品，错票退回后重新核单，送达前再次确认桌号。" :
                errors>0 ? "放下餐品前，核对餐桌编号与前台联桌号。" :
                speed<15 ? "核单后就近取筷勺，减少在出餐口和吧台间往返。" : "保持先核单、后配餐、到桌再确认的顺序。";
            string cause = discrepancy switch { Issue.Serial=>"单号不符", Issue.Table=>"桌号不符",
                Issue.Dish=>"餐品不符", _=>"两联一致" };
            var report = flow.GetModuleDisplayName(flow.CurrentModule) + "\n订单："+desk.Shift.Report+
                "\n情景："+cause+"\n总分："+score+"\n结果："+result+"\n进度："+Mathf.RoundToInt(100*Progress)+"%"+
                "\n用时："+TrainingAppFlowController.FormatTime(elapsed)+" / "+TrainingAppFlowController.FormatTime(limit)+
                "\n错误："+errors+"\n"+Evidence+"\n"+Breakdown+"\n错误点："+Mistake+"\n建议："+Advice;
            flow.Trace.examMs=milliseconds;
            flow.Trace.Grade("delivery-v1",$"{limit} 秒内送达且满 80 分通过。每次错误扣规范分 10 分，最低 0 分。过半后时效分递减。",
                score,new[]{"步骤完整","操作规范","送餐时效"},new float[]{steps,quality,speed},new float[]{50,35,15});
            flow.CompleteSession(passed,report);
            desk.ResetDesk(false);
        }
    }
}
