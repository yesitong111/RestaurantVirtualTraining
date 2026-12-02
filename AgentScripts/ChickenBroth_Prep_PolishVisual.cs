using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_Prep_PolishVisual
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var tank = FindDeep(machine.transform, "CookingTank");
        var ws = GameObject.Find("RiceNoodle_Workstation");

        // Measure workstation cooktop-ish plane: renderers near Y=0.84
        float wsPlane = 0.84f;
        if (ws != null)
        {
            var ys = new List<float>();
            foreach (var r in ws.GetComponentsInChildren<Renderer>())
            {
                float top = r.bounds.max.y;
                if (top > 0.75f && top < 0.95f) ys.Add(top);
            }
            if (ys.Count > 5) wsPlane = ys.Average();
        }

        float rim = MeasureRim(FindDeep(machine.transform, "part_10"));
        var compare = new Dictionary<string, object>
        {
            ["workstationPlaneY"] = Round(wsPlane),
            ["chickenRimY"] = Round(rim),
            ["delta"] = Round(rim - wsPlane),
        };

        // Raise chicken so it reads above broth surface
        var c1 = FindInc("WholeChicken_Blockout_01");
        var surf = FindInc("ChickenBrothSurface_Blockout");
        var vol = FindInc("ChickenBrothVolume_Blockout");
        float surfY = surf != null ? surf.transform.position.y : 0.76f;
        if (c1 != null)
        {
            var b = BoundsOf(c1);
            float targetMax = surfY + 0.035f; // breast peeks above
            float dy = targetMax - b.max.y;
            c1.transform.position += new Vector3(0f, dy, 0f);
            // keep above floor
            b = BoundsOf(c1);
            float floorY = vol != null ? BoundsOf(vol).min.y : b.min.y;
            if (b.min.y < floorY + 0.002f)
                c1.transform.position += new Vector3(0f, floorY + 0.003f - b.min.y, 0f);
        }

        // Make broth more transparent so chicken/basket readable
        var brothMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        if (brothMat != null)
        {
            brothMat.SetColor("_BaseColor", new Color(0.86f, 0.72f, 0.35f, 0.55f));
            EditorUtility.SetDirty(brothMat);
        }

        // Ensure broth world rotation stays identity (un-skew if parent warped it)
        if (vol != null)
        {
            var p = vol.transform.position;
            var s = vol.transform.lossyScale;
            // Re-assert world axis alignment by temporary unparent
            var parent = vol.transform.parent;
            vol.transform.SetParent(null, true);
            vol.transform.rotation = Quaternion.identity;
            // lossy scale may have changed — rebuild scale from current bounds intent
            var vb = BoundsOf(vol);
            // keep current world size roughly
            vol.transform.localScale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            vol.transform.position = p;
            vol.transform.SetParent(parent, true);
        }
        if (surf != null)
        {
            var parent = surf.transform.parent;
            var p = surf.transform.position;
            surf.transform.SetParent(null, true);
            surf.transform.rotation = Quaternion.identity;
            surf.transform.position = p;
            surf.transform.SetParent(parent, true);
        }

        // Facing debug arrows refresh
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        var oldA = GameObject.Find("_TEMP_FacingArrows");
        if (oldA) UnityEngine.Object.DestroyImmediate(oldA);
        var arrows = new GameObject("_TEMP_FacingArrows");
        arrows.transform.SetParent(temp != null ? temp.transform : null, false);
        var mb = BoundsOf(machine);
        MakeArrow(arrows.transform, "ActualFront_RED", Color.red, mb.center + Vector3.up * 1.1f, Vector3.back); // after fix, actual = -Z
        MakeArrow(arrows.transform, "TargetFront_BLUE", Color.blue, mb.center + Vector3.up * 1.25f, Vector3.back);
        arrows.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Recapture visuals
        Capture(machine, arrows);

        var b1 = c1 != null ? BoundsOf(c1) : default;
        return Json(new Dictionary<string, object>
        {
            ["workSurfaceCompare"] = compare,
            ["chickenBounds"] = c1 != null ? BoundsDict(b1) : null,
            ["chickenMaxY"] = c1 != null ? Round(b1.max.y) : -1,
            ["surfY"] = Round(surfY),
            ["shots"] = Directory.GetFiles(ShotDir, "*.png").Select(f => Path.GetFileName(f) + ":" + new FileInfo(f).Length).ToArray(),
            ["console"] = CountConsole(),
        });
    }

    static void Capture(GameObject machine, GameObject arrows)
    {
        var mb = BoundsOf(machine);
        var camGo = new GameObject("_TEMP_ShotCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
        var steps = GameObject.Find("WorkflowSteps_Blockout");
        if (steps) steps.SetActive(false);
        var c1 = FindInc("WholeChicken_Blockout_01");
        var tankCenter = c1 != null ? BoundsOf(c1).center : mb.center + Vector3.up * 0.7f;

        void Shot(Vector3 pos, Vector3 look, float fov, string file)
        {
            cam.fieldOfView = fov; cam.transform.position = pos; cam.transform.LookAt(look);
            var rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(ShotDir, file), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        }

        Shot(new Vector3(1.4f, 6.5f, -0.15f), new Vector3(1.5f, 0f, 0.05f), 35f, "01_FourStations_TopDown.png");
        Shot(new Vector3(mb.center.x, 1.45f, mb.min.z - 1.65f), new Vector3(mb.center.x, 0.8f, mb.center.z), 45f, "02_ChickenMachine_FrontOrientation.png");
        // Side alignment at cooktop height
        Shot(new Vector3(mb.min.x - 2.2f, 0.95f, mb.center.z - 0.1f), new Vector3(2.2f, 0.84f, 0.05f), 35f, "03_ChickenMachine_WorkSurface_Alignment.png");
        Shot(tankCenter + new Vector3(0.55f, 0.45f, -0.55f), tankCenter, 45f, "04_TankInterior_Broth_Alignment.png");
        Shot(tankCenter + new Vector3(0.35f, 0.3f, -0.35f), tankCenter, 45f, "05_WholeChicken_Position.png");
        Shot(new Vector3(mb.center.x, 1.58f, mb.min.z - 0.95f), new Vector3(mb.center.x, 0.82f, mb.center.z), 60f, "06_Player_FirstPerson_View.png");
        if (steps) steps.SetActive(true);
        Shot(new Vector3(1.55f, 1.85f, -2.6f), new Vector3(1.8f, 0.85f, 0.05f), 50f, "07_Scale_Comparison.png");
        if (arrows)
        {
            arrows.SetActive(true); if (steps) steps.SetActive(false);
            Shot(new Vector3(mb.center.x, 1.75f, mb.min.z - 1.55f), mb.center + Vector3.up * 0.95f, 45f, "00_FacingArrows_Debug.png");
            arrows.SetActive(false);
        }
        if (steps) steps.SetActive(true);
        UnityEngine.Object.DestroyImmediate(camGo);
        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
    }

    static void MakeArrow(Transform parent, string name, Color c, Vector3 pos, Vector3 dir)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name; UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, true);
        go.transform.position = pos; go.transform.up = dir.normalized;
        go.transform.localScale = new Vector3(0.04f, 0.2f, 0.04f);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetColor("_BaseColor", c);
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static float MeasureRim(Transform part10)
    {
        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y);
        float band = yMin + (yMax - yMin) * 0.88f;
        var rim = verts.Where(v => v.y >= band).Select(v => v.y).OrderBy(y => y).ToList();
        return rim.Skip(rim.Count / 10).Take(Mathf.Max(1, rim.Count * 8 / 10)).Average();
    }

    static Dictionary<string, object> CountConsole()
    {
        try
        {
            var t = Type.GetType("UnityEditor.LogEntries,UnityEditor.dll");
            var m = t.GetMethod("GetCountsByType", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            object[] a = { 0, 0, 0 }; m.Invoke(null, a);
            return new Dictionary<string, object> { ["errors"] = a[0], ["warnings"] = a[1] };
        }
        catch { return new Dictionary<string, object> { ["available"] = false }; }
    }

    static Transform FindDeep(Transform t, string token)
    {
        if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return t;
        for (int i = 0; i < t.childCount; i++) { var f = FindDeep(t.GetChild(i), token); if (f) return f; }
        return null;
    }
    static GameObject FindInc(string name)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == name) return t.gameObject;
        return null;
    }
    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    static float Round(float v) => (float)Math.Round(v, 5);
    static float[] V3(Vector3 v) => new[] { Round(v.x), Round(v.y), Round(v.z) };
    static Dictionary<string, object> BoundsDict(Bounds b) => new Dictionary<string, object>
    { ["center"] = V3(b.center), ["size"] = V3(b.size), ["min"] = V3(b.min), ["max"] = V3(b.max) };
    static string Json(object obj)
    {
        if (obj == null) return "null";
        if (obj is string s) return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        if (obj is bool b) return b ? "true" : "false";
        if (obj is int or long or float or double) return Convert.ToString(obj, System.Globalization.CultureInfo.InvariantCulture);
        if (obj is float[] fa) return "[" + string.Join(",", fa.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";
        if (obj is string[] sa) return "[" + string.Join(",", sa.Select(x => "\"" + x + "\"")) + "]";
        if (obj is IDictionary<string, object> dict) return "{" + string.Join(",", dict.Select(kv => "\"" + kv.Key + "\":" + Json(kv.Value))) + "}";
        return "\"" + obj + "\"";
    }
}
