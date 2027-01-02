#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // The normal player has no benchmark object or automatic interactions.
    internal sealed class WindowsAcceptance : MonoBehaviour
    {
        private const string Flag = "-trainingAcceptance";
        private static readonly string[] Lessons = {
            "Place","Order","Serve","Clear","Wipe","Stock","Basket","Wash","Sort"
        };
        private string output;
        private int errors;
        private TrainingAppFlowController flow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            if (Array.IndexOf(System.Environment.GetCommandLineArgs(), Flag) < 0) return;
            Application.runInBackground = true;
            var probe = new GameObject("Windows acceptance").AddComponent<WindowsAcceptance>();
            DontDestroyOnLoad(probe);
            probe.output = Path.Combine(Application.persistentDataPath,"Acceptance");
            Directory.CreateDirectory(probe.output);
            Application.logMessageReceived += probe.CountErrors;
        }

        private void CountErrors(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors++;
        }

        private void Record(string file, string text)
        {
            File.AppendAllText(Path.Combine(output,file),text+System.Environment.NewLine);
        }

        private static void Click(string id)
        {
            GameObject.Find(id).GetComponent<Button>().onClick.Invoke();
        }

        private IEnumerator Start()
        {
            yield return new WaitForEndOfFrame();
            flow = FindAnyObjectByType<TrainingAppFlowController>();
            Record("run.txt",$"FirstFrame {Time.realtimeSinceStartup:F4} {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}");
            if (!flow || flow.CurrentScreen != TrainingUiScreen.MainMenu || !GameObject.Find("EmployeeAccount"))
            {
                Record("run.txt","FAIL main menu");
                Application.Quit(1);
                yield break;
            }
            Record("performance.csv","case,frames,seconds,mean_fps,transition_ms");
            yield return Sample("MainMenu",0);
            Click("OpenDemos");
            foreach (string lesson in Lessons)
            {
                float start = Time.realtimeSinceStartup;
                Click("Demo"+lesson);
                yield return Sample(lesson,start);
            }
            Click("CloseDemo");
            foreach (var module in new[]{TrainingModuleId.CleanHall,TrainingModuleId.CloseStore})
            {
                float start = Time.realtimeSinceStartup;
                flow.OnClickStartTraining();
                flow.OnSelectModule(module);
                if (!flow.IsSessionActive || !FindAnyObjectByType<ClosingShift>().Next) errors++;
                yield return Sample(module.ToString(),start);
                flow.OnClickBackToMainMenu();
            }
            float loadStart = Time.realtimeSinceStartup;
            var scene = SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return scene;
            yield return new WaitForEndOfFrame();
            flow = FindAnyObjectByType<TrainingAppFlowController>();
            float load = Time.realtimeSinceStartup-loadStart;
            Record("run.txt",FormattableString.Invariant($"ReloadSeconds {load:F4}"));
            if (!flow || flow.CurrentScreen!=TrainingUiScreen.MainMenu || load>12) errors++;
            Record("run.txt",$"Errors {errors}");
            Application.Quit(errors==0?0:1);
        }

        private IEnumerator Sample(string id, float start)
        {
            yield return new WaitForEndOfFrame();
            float transition = start==0 ? 0 : 1000*(Time.realtimeSinceStartup-start);
            yield return new WaitForSecondsRealtime(.5f);
            int frame = Time.frameCount;
            float begin = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup-begin<3f) yield return null;
            float seconds = Time.realtimeSinceStartup-begin;
            int frames = Time.frameCount-frame;
            float fps = frames/seconds;
            if (fps<30) errors++;
            Record("performance.csv",FormattableString.Invariant($"{id},{frames},{seconds:F4},{fps:F2},{transition:F2}"));
        }

        private void OnDestroy() => Application.logMessageReceived -= CountErrors;
    }
}
#endif
