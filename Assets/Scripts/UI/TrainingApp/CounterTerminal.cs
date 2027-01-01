using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.Training.BrothPreparation;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // Both the physical glass and the enlarged operator view use the same live controls.
    sealed class CounterTerminal
    {
        readonly TicketDesk desk;
        readonly RectTransform overlay, panel, glass;
        readonly TMP_Text prompt, line, total, status, rear, mode, destination;
        readonly Image[] meals, seats = new Image[9], payments = new Image[3];
        readonly string[] methods = { "微信支付","支付宝","现金" };
        readonly Color ink = TrainingView.Ink, green = TrainingView.Green, fog = TrainingView.Mint;
        readonly Color selected = Hex("#ACE9D4"), amber = TrainingView.Amber;
        readonly Color white = Color.white;
        int seat, dish, method, expectedSeat;
        BrothOrderDefinition requested;
        string last;
        public bool IsOpen => overlay.gameObject.activeSelf;

        static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value,out var color);
            return color;
        }

        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin = r.anchorMax = new Vector2(0,1);
            r.pivot = new Vector2(0,1);
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,-y);
            return r;
        }

        static void Center(RectTransform r,Transform parent)
        {
            r.SetParent(parent,false);
            r.pivot = r.anchorMin = r.anchorMax = Vector2.one*.5f;
            r.localScale = Vector3.one;
            r.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        }

        RectTransform CanvasRoot(string name,Transform parent = null)
        {
            var root = Rect(parent,name,0,0,1000,570);
            var canvas = root.gameObject.AddComponent<Canvas>();
            if (parent)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                Center(root,parent);
                root.localScale = Vector3.one*.00034f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 245;
                var scale = root.gameObject.AddComponent<CanvasScaler>();
                scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scale.referenceResolution = new Vector2(1240,740);
                scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            return root;
        }

        static Image Box(Transform parent,string name,float x,float y,float w,float h,Color color)
        {
            var img = Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        TMP_Text Label(Transform parent,string value,float x,float y,float w,float h,float size,Color color,
            TextAlignmentOptions alignment=TextAlignmentOptions.MidlineLeft)
        {
            var text = Rect(parent,"Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = desk.frontText.font;
            text.fontSize = size;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        Image Key(string name,string caption,float x,float y,float w,float h,Color bg,Color fg,Action action)
        {
            var box = Box(panel,name,x,y,w,h,bg);
            box.raycastTarget = true;
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            TrainingView.Feedback(button);
            button.onClick.AddListener(()=>action());
            Label(box.transform,caption,0,0,w,h,21,fg,TextAlignmentOptions.Center);
            return box;
        }

        public CounterTerminal(TicketDesk owner)
        {
            desk = owner;
            var screen = GameObject.Find("TouchDisplay").transform;
            glass = CanvasRoot("Live terminal",screen);
            var small = CanvasRoot("Rear total",screen.parent);
            small.sizeDelta = new Vector2(480,200);
            small.SetPositionAndRotation(screen.parent.position+new Vector3(-.083f,.227f,0),Quaternion.Euler(0,90,0));
            Box(small,"Display",0,0,480,200,ink);
            rear = Label(small,"",0,0,480,200,44,selected,TextAlignmentOptions.Center);

            overlay = CanvasRoot("Cashier");
            overlay.gameObject.AddComponent<GraphicRaycaster>();
            var shade = Box(overlay,"Shade",0,0,0,0,new Color(.01f,.04f,.05f,.87f));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.raycastTarget = true;
            panel = Box(glass,"POS",0,0,1000,570,fog).rectTransform;
            Box(panel,"Header",0,0,1000,68,ink);
            Label(panel,"<b>"+desk.storeName+"</b>",24,0,450,68,26,white);
            mode = Label(panel,"堂食    /    01 号收银台     ·     训练模式",520,0,452,68,19,selected,TextAlignmentOptions.MidlineRight);
            prompt = Label(panel,"",26,73,948,62,24,ink);
            Label(panel,"01    选择米线",26,145,530,35,20,green);
            meals = new Image[desk.flow.AvailableOrders.Length];
            for (int i=0;i<meals.Length;i++)
            {
                int index = i;
                var food = desk.flow.AvailableOrders[i];
                var key = meals[i] = Key("Dish "+i,"",24,191+i*100,520,88,white,ink,()=>{ dish=index; desk.flow.LogStep("choice","选择"+desk.flow.AvailableOrders[dish].DisplayName,"Order"); Refresh(); });
                Box(key.transform,"Accent",0,0,6,88,Hex(i==0?"#EABC56":i==1?"#DB7145":"#A94C39"));
                Label(key.transform,"<b>"+food.DisplayName+"</b>",24,8,338,37,25,ink);
                Label(key.transform,"标准份    /    "+food.MeatLabel,24,46,338,29,17,green);
                Label(key.transform,$"￥ {desk.Price(i):F2}",350,0,143,88,25,ink,TextAlignmentOptions.MidlineRight);
            }
            Box(panel,"Bill",566,143,410,336,white);
            destination = Label(panel,"02    确认桌号",586,152,365,34,20,green);
            for (int i=0;i<9;i++)
            {
                int number = i+1;
                seats[i] = Key("Seat "+number,$"{number:00}",586+i%5*75,196+i/5*52,67,45,fog,ink,
                    ()=>{ seat=number; desk.flow.LogStep("seat",$"选择 {seat:00} 桌","Order",1); Refresh(); });
            }
            Label(panel,"03    模拟收款",586,304,370,33,20,green);
            for (int i=0;i<3;i++)
            {
                int index = i;
                payments[i] = Key("Pay "+i,methods[i],586+i*126,347,117,50,fog,ink,()=>{ method=index; desk.flow.LogStep("payment","选择"+methods[method],"Order",2); Refresh(); });
            }
            line = Label(panel,"",586,406,368,62,20,ink);
            total = Label(panel,"",794,406,163,62,25,green,TextAlignmentOptions.MidlineRight);
            Key("Cancel POS","返回",24,498,106,52,white,ink,desk.flow.OnClickBackFromOrderSelect);
            status = Label(panel,"",148,498,555,52,18,ink);
            Key("Confirm POS","确认收款并出票",720,498,256,52,green,white,Submit);

            Reset();
        }

        public void Open(int table,BrothOrderDefinition item)
        {
            SetMode(table==0);
            expectedSeat = table;
            requested = item;
            Center(panel,overlay);
            overlay.gameObject.SetActive(true);
            Refresh();
        }

        void SetMode(bool takeaway)
        {
            mode.text = (takeaway ? "打包" : "堂食")+"    /    01 号收银台     ·     训练模式";
            destination.text = takeaway ? "02    到店自取 · 无需桌号" : "02    确认桌号";
            foreach (var key in seats) key.gameObject.SetActive(!takeaway);
        }

        public void Reset()
        {
            last = "等待订单";
            Close();
        }

        public void Close()
        {
            Center(panel,glass);
            overlay.gameObject.SetActive(false);
            SetMode(false);
            seat = 0;
            method = dish = -1;
            Refresh();
        }

        public void Printed(OrderReceipt receipt)
        {
            string place = receipt.Table==0 ? "打包" : $"{receipt.Table:00} 桌";
            last = $"{receipt.Id}    {place}    {receipt.Item.DisplayName}    已出票";
            if (!IsOpen) Refresh();
        }

        void Refresh()
        {
            for (int i=0;i<meals.Length;i++) meals[i].color = i==dish ? selected : white;
            for (int i=0;i<9;i++) seats[i].color = i+1==seat ? selected : fog;
            for (int i=0;i<3;i++) payments[i].color = i==method ? amber : fog;
            line.text = dish<0 ? "尚未选餐" : desk.flow.AvailableOrders[dish].DisplayName+" ×1";
            total.text = $"￥ {desk.Price(dish):F2}";
            rear.text = dish<0 ? "欢迎光临" : line.text+"\n"+total.text;
            prompt.text = !IsOpen ? last : expectedSeat==0 ? "打包点单 · 请选择餐品和付款方式" : $"顾客    “我是 {expectedSeat:00} 桌，来一碗{requested.DisplayName}。”";
            status.text = IsOpen ? "请核对餐品、桌号及付款方式" : "终端在线    /    前台、后厨双联打印";
        }

        void Submit()
        {
            if (!IsOpen) return;
            if (dish<0 || (expectedSeat>0 && seat==0) || method<0)
                status.text = expectedSeat==0 ? "请先选择米线和付款方式" : "请先选择米线、桌号和付款方式";
            else if (expectedSeat>0 && (desk.flow.AvailableOrders[dish]!=requested || expectedSeat!=seat))
            {
                status.text = "餐品或桌号与顾客要求不符，请重新核对";
                desk.flow.LogStep("pay",status.text,"Order",1,$"核对 {expectedSeat:00} 桌及{requested.DisplayName}后收款");
                desk.flow.ShowTicket(status.text);
            }
            else desk.Confirm(seat,dish,methods[method]);
        }
    }
}
