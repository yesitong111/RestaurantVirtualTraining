using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    internal static partial class TrainingView
    {
        static void Dialogs(Transform root)
        {
            var order = Sheet(root,"Panel_OrderSelect/OrderCard",806,650,"选择实训订单");
            if (order)
            {
                Type(order,"Hint","根据所选订单准备汤底、配菜和肉类。",48,127,710,54,23,Muted);
                for (int i=0;i<3;i++)
                {
                    var item = Action(order,"Btn_Order_"+i,48,200+106*i,710,92);
                    if (!item) continue;
                    Type(item,"Label",null,108,0,520,92,27,Ink,true);
                    Type(item,"Index","0"+(i+1),28,0,66,92,24,Muted);
                    Type(item,"Next","›",610,0,64,92,38,Green,false,Right);
                }
                Action(order,"Btn_Order_Back",48,544,186,66,"返回");
            }

            var pause = Sheet(root,"Panel_Pause/PauseCard",588,476,"训练已暂停");
            if (pause)
            {
                Action(pause,"Btn_Resume",48,148,492,77,"继续训练",true);
                Action(pause,"Btn_Restart",48,245,492,77,"重新开始");
                Action(pause,"Btn_PauseToMenu",48,342,492,77,"返回主界面",false,true);
            }

            var knowledge = Sheet(root,"Panel_IngredientKnowledge/KnowledgeCard",1160,880,null);
            if (knowledge)
                Action(knowledge,"Btn_KnowledgeClose",936,24,176,62,"返回");

            var guide = Sheet(root,"Panel_Instructions/InstructionsCard",1336,834,"操作说明");
            if (!guide) return;
            Action(guide,"Btn_InstructionsClose",1104,24,184,62,"返回");
            Block(guide,"Keys",Paper,48,152,372,622);
            Type(guide,"Basics","基本操作",78,175,278,54,26,Green,true);
            string[] keys = {"W A S D","鼠标","E","H","Esc"};
            string[] meanings = {"移动","转动视角","操作高亮物体","显示或隐藏指引","暂停训练"};
            for (int i=0;i<keys.Length;i++)
            {
                int y = 252+i*92;
                Block(guide,"Key",Mint,76,y,106,56);
                Type(guide,"Key"+i,keys[i],76,y,106,56,21,Green,true,Center);
                Type(guide,"Use"+i,meanings[i],202,y,214,56,22,Ink);
            }
            Type(guide,"Body",null,474,148,810,640,23,Ink,false,TextAlignmentOptions.TopLeft).lineSpacing=9;
        }

        static void Report(Transform root)
        {
            var card = Sheet(root,"Panel_Result/ResultCard",1392,866,null);
            if (!card || !card.Find("ScorePlate")) return;
            Hide(card,"ReportAccent","Summary");
            var plate = card.Find("ScorePlate");
            Place(plate,48,148,376,548);
            Paint(plate,Green);
            Type(card,"ScoreCaption",null,78,218,316,56,26,Mint,false,Center);
            Type(card,"ScoreValue",null,62,287,348,135,88,White,true,Center);
            Type(card,"VerdictText",null,72,486,328,86,33,White,true,Center);
            var track = card.Find("ScoreTrack");
            var fill = card.Find("ScoreFill");
            Place(track,106,451,260,9);
            Place(fill,106,451,260,9);
            Paint(track,new Color32(71,124,110,255));
            Paint(fill,Amber);
            Type(card,"EvidenceText",null,472,134,872,204,23,Ink).richText = true;
            Block(card,"EvidenceRule",Line,472,346,872,2);
            Type(card,"CorrectText",null,472,355,872,96,23,Ink).richText = true;
            Block(card,"ActionRule",Line,472,459,872,2);
            Type(card,"ErrorStepsText",null,472,469,872,96,23,Ink).richText = true;
            Block(card,"ErrorRule",Line,472,574,872,2);
            Type(card,"DeductionText",null,472,584,872,108,23,Ink).richText = true;
            Block(card,"FooterRule",Line,48,726,1296,2);
            Type(card,"AdviceText",null,48,742,776,104,22,Green);
            Action(card,"Btn_Retry",1112,754,232,74,"重新训练",true);
            Action(card,"Btn_ResultMenu",846,754,244,74,"返回模块选择");
        }

        static void Hud(Transform hud)
        {
            if (!hud) return;
            var top = hud.Find("TopBar");
            if (!top) return;
            var overlay=new Color32(13,45,38,235);
            Paint(top,Color.clear,true);
            Block(top,"Session",overlay,24,16,1105,70).SetAsFirstSibling();
            var timings=Block(top,"Timing",overlay,0,0,548,70);
            Place(timings,-572,16,548,70,Vector2.one);
            timings.SetAsFirstSibling();
            Place(top,0,0,0,86);
            ((RectTransform)top).anchorMax=Vector2.one;
            Block(top,"Mode",Green,24,16,192,70);
            Type(top,"ModeText",null,24,16,192,70,24,White,true,Center).transform.SetAsLastSibling();
            Type(top,"ModuleText",null,239,16,392,70,26,White,true);
            Type(top,"OrderText",null,637,16,470,70,22,Mint);
            var error = Type(top,"ErrorText",null,0,0,234,70,21,Mint,false,Right);
            Place(error.transform,-565,16,234,70,Vector2.one);
            var time = Type(top,"TimeText",null,0,0,176,70,24,White,true,Center);
            Place(time.transform,-342,16,176,70,Vector2.one);
            Place(Action(top,"Btn_Pause",0,0,130,56,"暂停"),-161,23,130,56,Vector2.one);

            var bottom = hud.Find("BottomBar");
            if (bottom)
            {
                Place(bottom,-544,-112,1088,84,new Vector2(.5f,0));
                Paint(bottom,new Color32(14,47,41,245));
                Type(bottom,"PromptText",null,32,0,805,84,22,White);
                Action(bottom,"Btn_Finish",854,12,220,60,"结束并结算");
            }
            var objective = hud.Find("ObjectiveCard");
            if (objective)
            {
                Place(objective,28,112,542,192);
                Paint(objective,overlay);
                Type(objective,"TaskText",null,26,10,490,78,24,White,true);
                Type(objective,"StepText",null,26,82,490,68,21,Mint);
                Progress(objective);
            }
            var station = hud.Find("BrothStock_ProductPanel");
            if (!station) return;
            Place(station,-570,112,542,248,Vector2.one);
            Paint(station,overlay);
            Type(station,"Title",null,26,14,490,48,26,Amber,true);
            Type(station,"Station",null,26,60,490,42,21,Mint);
            Type(station,"Step",null,26,110,490,78,23,White,true);
            Place(station.Find("StepDots"),26,101,490,9);
            Progress(station);
        }

        static void Progress(Transform card)
        {
            var bar = card.Find("Progress");
            if (!bar) return;
            Place(bar,26,-31,402,10,Vector2.zero);
            Paint(bar.Find("Background"),new Color32(69,100,89,255));
            Paint(bar.Find("Fill Area/Fill"),Amber);
            var text = Type(card,"ProgressLabel",null,0,0,80,42,21,White,true,Right);
            Place(text.transform,436,-48,80,42,Vector2.zero);
        }
    }
}
