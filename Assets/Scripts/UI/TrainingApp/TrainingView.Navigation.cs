using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    internal static partial class TrainingView
    {
        static void Home(Transform panel)
        {
            var card = panel.Find("MainCard");
            Paint(panel,Color.clear);
            Hide(panel,"LeftWash","KitchenBackdrop");
            Paint(card,Paper,true);
            Hide(card,"BrandStrip","BrandMark_V4","BrandRule","AccentBar","VersionStamp");
            var rail = (RectTransform)card;
            Stretch(rail,0,94);
            rail.anchorMax = TopLeft;
            rail.offsetMax = new Vector2(640,-94);
            var mast = Block(panel,"Masthead",White,0,0,0,94);
            mast.SetAsFirstSibling();
            mast.anchorMax = Vector2.one;
            var logo = card.Find("BrandBowl");
            if (logo)
            {
                Place(logo,54,-72,48,48);
                Paint(logo,Green);
            }
            Type(card,"Eyebrow","杭州平哥餐饮",120,-80,222,66,31,Green,true);
            Block(card,"BrandDivider",Line,338,-64,2,34);
            Type(card,"Section","培训中心",366,-80,176,66,23,Muted);

            Type(card,"Title","门店岗位实训",58,67,530,76,54,Ink,true);
            Type(card,"Intro",Application.platform == RuntimePlatform.WindowsPlayer || Application.isEditor
                ? "按岗位练习，或登录后继续指定任务。" : "选择岗位，练习门店的日常操作。",60,153,538,50,24,Muted);
            var start = Action(card,"Btn_StartTraining",60,214,520,84,"选择训练模块",true);
            Type(start,"Label",null,32,0,380,84,28,White,true);
            Type(start,"Next","→",426,0,64,84,34,White,false,Center);

            Type(card,"Shortcuts","常用入口",60,390,400,42,21,Muted,true);
            Block(card,"ShortcutRule",Line,60,446,520,2);
            Shortcut(card,"Card_Knowledge","Btn_IngredientKnowledge",448,"食材与设备认知","查看三维模型和使用说明");
            Shortcut(card,"Card_Noodle","Btn_NoodlePractice",570,"米线制作实训","按订单练习煮制与装碗");
            Shortcut(card,"Card_Assessment","Btn_StationAssessment",692,"岗位考核","核单送餐、错票处置与完整流程");
            var help = Action(card,"Btn_Instructions",60,0,235,60,"操作说明");
            var exit = Action(card,"Btn_Exit",324,0,256,60,"退出系统");
            Place(help,60,-108,235,60,Vector2.zero);
            Place(exit,324,-108,256,60,Vector2.zero);
            Paint(exit,Paper,true);

            foreach (var name in new[]{"EmployeeAccount","MyLearning"})
            {
                var b = panel.Find(name);
                if (!b) continue;
                bool account = name=="EmployeeAccount";
                Place(b,account ? -328 : -585,17,account ? 276 : 235,60,Vector2.one);
                if (!account) Paint(b,Mint);
                Type(b,"Text",null,10,0,account ? 256 : 215,60,22,account ? White : Green,true,Center);
            }
        }

        static void Shortcut(Transform card,string name,string key,int y,string title,string text)
        {
            var row = card.Find(name);
            if (!row || !row.Find(key)) return;
            Place(row,60,y,520,122);
            Hide(row,"Photo");
            Paint(row,Color.clear);
            var t = Action(row,key,0,0,520,120,null,false,true);
            Paint(t,Paper);
            var icon = t.Find("Icon");
            if (icon)
            {
                icon.gameObject.SetActive(true);
                Place(icon,6,38,42,42);
                Paint(icon,Green);
                if (name=="Card_Knowledge")
                {
                    // 小尺寸实心图标不易辨认，改用打开的手册。
                    icon.gameObject.SetActive(false);
                    Block(t,"Spine",Green,26,43,3,33);
                    for (int i=0;i<2;i++)
                    {
                        int x=7+i*20;
                        Block(t,"Page",Green,x,43,21,31);
                        Block(t,"Inset",Paper,x+3,46,15,25);
                        Block(t,"Line",Green,x+6,52,9,2);
                        Block(t,"Line",Green,x+6,58,9,2);
                    }
                }
            }
            Hide(t,"Status");
            Type(t,"Label",title,74,16,400,42,27,Ink,true);
            Type(t,"Blurb",text,74,61,420,38,21,Muted);
            Type(t,"EnterHint","›",461,0,56,114,38,Green,false,Right);
            Block(row,"Separator",Line,0,120,520,2);
        }

        static readonly string[] ServiceNotes = {
            "确认桌号、收款和打印小票","核对小票、配餐与送桌","分渣、洗涤、漂洗与归位","前厅、后厨与打烊联训"
        };
        static readonly string[] CleaningNotes = {
            "清理餐桌、吧台和前厅通道","清理设备、洗碗区和后厨地面","完成两区清洁并将垃圾运至店外","回到前厅服务与清洁项目"
        };

        static void Modules(Transform root)
        {
            var card = Sheet(root,"Panel_ModuleSelect/ModuleCard",1416,844,"选择训练模块");
            if (!card) return;
            Type(card,"Subtitle","后厨制作",48,133,460,46,25,Green,true);
            Type(card,"ServiceTitle","前厅服务与清洁",792,133,530,46,25,Green,true);
            Block(card,"ColumnRule",Line,742,140,2,530);
            var keys = new[]{"ChickenStock","Broth","Noodle"};
            var hints = new[]{"加水、投放整鸡与香料，设置火候","按单取汤，加入料包和配菜","煮制米线，提篮装碗并浇汤"};
            for (int i=0;i<3;i++)
            {
                var t = Action(card,"Btn_Module_"+keys[i],48,192+i*166,646,150,null,false,true);
                if (!t) continue;
                Hide(t,"EnterHint");
                Paint(t,Paper);
                Place(t.Find("Photo"),12,12,188,126);
                Type(t,"Label",null,227,26,402,48,27,Ink,true);
                Type(t,"Blurb",hints[i],227,76,404,50,21,Muted);
            }
            var list = new[]{"CounterOrder","FrontService","Dishwashing","Cleaning"};
            for (int i=0;i<4;i++)
            {
                var t = Action(card,"Btn_Module_"+list[i],792,192+124*i,576,112,null,false,true);
                if (!t) continue;
                Type(t,"Label",null,8,10,448,46,26,Ink,true);
                Type(t,"Description",ServiceNotes[i],8,57,488,40,21,Muted);
                Type(t,"Next","›",504,0,60,112,36,Green,false,Right);
                Block(t,"Rule",Line,0,110,576,2);
            }
            Block(card,"FooterRule",Line,48,710,1320,2);
            Action(card,"Btn_Module_Back",48,740,220,68,"返回主界面");
            Action(card,"Btn_Module_FullWorkflow",1052,740,316,68,"全流程联训",true);
            Type(card,"WorkflowNote","从开店备汤到送餐收台",530,740,482,68,23,Muted,false,Right);
        }

        internal static bool CleaningGroup(Button[] actions,bool open)
        {
            var card = actions[0].transform.parent;
            var heading = card.Find("ServiceTitle");
            if (!heading) return false;
            heading.GetComponent<TMP_Text>().text = open ? "门店打扫" : "前厅服务与清洁";
            for (int i=0;i<4;i++)
                actions[i].transform.Find("Description").GetComponent<TMP_Text>().text =
                    open ? CleaningNotes[i] : ServiceNotes[i];
            var note=card.Find("WorkflowNote").GetComponent<TMP_Text>();
            note.text = open ? "单独练习一个区域，或选择打烊综合联训完成全店清洁。" : "从开店备汤到送餐收台";
            Place(note.transform,open ? 48 : 530,740,open ? 1320 : 482,68);
            note.alignment=open ? Left : Right;
            return true;
        }
    }
}
