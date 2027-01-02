// Unity CLI script eval, integrated scene in Play Mode at main menu.
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;
using System.IO;
using RestaurantVirtualTraining.UI.TrainingApp;

var flow=UnityEngine.Object.FindAnyObjectByType<TrainingAppFlowController>();
if (!flow || flow.CurrentScreen.ToString()!="MainMenu") return "Start at main menu";
const string output="Temp/TrainingPerformance.csv";
var ids=new[]{"MainMenu","OpenSettings","Btn_StartTraining","DemoPlace","DemoOrder","DemoServe",
    "DemoClear","DemoWipe","DemoStock","DemoBasket","DemoWash","DemoSort"};
void Click(string id)=>GameObject.Find(id).GetComponent<Button>().onClick.Invoke();
IEnumerator Measure()
{
    File.WriteAllText(output,"case,frames,seconds,mean_fps,open_ms\n");
    foreach(var id in ids)
    {
        if(id=="DemoPlace") Click("OpenDemos");
        float start=Time.realtimeSinceStartup;
        if(id!="MainMenu") Click(id);
        yield return new WaitForEndOfFrame();
        float openMs=(Time.realtimeSinceStartup-start)*1000;
        yield return new WaitForSecondsRealtime(.5f);
        int first=Time.frameCount;
        start=Time.realtimeSinceStartup;
        while(Time.realtimeSinceStartup-start<2f) yield return null;
        float seconds=Time.realtimeSinceStartup-start;
        int frames=Time.frameCount-first;
        File.AppendAllText(output,FormattableString.Invariant(
            $"{id},{frames},{seconds:F4},{frames/seconds:F2},{openMs:F2}\n"));
        if(id=="OpenSettings") Click("CloseSettings");
        if(id=="Btn_StartTraining") Click("Btn_Module_Back");
    }
    Click("CloseDemo");
}
flow.StartCoroutine(Measure());
return "Collecting 12 samples in "+output;
