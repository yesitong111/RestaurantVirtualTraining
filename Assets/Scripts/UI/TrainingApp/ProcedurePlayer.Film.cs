using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using static RestaurantVirtualTraining.UI.TrainingApp.TrainingView;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    internal sealed partial class ProcedurePlayer
    {
        [Serializable] sealed class Film
        {
            public string id="", lesson="", title="";
            public bool published=false;
            public float second=0, third=0;
        }
        [Serializable] sealed class Catalog { public Film[] items=null; }
        Button animationTab, filmTab;
        TMP_Text modeHint,stepHint;
        VideoPlayer movie;
        Film film;
        float returnTime,deadline;
        bool returnPlaying,completed;
        int displaySecond;

        static string VideoRoot => System.Environment.GetEnvironmentVariable("PINGGE_VIDEO_ROOT") ??
            Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),"PinggeTraining","Videos");

        // Only read the local published entry. Do not queue network requests at startup.
        Film Published(out string path)
        {
            path=null;
            try
            {
                string index=Path.Combine(VideoRoot,"catalog.json");
                if (!File.Exists(index)) return null;
                using var input=new FileStream(index,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
                using var reader=new StreamReader(input);
                var items=JsonUtility.FromJson<Catalog>(reader.ReadToEnd())?.items;
                if (items==null) return null;
                foreach (var item in items)
                {
                    if (item==null || !item.published || item.lesson!=lessons[current].id ||
                        !Guid.TryParseExact(item.id,"N",out var key)) continue;
                    path=Path.Combine(VideoRoot,key.ToString("N")+".mp4");
                    if (File.Exists(path)) return item;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { }
            return null;
        }

        void AnimationLayout()
        {
            lens.enabled=true;
            slider.maxValue=End;
            slider.interactable=true;
            screen.gameObject.SetActive(true);
            screen.texture=target;
            screen.raycastTarget=true;
            Place(screen.transform,342,140,1040,624);
            foreach(var b in steps) b.interactable=true;
            foreach(var b in rates) b.interactable=true;
            Mark(animationTab,true);
            Mark(filmTab,false);
            bool available=Published(out _)!=null;
            filmTab.gameObject.SetActive(lessons[current].film || available);
            filmTab.GetComponentInChildren<TMP_Text>().text=available?"门店实拍":"实拍待发布";
            modeHint.text="点击器具查看用途    /    演示不计分";
            stepHint.text="点击步骤可从该处回看";
        }

        void OpenFilm()
        {
            if (movie || !clip) return;
            film=Published(out string path);
            if (film==null)
            {
                modeHint.text="本课暂无可用实拍，可继续观看动画";
                return;
            }
            returnTime=time;
            returnPlaying=playing;
            playing=inspect=completed=false;
            speech.Stop();
            lens.enabled=false;
            screen.gameObject.SetActive(false);
            screen.raycastTarget=false;
            Mark(animationTab,false);
            Mark(filmTab,true);
            filmTab.GetComponentInChildren<TMP_Text>().text="门店实拍";
            modeHint.text="正在打开门店实拍…";
            subtitle.text=film.title;
            counter.text="操作顺序";
            stepHint.text="实拍播放不计分";
            tip.text="等待视频就绪";
            note.text="门店实拍";
            slider.interactable=false;
            slider.SetValueWithoutNotify(0);
            foreach(var b in steps){b.interactable=false;Mark(b,false);}
            foreach(var b in rates)b.interactable=false;
            play.text="准备中";
            clock.text="--:--";
            sound.text="原声";
            movie=gameObject.AddComponent<VideoPlayer>();
            movie.playOnAwake=false;
            movie.isLooping=false;
            // Keep instructional frames in order even when the editor is in the background.
            movie.skipOnDrop=false;
            movie.renderMode=VideoRenderMode.APIOnly;
            movie.audioOutputMode=VideoAudioOutputMode.Direct;
            movie.source=VideoSource.Url;
            movie.url=new Uri(path).AbsoluteUri;
            movie.prepareCompleted+=FilmReady;
            movie.errorReceived+=FilmError;
            movie.loopPointReached+=FilmEnd;
            deadline=Time.realtimeSinceStartup+12f;
            movie.Prepare();
        }

        void FilmReady(VideoPlayer player)
        {
            if (player!=movie) return;
            if (player.width==0 || player.height==0 || !(player.length>0 && player.length<86400))
            { FilmError(player,"");return; }
            float scale=Mathf.Min(1040f/player.width,624f/player.height);
            float width=player.width*scale,height=player.height*scale;
            Place(screen.transform,342+(1040-width)/2,140+(624-height)/2,width,height);
            screen.texture=player.texture;
            screen.gameObject.SetActive(true);
            if (player.audioTrackCount>0) player.SetDirectAudioMute(0,speech.mute);
            SoundLabel();
            slider.maxValue=(float)player.length;
            slider.interactable=player.canSetTime;
            if (!(film.second>0 && film.third>film.second && film.third<player.length)) film.second=film.third=0;
            foreach(var b in steps) b.interactable=film.second>0 && player.canSetTime;
            foreach(var b in rates) b.interactable=player.canSetPlaybackSpeed;
            if (player.canSetPlaybackSpeed) player.playbackSpeed=Rate;
            else for(int j=0;j<rates.Length;j++)Mark(rates[j],Speeds[j]==100);
            stepHint.text=film.second>0?"点击步骤可从该处回看":"整段实拍，未标记分段";
            modeHint.text="可随时切回动画    /    观看不计分";
            step=displaySecond=-1;
            player.Play();
            playing=true;
            FilmProgress(0);
        }
        void ToggleAudio()
        {
            if (movie && (!movie.isPrepared || movie.audioTrackCount==0)) return;
            speech.mute=!speech.mute;
            if (movie && movie.isPrepared && movie.audioTrackCount>0)
                movie.SetDirectAudioMute(0,speech.mute);
            SoundLabel();
        }
        float Chapter(int i)=>!movie?i*Span:i==0?0:i==1?film.second:film.third;
        void ToggleFilm()
        {
            if (!movie.isPrepared) return;
            if (completed){SeekFilm(0,true);return;}
            if (playing) movie.Pause(); else movie.Play();
            playing=!playing;
            play.text=playing?"暂停":"继续";
        }
        void SeekFilm(float seconds,bool resume)
        {
            if (!movie.isPrepared || !movie.canSetTime) return;
            completed=seconds>=slider.maxValue;
            playing=resume && !completed;
            if (!playing) movie.Pause();
            movie.time=Mathf.Clamp(seconds,0,Mathf.Max(0,slider.maxValue-.04f));
            if (playing) movie.Play();
            FilmProgress(seconds);
        }
        void FilmProgress(float seconds)
        {
            slider.SetValueWithoutNotify(seconds);
            play.text=playing?"暂停":completed?"再看一次":"继续";
            int whole=(int)seconds;
            if (displaySecond!=whole)
            {
                displaySecond=whole;
                clock.text=$"{whole/60:00}:{whole%60:00} / {(int)slider.maxValue/60:00}:{(int)slider.maxValue%60:00}";
            }
            int part=film.second<=0?-2:seconds<film.second?0:seconds<film.third?1:2;
            if (step==part) return;
            step=part;
            for(int i=0;i<steps.Length;i++) Mark(steps[i],i==part);
            counter.text=part<0?"操作顺序":$"步骤   {part+1} / 3";
            note.text=part<0?"观看提示":"操作要点";
            tip.text=part<0?"对照右侧顺序观察动作。切回动画可逐步练习。":lessons[current].steps[part].tip;
        }
        void TickFilm()
        {
            if (!movie.isPrepared)
            {
                if (Time.realtimeSinceStartup>deadline) FilmError(movie,"");
                return;
            }
            if (screen.texture!=movie.texture) screen.texture=movie.texture;
            if (playing) FilmProgress((float)Math.Max(movie.time,0));
        }
        void FilmEnd(VideoPlayer player)
        {
            if (player!=movie) return;
            completed=true;
            playing=false;
            FilmProgress(slider.maxValue);
        }
        void FilmError(VideoPlayer player,string reason)
        {
            if (player!=movie) return;
            BackToAnimation();
            modeHint.text="实拍无法播放，已返回动画示范";
        }
        void BackToAnimation()
        {
            if (!movie) return;
            ReleaseFilm();
            AnimationLayout();
            playing=false;
            step=-1;
            SetSpeed(speed);
            Seek(returnTime,returnPlaying);
        }
        void ReleaseFilm()
        {
            if (!movie) return;
            movie.prepareCompleted-=FilmReady;
            movie.errorReceived-=FilmError;
            movie.loopPointReached-=FilmEnd;
            movie.Stop();
            Destroy(movie);
            movie=null;
            film=null;
        }
    }
}
