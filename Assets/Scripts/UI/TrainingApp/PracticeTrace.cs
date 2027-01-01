using System;
using System.Collections.Generic;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Orders;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // 记录业务动作，不采样每帧的 HUD 文案。数组顺序即同一毫秒内的先后顺序。
    [Serializable]
    internal sealed class PracticeTrace
    {
        [Serializable] internal sealed class Entry
        {
            public int ms, chapter, resolvedBy;
            public string code, text, expected, lesson;
            public bool error;
        }

        public string mode, rule="practice-v1", criteria="按工位完成条件判定";
        public int score=-1, examMs;
        public string blocked="";
        public float threshold, rawScore;
        [NonSerialized] internal int activeSeconds=-1;
        public string[] labels=Array.Empty<string>();
        public float[] earned=Array.Empty<float>(), possible=Array.Empty<float>();
        public List<Entry> events=new();

        internal void Add(int ms, string code, string text, string lesson="", int chapter=0, string expected="")
        {
            bool error=!string.IsNullOrEmpty(expected);
            // 只有同一工位的同一步真正完成才关联纠正，其他动作不能消除失误。
            if (!error)
                for (int i=events.Count-1;i>=0;i--)
                {
                    var prior=events[i];
                    if (prior.code!=code) continue;
                    if (!prior.error) break;
                    prior.resolvedBy=events.Count+1;
                }
            events.Add(new Entry { ms=ms, code=code, text=text, lesson=lesson,
                chapter=chapter, error=error, expected=expected });
        }

        internal void Grade(string version,string requirements,int points,string[] dimensions,float[] values,float[] weights)
        {
            rule=version;
            criteria=requirements;
            score=points;
            labels=dimensions;
            earned=values;
            possible=weights;
        }
    }

    public partial class TrainingAppFlowController
    {
        internal PracticeTrace Trace { get; private set; }
        internal bool Independent { get; private set; }
        internal bool Reviewing { get; set; }
        private float pausedSince;
        private bool recording;

        internal void ToggleGuidance()
        {
            Independent=!Independent;
            LogStep("guidance",Independent?"关闭指引，独立练习":"申请步骤指引");
        }

        internal void LogStep(string code,string text,string lesson="",int chapter=0,string expected="")
        {
            if (!recording || !_sessionActive) return;
            Trace.Add(Mathf.RoundToInt(SessionElapsedSeconds*1000),code,text,lesson,chapter,expected);
            if (!string.IsNullOrEmpty(expected))
            {
                _sessionErrors++;
                if (IsDeliveryExam) Exam?.Record(code,text);
                sharedOrderSession?.RecordError(text);
            }
        }

        private void StopTrace()
        {
            if (!recording || Trace==null) return;
            Trace.activeSeconds=Mathf.FloorToInt(SessionElapsedSeconds);
            if (IsDeliveryExam && Exam!=null) Trace.activeSeconds=Mathf.FloorToInt(Exam.Elapsed*1000)/1000;
            recording=false;
        }

        private void EquipmentUsed(string action)=>LogStep("stock.tool",action,
            action.Contains("水龙头") || action.Contains("盖板")?"Stock":"",action.Contains("盖板")?0:2);

        private void TomatoChanged(TomatoDicingState state)
        {
            string label=state switch
            {
                TomatoDicingState.Held=>"拿取番茄",
                TomatoDicingState.OnWorkbench=>"番茄放上工作台",
                TomatoDicingState.Dicing=>"开始切配番茄",
                TomatoDicingState.DicedReady=>"完成切配",
                TomatoDicingState.InGarnishContainer=>"番茄放入配菜盒",
                _=>null
            };
            if (label!=null) LogStep("tomato."+state,label);
        }

        private void RecordAssessment(AssessmentResult result)
        {
            if (Trace==null || result.weights==null) return;
            var values=new[]{result.processScore01,result.orderCorrectness01,result.stepOrder01,result.errorScore01,result.timeScore01};
            for(int i=0;i<values.Length;i++) values[i]*=result.weights[i];
            Trace.blocked=result.blocked;
            Trace.threshold=result.threshold;
            Trace.rawScore=result.score;
            Trace.Grade("station-v1",result.criteria,Mathf.RoundToInt(result.score),
                new[]{"流程完整","订单正确","操作顺序","失误控制","完成时效"},values,result.weights);
        }

        private void StockChanged(ChickenStockStateV2 state)
        {
            if (state==ChickenStockStateV2.Empty) return;
            string[] names={"","完成加水","放入整鸡","装好香料","浸入香料盒","开启电源","选择小火","开始熬煮","鸡汤熬制完成"};
            LogStep("stock."+state,names[(int)state],state==ChickenStockStateV2.WaterFilled?"Stock":"",2);
        }

        private void StockMiss(string text)
        {
            if (!recording || stockController.IsStockReady || FrontOnly || WashOnly || IsCleaning) return;
            var state=stockController.State;
            LogStep("stock."+(state+1),"鸡汤机 · "+text,state==0?"Stock":"",2,stockController.GetStepHintText(false));
        }

        private void BrothChanged(BrothPreparationState state)
        {
            if (state<=BrothPreparationState.AwaitLadlePickup) return;
            string[] names={"","","拿起汤勺","舀取鸡汤","倒入汤锅","加入调料","加入配菜","放入肉类","开始加热","汤底制作完成"};
            LogStep("broth."+state,names[(int)state]);
        }

        private void BrothMiss(string text)
        {
            if (!recording || FrontOnly || WashOnly || IsCleaning) return;
            LogStep("broth."+(brothController.State+1),"调汤 · "+text,"",0,brothController.GetStepHintText(false));
        }

        private void BasketChanged(NoodleBasketCookingController.NoodleCookState state)
        {
            int index=(int)state;
            if (index>0) LogStep("basket."+state,new[]{"","放入米线","开始煮制","米线已煮熟"}[index],"Basket",index==1?0:1);
        }

        private void ServingStarted()=>LogStep("serve.start","提篮并开始装碗","Basket",2);
    }
}
