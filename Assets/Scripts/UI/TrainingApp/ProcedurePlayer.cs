using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static RestaurantVirtualTraining.UI.TrainingApp.TrainingView;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // Demonstrations never start a session, advance an order, or write to the learning archive.
    internal sealed partial class ProcedurePlayer : MonoBehaviour
    {
        [Serializable] sealed class Step { public string label="", voice="", tip=""; }
        [Serializable] sealed class Lesson
        {
            public string id="",group="",title="",module="";
            public bool film=false;
            public Step[] steps=null;
        }
        [Serializable] sealed class Library { public Lesson[] lessons=null; }
        const string Folder="Procedure/";
        const float Span=6f, End=Span*3;
        static readonly int[] Speeds={50,75,100,150,200};
        TrainingAppFlowController flow;
        Lesson[] lessons;
        TMP_FontAsset font;
        GameObject model;
        AnimationClip clip;
        Camera lens;
        AudioSource speech;
        RenderTexture target;
        int current,step=-1,speed=2;
        bool playing,fromTask;
        float time;
        float Rate=>Speeds[speed]/100f;

        internal static void Mount(Transform menu,TrainingAppFlowController controller)
        {
            var rail=menu.Find("MainCard");
            var sample=menu.GetComponentInChildren<TMP_Text>(true);
            if (!rail || !sample || !sample.font || menu.Find("ProcedurePlayer")) return;
            var source=Resources.Load<TextAsset>(Folder+"Lessons");
            if (!source) return;
            var layer=Block(menu,"ProcedurePlayer",Shade,0,0,0,0);
            layer.anchorMin=Vector2.zero;
            layer.anchorMax=Vector2.one;
            layer.offsetMin=layer.offsetMax=Vector2.zero;
            layer.GetComponent<Image>().raycastTarget=true;
            var player=layer.gameObject.AddComponent<ProcedurePlayer>();
            player.font=sample.font;
            player.flow=controller;
            player.lessons=JsonUtility.FromJson<Library>(source.text).lessons;
            var shortcut=player.Key(rail,"OpenDemos","标准演示",130,773,190,64,()=>player.Open(null),true);
            shortcut.image.color=new Color32(15,49,41,160);
            shortcut.GetComponentInChildren<TMP_Text>().color=Color.white;
            layer.gameObject.SetActive(false);
        }

        int Index(string module)
        {
            string key=module switch {
                "TheoryService"=>"Order","TheoryHall"=>"Wipe","TheoryWash"=>"Wash",
                "DeliveryCheck" or "DeliveryIncident" or "FrontService"=>"Serve",
                "TheoryBroth" or "NoodleServing"=>"Basket",
                "FullWorkflow" or "StationAssessment"=>"Serve",
                "ChickenStock"=>"Stock","Dishwashing"=>"Wash","CounterOrder"=>"Order","CleanHall"=>"Wipe",
                _=>null
            };
            return Array.FindIndex(lessons,l=>l.id==key);
        }
        internal bool Supports(string module)=>Index(module)>=0;
        internal void Open(string module)=>OpenLesson(module!=null,module!=null?Index(module):current);

        void OpenLesson(bool fromLearning,int index)
        {
            if (gameObject.activeSelf) return;
            fromTask=fromLearning;
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            if (!speech)
            {
                speech=gameObject.AddComponent<AudioSource>();
                speech.playOnAwake=false;
                speech.ignoreListenerPause=true;
                speech.spatialBlend=0;
                Build();
            }
            target=new RenderTexture(1200,720,24){antiAliasing=2,name="Procedure preview"};
            target.Create();
            screen.texture=target;
            lens=new GameObject("ProcedureCamera").AddComponent<Camera>();
            lens.targetTexture=target;
            lens.orthographic=true;
            lens.cullingMask=1<<31;
            lens.useOcclusionCulling=false;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Paper;
            lens.nearClipPlane=.04f;
            lens.farClipPlane=5;
            lens.depth=-100;
            enter.GetComponentInChildren<TMP_Text>().text=fromTask?"返回任务":"进入练习";
            Select(index);
        }
        void OnDisable()
        {
            ReleaseFilm();
            if (speech){speech.Stop();speech.clip=null;}
            playing=false;
            if (screen) screen.texture=null;
            if (model) {model.SetActive(false); Destroy(model);}
            if (lens){lens.enabled=false;lens.targetTexture=null;Destroy(lens.gameObject);}
            if (target){target.Release();Destroy(target);}
            parts=null;
            clip=null;
        }
        Transform returnParent;
        internal void Review(Transform parent,string id,int chapter)
        {
            int index=Array.FindIndex(lessons,l=>l.id==id);
            if (index<0 || gameObject.activeSelf) return;
            returnParent=transform.parent;
            transform.SetParent(parent,false);
            OpenLesson(true,index);
            enter.GetComponentInChildren<TMP_Text>().text="返回操作记录";
            if (clip) Seek(Span*chapter,true);
        }

        internal void Close()
        {
            gameObject.SetActive(false);
            if (returnParent) transform.SetParent(returnParent,false);
            returnParent=null;
        }
        void Practice()
        {
            Close();
            if (fromTask) return;
            flow.OnClickStartTraining();
            flow.OnSelectModule(Enum.Parse<TrainingModuleId>(lessons[current].module));
        }

        void Select(int index)
        {
            if (index<0 || index>=lessons.Length) return;
            ReleaseFilm();
            current=index;
            AnimationLayout();
            step=-1;
            speech.Stop();
            time=0;
            playing=false;
            var lesson=lessons[index];
            string path=Folder+lesson.id;
            if (model){model.SetActive(false);Destroy(model);}
            var prefab=Resources.Load<GameObject>(path);
            // Get the imported sub-asset without loading other stations.
            var tracks=Resources.LoadAll<AnimationClip>(path);
            if (!prefab || tracks.Length==0)
            {
                clip=null;
                subtitle.text="未加载演示资源，请选择其他课程。";
                return;
            }
            clip=tracks[0];
            model=Instantiate(prefab,new Vector3(402,-402,402),Quaternion.identity);
            foreach(Transform part in model.transform) part.gameObject.layer=31;
            SetupParts();
            var view=model.transform.Find("Framing").localPosition;
            lens.orthographicSize=view.y*.0005f;
            lens.transform.rotation=Quaternion.Euler(view.z,0,0);
            lens.transform.position=model.transform.position+Vector3.up*(view.x*.001f)-lens.transform.forward*2.3f;
            title.text=lesson.title;
            for(int i=0;i<tabs.Length;i++) Mark(tabs[i],i==current);
            for(int i=0;i<steps.Length;i++) steps[i].GetComponentInChildren<TMP_Text>().text=
                $"0{i+1}    "+lesson.steps[i].label;
            SetSpeed(speed);
            Seek(0,true);
        }

        void SetSpeed(int i)
        {
            if (movie && (!movie.isPrepared || !movie.canSetPlaybackSpeed)) return;
            speed=i;
            for(int j=0;j<rates.Length;j++) Mark(rates[j],j==i);
            if (movie){ movie.playbackSpeed=Rate; return; }
            speech.Stop();
            // Time-stretched in advance to retain Mandarin pitch at every speed.
            speech.clip=Resources.Load<AudioClip>(Folder+lessons[current].id+Speeds[i]);
            SoundLabel();
            if (playing) Sync();
        }
        void Sync()
        {
            if (!speech.clip || time>=speech.clip.length*Rate) return;
            speech.timeSamples=Mathf.Clamp(Mathf.RoundToInt(time/Rate*speech.clip.frequency),0,speech.clip.samples-1);
            speech.Play();
        }
        void Seek(float seconds,bool resume)
        {
            if (movie){ SeekFilm(seconds,resume); return; }
            if (!clip) return;
            if (inspect){step=-1;inspect=false;}
            time=Mathf.Clamp(seconds,0,End);
            playing=resume && time<End;
            speech.Stop();
            if (playing) Sync();
            Draw();
        }
        void Toggle()
        {
            if(movie){ToggleFilm();return;}
            Seek(time>=End?0:time,!playing);
        }
        void LateUpdate()
        {
            var kb=Keyboard.current;
            if (kb!=null && kb.escapeKey.wasPressedThisFrame){Close();return;}
            if(movie){TickFilm();return;}
            if (!playing || !clip) return;
            // Use the voice as the clock; muted audio continues to advance on the same timeline.
            if (speech.clip && speech.isPlaying) time=speech.timeSamples*Rate/speech.clip.frequency;
            else time+=Time.unscaledDeltaTime*Rate;
            if (time>=End) {Seek(End,false);return;}
            Draw();
        }
        void Draw()
        {
            clip.SampleAnimation(model,time);
            UpdateShadows();
            slider.SetValueWithoutNotify(time);
            int part=Mathf.Min(2,(int)(time/Span));
            var instruction=lessons[current].steps[part];
            if (step!=part)
            {
                step=part;
                for(int i=0;i<steps.Length;i++) Mark(steps[i],i==step);
                subtitle.text=instruction.voice;
                note.text="操作要点";
                tip.text=instruction.tip;
                counter.text=$"步骤   {part+1} / 3";
            }
            clock.SetText(time<10?"00:0{0}  /  00:18":"00:{0}  /  00:18",Mathf.FloorToInt(time));
            play.text=playing?"暂停":time>=End?"再看一次":"继续";
        }
    }
}
