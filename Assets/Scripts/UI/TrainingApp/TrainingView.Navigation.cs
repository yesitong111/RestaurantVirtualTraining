using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    internal static partial class TrainingView
    {
        static void Home(Transform panel)
        {
            var card = panel.Find("MainCard");
            Paint(panel,Color.clear);
            Hide(panel,"LeftWash","KitchenBackdrop");
            Paint(card,Color.clear,true);
            Hide(card,"BrandStrip","BrandMark_V4","BrandRule","AccentBar","VersionStamp");
            Stretch(card);
            var wash = Block(panel,"Window light",White,0,0,0,0);
            Stretch(wash);
            wash.SetAsFirstSibling();
            var gradient=new Texture2D(128,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<64;y++)
            for(int x=0;x<128;x++)
            {
                float edge=Mathf.Pow(Mathf.Abs(y/31.5f-1),5);
                float a=Mathf.SmoothStep(.98f,.08f,(x-28)/61f);
                gradient.SetPixel(x,y,new Color(.035f,.133f,.11f,Mathf.Lerp(a,.84f,edge*.87f)));
            }
            gradient.Apply(false,true);
            wash.GetComponent<Image>().sprite=Sprite.Create(gradient,new Rect(0,0,128,64),Middle,100,0,SpriteMeshType.FullRect);
            var logo = card.Find("BrandBowl");
            if (logo)
            {
                Place(logo,88,33,52,52);
                Paint(logo,White);
            }
            Type(card,"Eyebrow","平哥餐饮",158,27,158,66,31,White,true);
            Block(card,"BrandDivider",Line,321,43,2,34);
            Type(card,"Section","三维实训中心",346,27,214,66,22,Mint);
            Block(card,"GoldRule",Amber,130,290,34,3);
            Type(card,"StudioName","杭州平哥餐饮企业",180,268,410,46,21,Amber,true);
            Type(card,"Title","米线门店\n岗位实训",126,333,620,237,87,White,true);
            Type(card,"Intro","登录后接收培训任务，考核记录同步到学习档案。",132,592,720,58,23,Mint);
            var start = Action(card,"Btn_StartTraining",335,773,193,64,"自由练习　›");
            Paint(start,Color.clear,true);
            Type(start,"Label",null,0,0,190,64,24,White,true,Center);
            var help = Action(card,"Btn_Instructions",0,0,165,60,"操作说明");
            var exit = Action(card,"Btn_Exit",0,0,139,60,"退出系统");
            Place(help,-644,28,165,60,Vector2.one);
            Place(exit,-477,28,139,60,Vector2.one);
            foreach(var b in new[]{help,exit})
            {
                Paint(b,Color.clear,true);
                b.Find("Label").GetComponent<TMP_Text>().color=White;
            }
            int offset=88;
            foreach(var item in new[]{("Knowledge","IngredientKnowledge","食材与设备认知"),("Noodle","NoodlePractice","米线制作实训"),("Assessment","StationAssessment","岗位考核")})
            {
                var row=card.Find("Card_"+item.Item1);
                if(!row) continue;
                Place(row,offset,-100,224,60,Vector2.zero);
                Hide(row,"Photo");
                Paint(row,Color.clear,true);
                var t=Action(row,"Btn_"+item.Item2,0,0,224,60,item.Item3,false,true);
                if(t)
                {
                    Hide(t,"Status","Blurb","EnterHint");
                    Paint(t,new Color32(15,49,41,200),true);
                    Type(t,"Label",item.Item3,0,0,224,60,21,Mint,true,Center);
                }
                offset+=234;
            }
            Type(card,"Location","前厅　 /　 用餐区",0,0,340,60,21,White,true,Right);
            Place(card.Find("Location"),-430,-100,340,60,Vector2.right);
            var account=panel.Find("EmployeeAccount");
            if(account)
            {
                Place(account,-316,26,240,64,Vector2.one);
                Place(help,-806,28,165,60,Vector2.one);
                Place(exit,-483,28,139,60,Vector2.one);
                Paint(account,new Color32(15,49,41,180));
                Type(account,"Text",null,8,0,224,64,23,White,true,Center);
                var learning=panel.Find("MyLearning");
                Place(learning,130,682,352,76);
                Paint(learning,Amber);
                Type(learning,"Text",null,8,0,336,76,25,Ink,true,Center);
            }
            else
            {
                Place(start,130,682,352,76);
                Paint(start,Amber);
                Type(start,"Label","进入实训　→",0,0,352,76,25,Ink,true,Center);
            }
        }

        internal static RawImage Preview(Transform parent,string key,float x,float y,float width,float height)
        {
            var view=new GameObject("Preview",typeof(RectTransform)).AddComponent<RawImage>();
            view.transform.SetParent(parent,false);
            view.raycastTarget=false;
            Place(view.transform,x,y,width,height);
            SetPhoto(view,key);
            return view;
        }

        static void SetPhoto(RawImage view,string key)
        {
            var photo=Resources.Load<Texture2D>("Studio/"+key);
            if(!photo) return;
            view.texture=photo;
            var size=view.rectTransform.sizeDelta;
            float ratio=(size.x/size.y)*photo.height/photo.width;
            float w=Mathf.Min(ratio,1),h=Mathf.Min(1/ratio,1);
            view.uvRect=new Rect((1-w)/2,(1-h)/2,w,h);
        }

        static readonly string[] ServiceNotes = {
            "确认桌号、收款和打印小票","核对小票、配餐与送桌","分渣、洗涤、漂洗与归位","前厅、后厨与打烊联训"
        };
        static readonly string[] CleaningNotes = {
            "清理餐桌、吧台和前厅通道","清理设备、洗碗区和后厨地面","完成两区清洁并将垃圾运至店外","回到前厅服务与清洁项目"
        };

        static void Modules(Transform root)
        {
            var card = Sheet(root,"Panel_ModuleSelect/ModuleCard",1640,928,"选择培训内容");
            if (!card) return;
            Paint(card,Paper,true);
            Block(card,"ModuleList",White,46,134,542,740).SetAsFirstSibling();
            Block(card,"Detail",White,618,134,974,740);
            var photo=Preview(card,"Stock",618,134,974,416);
            var title=Type(card,"PreviewTitle","",660,578,850,68,36,Ink,true);
            var body=Type(card,"PreviewNote","",660,657,870,62,24,Muted);
            Block(card,"Rule",Line,660,735,882,2);
            Type(card,"Subtitle","后厨制作",66,144,460,45,22,Green,true);
            Type(card,"ServiceTitle","前厅服务与清洁",66,454,460,45,22,Green,true);
            var keys=new[]{"ChickenStock","Broth","Noodle","CounterOrder","FrontService","Dishwashing","Cleaning"};
            var images=new[]{"Stock","Cook","Basket","Order","Serve","Wash","Hall"};
            var hints=new[]{"加水、投放整鸡与香料，设置火候","按单取汤，加入料包和配菜","煮制米线，提篮装碗并浇汤"};
            var go=Block(card,"StartPreview",Green,660,767,268,72);
            go.GetComponent<Image>().raycastTarget=true;
            var button=go.gameObject.AddComponent<Button>();
            button.targetGraphic=go.GetComponent<Image>();
            Feedback(button);
            Type(card,"StartCaption","开始练习　→",660,767,268,72,25,White,true,Center);
            Transform selected=null;
            button.onClick.AddListener(()=>{
                if(selected && selected.gameObject.activeInHierarchy) selected.GetComponent<Button>().onClick.Invoke();
            });
            void Focus(Transform row)
            {
                if(selected) Paint(selected,White);
                selected=row;
                Paint(row,Mint);
                title.text=row.Find("Label").GetComponent<TMP_Text>().text;
                body.text=row.Find("Description").GetComponent<TMP_Text>().text;
                var picture=row.Find("Preview").GetComponent<RawImage>().texture;
                SetPhoto(photo,picture.name);
                card.Find("StartCaption").GetComponent<TMP_Text>().text=
                    title.text=="返回"?"返回":title.text=="门店打扫"?"选择区域　→":"开始练习　→";
            }
            for(int i=0;i<keys.Length;i++)
            {
                int y=i<3?190+i*86:504+(i-3)*87;
                var row=Action(card,"Btn_Module_"+keys[i],64,y,506,82,null,false,true);
                if(!row)continue;
                Hide(row,"Photo","EnterHint","Blurb");
                Preview(row,images[i],12,10,104,62);
                Type(row,"Label",null,141,0,304,82,25,Ink,true);
                Type(row,"Next","›",444,0,42,82,29,Green,false,Right);
                Type(row,"Description",i<3?hints[i]:ServiceNotes[i-3],0,0,1,1,18,Muted).gameObject.SetActive(false);
                var trigger=row.gameObject.AddComponent<EventTrigger>();
                foreach(var id in new[]{EventTriggerType.PointerEnter,EventTriggerType.Select})
                {
                    var entry=new EventTrigger.Entry{eventID=id};
                    entry.callback.AddListener(_=>Focus(row));
                    trigger.triggers.Add(entry);
                }
                if(i==0) Focus(row);
            }
            Action(card,"Btn_Module_Back",1360,22,230,66,"返回主界面");
            Action(card,"Btn_Module_FullWorkflow",1288,767,258,72,"全流程联训")?.SetAsLastSibling();
            Type(card,"WorkflowNote","从开店备汤到送餐收台",945,766,330,72,20,Muted,false,Right);
        }

        internal static bool CleaningGroup(Button[] actions,bool open)
        {
            var card = actions[0].transform.parent;
            var heading = card.Find("ServiceTitle");
            if (!heading) return false;
            heading.GetComponent<TMP_Text>().text = open ? "门店打扫" : "前厅服务与清洁";
            string[] photos=open?new[]{"Hall","Wash","Station","Hall"}:new[]{"Order","Serve","Wash","Hall"};
            for (int i=0;i<4;i++)
            {
                var row=actions[i].transform;
                row.Find("Description").GetComponent<TMP_Text>().text=open?CleaningNotes[i]:ServiceNotes[i];
                SetPhoto(row.Find("Preview").GetComponent<RawImage>(),photos[i]);
            }
            card.Find("WorkflowNote").gameObject.SetActive(!open);
            var trigger=actions[0].GetComponent<EventTrigger>();
            trigger.triggers[1].callback.Invoke(null);
            return true;
        }
    }
}
