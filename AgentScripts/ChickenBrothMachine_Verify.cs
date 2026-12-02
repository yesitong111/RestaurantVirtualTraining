using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class ChickenBrothMachine_Verify
{
    const string PrefabPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab";
    const string ScenePath = "Assets/Scenes/Tests/ChickenBrothMachine_Import_Test.unity";

    public static string FixRootNameAndSamplePlay()
    {
        // Rename prefab root to ChickenBrothMachine_Root
        var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        contents.name = "ChickenBrothMachine_Root";
        PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var inst = GameObject.Find("ChickenBrothMachine");
        if (inst == null)
        {
            // Prefab instance may have been renamed with root
            inst = GameObject.Find("ChickenBrothMachine_Root");
        }

        // Ensure scene instance exists and is linked
        if (inst == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            inst = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            inst.name = "ChickenBrothMachine";
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        // Material slot audit
        var slotAudit = new List<object>();
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            slotAudit.Add(new Dictionary<string, object>
            {
                ["renderer"] = r.name,
                ["materials"] = r.sharedMaterials.Select(m => m != null ? m.name : "NULL").ToArray(),
                ["shadowCasting"] = r.shadowCastingMode.ToString(),
            });
        }

        // Button_Metal presence
        bool hasButtonMetal = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_Button_Metal.mat") != null;

        // Enter play mode and sample frames
        if (!EditorApplication.isPlaying)
            throw new Exception("Call SamplePlay separately after entering play mode");

        return "use SamplePlay";
    }

    public static string OpenScene()
    {
        var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        contents.name = "ChickenBrothMachine_Root";
        PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Rebind scene instance name
        var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in all)
        {
            if (t.parent == null && (t.name.Contains("ChickenBroth") || PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) != null))
            {
                var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                if (src != null && AssetDatabase.GetAssetPath(src) == PrefabPath)
                    t.name = "ChickenBrothMachine";
            }
        }
        EditorSceneManager.SaveOpenScenes();

        var inst = GameObject.Find("ChickenBrothMachine");
        var matsUsed = inst.GetComponentsInChildren<Renderer>(true)
            .SelectMany(r => r.sharedMaterials)
            .Where(m => m != null)
            .Select(m => m.name)
            .Distinct()
            .OrderBy(n => n)
            .ToArray();

        var perforated = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_PerforatedTray.mat");
        var basket = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_BasketFineMesh.mat");
        var indicator = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_Indicator.mat");

        return Json(new Dictionary<string, object>
        {
            ["prefabRootName"] = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).name,
            ["sceneInstance"] = inst != null ? inst.name : null,
            ["materialsUsedOnInstance"] = matsUsed,
            ["perforatedAlphaClip"] = perforated != null && perforated.IsKeywordEnabled("_ALPHATEST_ON"),
            ["perforatedCutoff"] = perforated != null ? perforated.GetFloat("_Cutoff") : -1,
            ["basketAlphaClip"] = basket != null && basket.IsKeywordEnabled("_ALPHATEST_ON"),
            ["indicatorEmission"] = indicator != null ? new float[] {
                indicator.GetColor("_EmissionColor").r,
                indicator.GetColor("_EmissionColor").g,
                indicator.GetColor("_EmissionColor").b
            } : null,
            ["bounds"] = BoundsOf(inst),
            ["rootTransform"] = new Dictionary<string, object>
            {
                ["pos"] = V3(inst.transform.position),
                ["rot"] = V3(inst.transform.eulerAngles),
                ["scale"] = V3(inst.transform.localScale),
            },
            ["axisCorrectionPresent"] = inst.transform.Find("AxisCorrection") != null,
        });
    }

    public static string SamplePlay()
    {
        // Must already be in play mode
        if (!Application.isPlaying)
            return "{\"error\":\"not playing\"}";

        var frames = new List<object>();
        float start = Time.realtimeSinceStartup;
        int startFrame = Time.frameCount;

        // Wait ~1s worth via busy sample using EditorApplication.timeSinceStartup externally;
        // Here we just capture instantaneous stats once after a short wait loop.
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < 0.5f) { }

        var urp = GraphicsSettings.currentRenderPipeline;
        int tris = 0, batches = 0, setPass = 0;
        // UnityStats via reflection
        var statsType = Type.GetType("UnityEditor.UnityStats,UnityEditor.dll");
        if (statsType != null)
        {
            object Batches() => statsType.GetProperty("batches")?.GetValue(null);
            object SetPass() => statsType.GetProperty("setPassCalls")?.GetValue(null);
            object Tris() => statsType.GetProperty("triangles")?.GetValue(null);
            object Fps() => statsType.GetProperty("fps")?.GetValue(null);
            frames.Add(new Dictionary<string, object>
            {
                ["batches"] = Batches(),
                ["setPassCalls"] = SetPass(),
                ["triangles"] = Tris(),
                ["fps"] = Fps(),
                ["frameCountDelta"] = Time.frameCount - startFrame,
                ["dt"] = Time.realtimeSinceStartup - start,
            });
        }

        return Json(new Dictionary<string, object>
        {
            ["playing"] = true,
            ["timeScale"] = Time.timeScale,
            ["samples"] = frames,
            ["screen"] = new float[] { Screen.width, Screen.height },
        });
    }

    static Dictionary<string, object> BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return new Dictionary<string, object>
        {
            ["size"] = V3(b.size),
            ["min"] = V3(b.min),
            ["max"] = V3(b.max),
            ["center"] = V3(b.center),
        };
    }

    static float[] V3(Vector3 v) => new[] {
        (float)Math.Round(v.x, 5), (float)Math.Round(v.y, 5), (float)Math.Round(v.z, 5)
    };

    static string Json(object obj)
    {
        if (obj == null) return "null";
        if (obj is string s) return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        if (obj is bool b) return b ? "true" : "false";
        if (obj is int or long or float or double)
            return Convert.ToString(obj, System.Globalization.CultureInfo.InvariantCulture);
        if (obj is float[] fa)
            return "[" + string.Join(",", fa.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";
        if (obj is string[] sa)
            return "[" + string.Join(",", sa.Select(x => "\"" + x + "\"")) + "]";
        if (obj is IDictionary<string, object> dict)
            return "{" + string.Join(",", dict.Select(kv => "\"" + kv.Key + "\":" + Json(kv.Value))) + "}";
        if (obj is System.Collections.IEnumerable en && obj is not string)
        {
            var items = new List<string>();
            foreach (var it in en) items.Add(Json(it));
            return "[" + string.Join(",", items) + "]";
        }
        return "\"" + obj + "\"";
    }
}
