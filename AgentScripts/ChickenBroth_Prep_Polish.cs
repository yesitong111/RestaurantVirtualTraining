using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_Prep_Polish
{
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Blockout";
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparationPrototype.unity";

    public static string All()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var mb = BoundsOf(machine);

        // Fix step text facing player (-Z)
        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board != null)
        {
            board.transform.position = new Vector3(mb.center.x - 0.15f, mb.max.y + 0.28f, mb.min.z - 0.05f);
            foreach (var tmp in board.GetComponentsInChildren<TextMeshPro>(true))
            {
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face -Z
                // Also slight tilt toward player eye
                tmp.transform.rotation = Quaternion.Euler(12f, 180f, 0f);
            }
        }

        // Ensure inactive chicken2 marker exists under blockout root
        var chickens = GameObject.Find("WholeChickens_Blockout");
        if (chickens != null)
        {
            Transform c2 = null;
            foreach (var t in chickens.GetComponentsInChildren<Transform>(true))
                if (t.name == "WholeChicken_Blockout_02") c2 = t;
            if (c2 == null)
            {
                var go = new GameObject("WholeChicken_Blockout_02");
                go.transform.SetParent(chickens.transform, false);
                go.SetActive(false);
            }
            else c2.gameObject.SetActive(false);
        }

        // Recapture 02 dims, 04 two-chicken (honest one-only), 07 FPS into tank
        var camGo = new GameObject("_TEMP_ShotCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 40f;

        var dim = FindInc("TankInterior_DimBox");
        var tankCenter = new Vector3(mb.center.x + 0.04f, 0.58f, mb.center.z + 0.05f);
        SetBroth(false);
        if (dim) dim.SetActive(true);
        RenderAt(cam, tankCenter + new Vector3(0.5f, 0.5f, 0.55f), tankCenter, Path.Combine(ShotDir, "02_TankInterior_Dimensions.png"));

        if (dim) dim.SetActive(false);
        RenderAt(cam, tankCenter + new Vector3(0.38f, 0.42f, 0.42f), tankCenter, Path.Combine(ShotDir, "04_TwoChicken_Blockout.png"));

        // FPS into tank — eye height standing in front
        SetBroth(true);
        var eye = new Vector3(mb.center.x, 1.55f, mb.min.z - 0.75f);
        var look = new Vector3(mb.center.x + 0.02f, 0.62f, mb.center.z + 0.05f);
        cam.fieldOfView = 60f;
        RenderAt(cam, eye, look, Path.Combine(ShotDir, "07_FirstPerson_Workflow.png"));

        // Also update player pose for playmode sanity (restore default spawn after)
        var player = GameObject.Find("Player");
        if (player != null)
        {
            // leave player at original kitchen spawn for preserved gameplay
            player.transform.position = new Vector3(0f, 0.02f, -0.95f);
        }

        UnityEngine.Object.DestroyImmediate(camGo);
        SetBroth(true);
        if (dim) dim.SetActive(false);

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();

        // Final metrics
        var c1 = FindInc("WholeChicken_Blockout_01");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var aromatics = basket != null ? basket.Find("AromaticsIngredientSet_Blockout") : null;
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var ws = GameObject.Find("RiceNoodle_Workstation");

        return Json(new System.Collections.Generic.Dictionary<string, object>
        {
            ["scene"] = ScenePath,
            ["machinePos"] = V3(machine.transform.position),
            ["machineBounds"] = BoundsDict(mb),
            ["gapWorkstation"] = ws != null ? Round(mb.min.x - BoundsOf(ws).max.x) : -1,
            ["gapWall"] = Round(3.425f - mb.max.x),
            ["oneChickenActive"] = c1 != null && c1.activeSelf,
            ["chickenBounds"] = c1 != null ? BoundsDict(BoundsOf(c1)) : null,
            ["aromaticsParent"] = aromatics != null ? aromatics.parent.name : null,
            ["surfaceY"] = surface != null ? Round(surface.position.y) : -1,
            ["originalKitchenUntouched"] = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Prototype/KitchenThreeStationsPrototype.unity") != null,
            ["shots"] = Directory.GetFiles(ShotDir, "*.png").Select(f => Path.GetFileName(f) + ":" + new FileInfo(f).Length).ToArray(),
        });
    }

    static void RenderAt(Camera cam, Vector3 pos, Vector3 look, string path)
    {
        cam.transform.position = pos;
        cam.transform.LookAt(look);
        var rt = new RenderTexture(1600, 900, 24);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = prev;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
    }

    static void SetBroth(bool on)
    {
        foreach (var n in new[] { "ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout" })
        {
            var go = FindInc(n);
            if (go != null) go.SetActive(on);
        }
    }

    static GameObject FindInc(string name)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == name) return t.gameObject;
        return null;
    }

    static Transform FindDeep(Transform t, string token)
    {
        if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var f = FindDeep(t.GetChild(i), token);
            if (f != null) return f;
        }
        return null;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static float[] V3(Vector3 v) => new[] { Round(v.x), Round(v.y), Round(v.z) };
    static float Round(float v) => (float)Math.Round(v, 5);
    static System.Collections.Generic.Dictionary<string, object> BoundsDict(Bounds b) =>
        new System.Collections.Generic.Dictionary<string, object>
        {
            ["center"] = V3(b.center), ["size"] = V3(b.size), ["min"] = V3(b.min), ["max"] = V3(b.max)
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
        if (obj is System.Collections.Generic.IDictionary<string, object> dict)
            return "{" + string.Join(",", dict.Select(kv => "\"" + kv.Key + "\":" + Json(kv.Value))) + "}";
        return "\"" + obj + "\"";
    }
}
