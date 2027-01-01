using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static RestaurantVirtualTraining.UI.TrainingApp.TrainingView;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    internal sealed partial class ProcedurePlayer
    {
        TMP_Text title, subtitle, tip, clock, play, counter, sound, note;
        Button[] tabs, rates, steps;
        Button enter;
        Slider slider;
        RawImage screen;

        TMP_Text Text(Transform parent,string value,int x,int y,int w,int h,int size,Color color,bool bold=false,bool centered=false)
        {
            var t=new GameObject("Copy",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent,false);
            Place(t.transform,x,y,w,h);
            t.font=font;
            t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
            t.enableAutoSizing=true;
            t.fontSize=t.fontSizeMax=size;
            t.fontSizeMin=17;
            t.alignment=centered?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            t.text=value;
            t.color=color;
            t.raycastTarget=false;
            return t;
        }
        static void Mark(Button b,bool active)
        {
            bool chapter=b.name.StartsWith("Step");
            b.image.color=chapter?(active?Mint:Color.white):active?Amber:new Color32(42,82,71,255);
            b.GetComponentInChildren<TMP_Text>().color=chapter||active?Ink:Color.white;
        }
        Button Key(Transform parent,string name,string text,int x,int y,int w,int h,UnityAction action,bool active=false)
        {
            var bg=Block(parent,name,Mint,x,y,w,h);
            bg.GetComponent<Image>().raycastTarget=true;
            var b=bg.gameObject.AddComponent<Button>();
            b.targetGraphic=bg.GetComponent<Image>();
            Feedback(b);
            b.onClick.AddListener(action);
            Text(bg,text,8,0,w-16,h,24,Green,true,true);
            Mark(b,active);
            return b;
        }
        void SoundLabel()=>sound.text=movie ? movie.audioTrackCount==0?"无原声":speech.mute?"开启原声":"关闭原声"
            :!speech.clip?"暂无语音":speech.mute?"开启语音":"关闭语音";
        void Build()
        {
            var sheet=Block(transform,"Theatre",new Color32(16,49,42,252),-910,-480,1820,960);
            Place(sheet,-910,-480,1820,960,new Vector2(.5f,.5f));
            Block(sheet,"Rail",new Color32(23,64,54,255),0,0,306,960);
            Text(sheet,"标准操作演示",30,22,260,69,31,Color.white,true);
            Text(sheet,"前厅服务",30,101,230,44,23,Amber,true);
            Text(sheet,"后厨操作",30,583,230,44,23,Amber,true);
            tabs=new Button[lessons.Length];
            for(int i=0;i<lessons.Length;i++)
            {
                int j=i;
                tabs[i]=Key(sheet,"Demo"+lessons[i].id,lessons[i].title,24,lessons[i].group=="前厅"?153+78*i:633+69*(i-5),258,60,()=>Select(j));
            }
            title=Text(sheet,"",342,22,325,65,36,Color.white,true);
            animationTab=Key(sheet,"AnimatedDemo","动画示范",691,22,167,62,BackToAnimation,true);
            filmTab=Key(sheet,"StoreFilm","门店实拍",866,22,184,62,OpenFilm);
            modeHint=Text(sheet,"",1084,22,492,65,22,Mint);
            Key(sheet,"CloseDemo","关闭演示",1602,22,184,62,Close);
            Block(sheet,"Rule",Green,342,104,1444,2);
            Block(sheet,"Letterbox",Ink,342,140,1040,624);
            screen=new GameObject("Detail",typeof(RectTransform)).AddComponent<RawImage>();
            screen.transform.SetParent(sheet,false);
            Place(screen.transform,342,140,1040,624);
            var tap = new EventTrigger.Entry {eventID=EventTriggerType.PointerClick};
            tap.callback.AddListener(e=>Inspect((PointerEventData)e));
            screen.gameObject.AddComponent<EventTrigger>().triggers.Add(tap);
            subtitle=Text(sheet,"",354,771,1016,68,27,Color.white,true,true);
            Block(sheet,"StepsPanel",Color.white,1402,129,408,727);
            counter=Text(sheet,"",1426,134,333,48,25,Muted,true);
            steps=new Button[3];
            for(int i=0;i<3;i++)
            {
                int j=i;
                steps[i]=Key(sheet,"Step"+i,"",1426,206+89*i,360,76,()=>Seek(Chapter(j),true));
            }
            Block(sheet,"Note",new Color32(252,245,233,255),1426,506,360,229);
            Block(sheet,"Edge",Amber,1426,506,7,229);
            note=Text(sheet,"操作要点",1454,524,292,50,24,Green,true);
            tip=Text(sheet,"",1454,579,306,133,25,Ink);
            stepHint=Text(sheet,"点击步骤可从该处回看",1426,767,366,68,22,Muted);
            var track=Block(sheet,"DemoSeek",Color.clear,342,837,1040,36);
            track.GetComponent<Image>().raycastTarget=true;
            Block(track,"Rail",Line,0,14,1040,8);
            slider=track.gameObject.AddComponent<Slider>();
            slider.maxValue=End;
            slider.fillRect=Block(track,"Progress",Amber,0,14,1040,8);
            slider.fillRect.sizeDelta=new Vector2(0,-28);
            slider.fillRect.anchoredPosition=new Vector2(0,-14);
            slider.handleRect=Block(track,"Handle",Amber,0,6,18,24);
            slider.handleRect.pivot=new Vector2(.5f,.5f);
            slider.handleRect.anchoredPosition=Vector2.zero;
            slider.handleRect.sizeDelta=new Vector2(18,-10);
            slider.onValueChanged.AddListener(t=>Seek(t,playing));
            play=Key(sheet,"DemoPlay","暂停",342,881,140,56,Toggle,true).GetComponentInChildren<TMP_Text>();
            Key(sheet,"DemoReplay","从头回放",493,881,144,56,()=>Seek(0,true));
            clock=Text(sheet,"",662,881,178,56,22,Color.white);
            rates=new Button[Speeds.Length];
            for(int i=0;i<rates.Length;i++)
            {
                int j=i;
                rates[i]=Key(sheet,"Rate"+Speeds[i],(Speeds[i]/100f).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"×",
                    842+108*i,881,98,56,()=>SetSpeed(j));
            }
            sound=Key(sheet,"Narration","",1426,881,154,56,ToggleAudio).GetComponentInChildren<TMP_Text>();
            enter=Key(sheet,"TryDemo","进入练习",1590,881,196,56,Practice,true);
        }
    }
}
