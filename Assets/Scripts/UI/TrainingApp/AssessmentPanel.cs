using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Issue = RestaurantVirtualTraining.UI.TrainingApp.DeliveryExam.Issue;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // 复用训练画布的比例与中文字库，只在选择考核和对单时拦截鼠标。
    internal sealed class AssessmentPanel
    {
        readonly TrainingAppFlowController flow;
        readonly TMP_FontAsset font;
        readonly RectTransform root, menu, check;
        readonly TMP_Text left, right, status, clock;
        static readonly Color Ink = new Color32(20,62,54,255);
        static readonly Color Green = new Color32(18,90,74,255);
        static readonly Color Mint = new Color32(228,241,233,255);
        static readonly Color Paper = new Color32(248,246,237,255);
        static readonly Color Rust = new Color32(160,62,23,255);

        internal AssessmentPanel(TrainingAppFlowController app, Transform parent, TMP_FontAsset typeface)
        {
            flow=app;
            font=typeface;
            root=Box(parent,"Assessment",0,0,0,0,new Color(.015f,.09f,.07f,.78f));
            root.anchorMin=Vector2.zero;
            root.anchorMax=Vector2.one;
            menu=Card("AssessmentMenu","岗位考核");
            Text(menu,"选择考核项目",0,211,840,50,25,Ink);
            Entry(0,"DeliveryCheck","单项操作","核单送餐  /  120 秒",()=>app.OnSelectModule(TrainingModuleId.DeliveryCheck));
            Entry(1,"StationAssessment","完整岗位流程","备汤、接单、制作与送餐",()=>app.OnSelectModule(TrainingModuleId.StationAssessment));
            Entry(2,"DeliveryIncident","突发情景","错票处置与送餐  /  180 秒",()=>app.OnSelectModule(TrainingModuleId.DeliveryIncident));
            Text(menu,"两项送餐考核从出餐开始计时。完成配送且达到 80 分通过。\n步骤 50 分  ·  规范 35 分  ·  时效 15 分    每次失误扣 10 分规范分",0,-155,880,90,22,Ink);
            Action(menu,"OtherModules","其他模块练习",-192,-259,312,Mint,Green,app.OnClickStartTraining);
            Action(menu,"Back","返回主菜单",192,-259,312,Mint,Green,app.ShowMainMenu);

            check=Card("CheckReceipts","出餐复核");
            clock=Text(check,"",306,285,250,62,26,Color.white);
            left=Slip(-216,"前台联   /   已付款");
            right=Slip(216,"后厨联   /   随碗");
            status=Text(check,"",0,-61,882,66,23,Rust);
            Option(Issue.Serial,"单号不符，退回",-216,-148);
            Option(Issue.Table,"桌号不符，退回",216,-148);
            Option(Issue.Dish,"餐品不符，退回",-216,-242);
            Option(Issue.None,"两联一致，放行",216,-242);
            root.gameObject.SetActive(false);
        }

        RectTransform Card(string name,string title)
        {
            var card=Box(root,name,0,0,946,656,Color.white);
            Box(card,"Header",0,285,946,86,Green);
            Text(card,title,-313,285,258,60,34,Color.white);
            return card;
        }

        void Entry(int index,string key,string label,string description,UnityEngine.Events.UnityAction select)
        {
            var row=Action(menu,key,"",0,135-index*98,842,Mint,Ink,select);
            Text(row,label,-284,0,230,54,27,Green);
            Text(row,description,24,0,410,54,23,Ink);
            Text(row,"开始",344,0,120,54,23,Green);
        }

        TMP_Text Slip(int x,string title)
        {
            var paper=Box(check,"Receipt",x,104,400,230,Paper);
            Text(paper,title,0,75,376,52,22,Green);
            return Text(paper,"",0,-26,380,148,28,Ink);
        }

        void Option(Issue answer,string label,int x,int y)
        {
            bool ok=answer==Issue.None;
            Action(check,"Check"+answer,label,x,y,400,ok ? Green : Mint,ok ? Color.white : Ink,
                ()=>status.text=flow.Exam.Decide(answer));
        }

        static RectTransform Box(Transform parent,string name,int x,int y,int w,int h,Color bg)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image)).transform;
            r.SetParent(parent,false);
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,y);
            r.GetComponent<UnityEngine.UI.Image>().color=bg;
            return r;
        }

        TMP_Text Text(Transform parent,string label,int x,int y,int w,int h,int size,Color color)
        {
            var t=new GameObject("Caption",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent,false);
            t.rectTransform.sizeDelta=new Vector2(w,h);
            t.rectTransform.anchoredPosition=new Vector2(x,y);
            t.font=font;
            t.fontSize=size;
            t.color=color;
            t.richText=false;
            t.raycastTarget=false;
            t.alignment=TextAlignmentOptions.Center;
            t.text=label;
            return t;
        }

        RectTransform Action(Transform parent,string key,string label,int x,int y,int width,Color bg,Color fg,
            UnityEngine.Events.UnityAction onClick)
        {
            var row=Box(parent,key,x,y,width,76,bg);
            var b=row.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic=row.GetComponent<UnityEngine.UI.Image>();
            b.onClick.AddListener(onClick);
            if (label.Length>0) Text(row,label,0,0,width-16,56,25,fg);
            return row;
        }

        static string Lines(OrderReceipt receipt) =>
            $"单号    {receipt.Id}\n桌号    {receipt.Table:00}\n{receipt.Item.DisplayName}    × 1";

        internal void Show(TrainingUiScreen screen)
        {
            bool comparing=screen==TrainingUiScreen.CheckReceipts;
            root.gameObject.SetActive(comparing || screen==TrainingUiScreen.AssessmentSelect);
            if (!root.gameObject.activeSelf) return;
            root.SetAsLastSibling();
            menu.gameObject.SetActive(!comparing);
            check.gameObject.SetActive(comparing);
            if (!comparing) return;
            var order=flow.GetComponent<TicketDesk>().Shift.Current;
            left.text=Lines(order.Receipt);
            right.text=Lines(order.KitchenCopy);
            status.text="核对两联后选择处理方式，计时继续。";
            UpdateClock();
        }

        internal void UpdateClock()
        {
            if (clock.isActiveAndEnabled) clock.text=flow.Exam.Clock;
        }
    }
}
