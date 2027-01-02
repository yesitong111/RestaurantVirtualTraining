using UnityEngine;using UnityEngine.UI;using TMPro;using System.Linq;using RestaurantVirtualTraining.UI.TrainingApp;
using UnityEngine.EventSystems;
Button Find(string id)=>GameObject.Find(id).GetComponent<Button>();
void Click(string id)=>Find(id).onClick.Invoke();
var flow=Object.FindAnyObjectByType<TrainingAppFlowController>();
if (flow.CurrentScreen.ToString()!="MainMenu") return "Run from main menu";
Click("OpenDemos");
var panel=GameObject.Find("ProcedurePlayer");
var speech=panel.GetComponent<AudioSource>();
var seek=GameObject.Find("DemoSeek").GetComponent<Slider>();
var screen=panel.GetComponentInChildren<RawImage>();
var file="Temp/AcceptanceDemo.tsv";
System.IO.File.WriteAllText(file,"");
void Pass(string id,string name,string expected,string result) =>
    System.IO.File.AppendAllText(file,$"实操演示\t{id}\t{name}\t{expected}\t{result}\tPASS\n");
int tracks=0, jumps=0, inspected=0;
float deviation=0;
foreach (var id in new[]{"Place","Order","Serve","Clear","Wipe","Stock","Basket","Wash","Sort"})
{
    Click("Demo"+id);
    var clip=Resources.LoadAll<AnimationClip>("Procedure/"+id).Single();
    if (clip.length!=18 || clip.frameRate!=30 || !speech.isPlaying) return id+" animation";
    Click("DemoPlay");
    seek.value=7.25f;
    foreach(var rate in new[]{50,75,100,150,200})
    {
        Click("Rate"+rate);
        var voice=speech.clip;
        if (!voice || voice.name!=id+rate || speech.isPlaying || seek.value!=7.25f) return id+" paused @ "+rate;
        float delta=Mathf.Abs(voice.length-1800f/rate);
        deviation=Mathf.Max(deviation,delta);
        if (delta>.12f) return id+" length "+voice.length;
        var data=new float[voice.samples*voice.channels];
        if (!voice.GetData(data,0)) return voice.name+" decode";
        for(int k=0;k<3;k++){
            float peak=0;
            for(int j=k*data.Length/3;j<(k+1)*data.Length/3;j++) peak=Mathf.Max(peak,Mathf.Abs(data[j]));
            if(peak<.025f) return voice.name+" silent part "+k;
        }
        tracks++;
    }
    Click("Rate100");
    Click("DemoPlay");
    if (!speech.isPlaying || Mathf.Abs(speech.time-7.25f)>.2f) return id+" sync "+speech.time;
    foreach(var j in new[]{2,0,1})
    {
        Click("Step"+j);
        if (seek.value!=j*6 || !speech.isPlaying || Mathf.Abs(speech.time-j*6)>.2f) return id+" chapter "+j;
        Pass(id,"章节跳转 "+(j+1),"时间轴与语音定位到 "+j*6+" 秒",$"时间轴 {seek.value} 秒，语音 {speech.time:F2} 秒");
        jumps++;
    }
    Canvas.ForceUpdateCanvases();
    var evt=new PointerEventData(EventSystem.current);
    evt.position=RectTransformUtility.WorldToScreenPoint(null,screen.rectTransform.TransformPoint(screen.rectTransform.rect.center));
    ExecuteEvents.Execute(screen.gameObject,evt,ExecuteEvents.pointerClickHandler);
    if (speech.isPlaying || seek.value!=6 || Find("DemoPlay").GetComponentInChildren<TMP_Text>().text!="继续") return id+" inspect";
    Pass(id,"点击器具","暂停并显示继续按钮","已暂停，按钮为继续");
    inspected++;
    Click("DemoReplay");
    if (!speech.isPlaying || seek.value!=0) return id+" replay";
    seek.value=18;
    if (speech.isPlaying) return id+" end";
}
Click("Narration");
if(!speech.mute) return "mute";
Click("Narration");
Click("CloseDemo");
if(panel.activeSelf || speech.clip || screen.texture || flow.CurrentScreen.ToString()!="MainMenu") return "close";
return "PASS 9 animations, "+tracks+" audio tracks, "+jumps+" chapter jumps, "+inspected+" inspections, pause/seek/resume/replay/end/mute/close. Max decoded duration difference "+deviation+"s";
