using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_FixTextAndBrothFinal
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        var mb = BoundsOf(machine);

        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var part10 = FindDeep(machine.transform, "part_10");
        float floorY = MeasureFloor(part10, basket);
        float rimY = MeasureRim(part10);
        float surfY = Mathf.Clamp(surface.position.y, floorY + 0.04f, rimY - 0.015f);

        // Tighter cavity: use surface/basket cluster, keep well inside open mouth
        Vector3 sc = surface.position;
        Vector3 bc = basket.position;
        float cx = (sc.x * 0.6f + bc.x * 0.4f);
        float cz = (sc.z * 0.7f + bc.z * 0.3f);
        // Pull center slightly toward tank middle / back so front fascia stays clear
        cz = Mathf.Max(cz, mb.min.z + 0.28f);

        float halfX = 0.155f;
        float halfZ = 0.075f;
        float x0 = cx - halfX, x1 = cx + halfX;
        float z0 = cz - halfZ, z1 = cz + halfZ;
        x0 = Mathf.Max(x0, mb.min.x + 0.10f);
        x1 = Mathf.Min(x1, mb.max.x - 0.10f);
        z0 = Mathf.Max(z0, mb.min.z + 0.26f);
        z1 = Mathf.Min(z1, mb.max.z - 0.20f);

        // Rebuild broth under temp
        DestroyNamed("ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout");
        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");

        float volH = surfY - floorY;
        var vol = GameObject.CreatePrimitive(PrimitiveType.Cube);
        vol.name = "ChickenBrothVolume_Blockout";
        UnityEngine.Object.DestroyImmediate(vol.GetComponent<Collider>());
        vol.GetComponent<Renderer>().sharedMaterial = brothMat;
        vol.transform.SetParent(temp.transform, false);
        vol.transform.SetPositionAndRotation(
            new Vector3((x0 + x1) * 0.5f, floorY + volH * 0.5f, (z0 + z1) * 0.5f),
            Quaternion.identity);
        vol.transform.localScale = new Vector3(x1 - x0, volH, z1 - z0);

        var surf = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        surf.name = "ChickenBrothSurface_Blockout";
        UnityEngine.Object.DestroyImmediate(surf.GetComponent<Collider>());
        surf.GetComponent<Renderer>().sharedMaterial = brothMat;
        surf.transform.SetParent(temp.transform, false);
        surf.transform.SetPositionAndRotation(
            new Vector3((x0 + x1) * 0.5f, surfY, (z0 + z1) * 0.5f),
            Quaternion.identity);
        surf.transform.localScale = new Vector3(x1 - x0, 0.002f, z1 - z0);

        var fats = new GameObject("BrothFatSpots_Blockout");
        fats.transform.SetParent(temp.transform, false);
        var rng = new System.Random(8);
        for (int i = 0; i < 5; i++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Fat_" + i;
            UnityEngine.Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.GetComponent<Renderer>().sharedMaterial = fatMat;
            spot.transform.SetParent(fats.transform, false);
            spot.transform.position = new Vector3(
                Mathf.Lerp(x0 + 0.025f, x1 - 0.025f, (float)rng.NextDouble()),
                surfY + 0.0015f,
                Mathf.Lerp(z0 + 0.02f, z1 - 0.02f, (float)rng.NextDouble()));
            float s = 0.01f + (float)rng.NextDouble() * 0.012f;
            spot.transform.localScale = new Vector3(s, 0.002f, s * 0.8f);
        }

        // Chicken inside volume
        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null)
        {
            var group = GameObject.Find("WholeChickens_Blockout");
            if (group == null)
            {
                group = new GameObject("WholeChickens_Blockout");
                group.transform.SetParent(temp.transform, false);
            }
            if (c1.transform.parent != group.transform)
                c1.transform.SetParent(group.transform, true);

            float tLen = Mathf.Min(0.18f, (x1 - x0) * 0.7f);
            float tWid = Mathf.Min(0.10f, (z1 - z0) * 0.75f);
            float tH = Mathf.Min(0.07f, volH * 0.75f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);
            float chickenX = Mathf.Clamp((x0 + x1) * 0.5f - 0.02f, x0 + 0.06f, x1 - 0.06f);
            // keep clear of basket
            var bw = BoundsOf(basket.gameObject);
            if (chickenX + tLen * 0.5f > bw.min.x - 0.02f)
                chickenX = bw.min.x - 0.02f - tLen * 0.5f;
            c1.transform.position = new Vector3(chickenX, floorY + 0.2f, (z0 + z1) * 0.5f);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, floorY + 0.004f - b.min.y, 0f);
            b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, (surfY + 0.022f) - b.max.y, 0f);
        }

        // --- Text facing player ---
        // Player at -Z looks toward +Z. TMP is readable when transform.forward points toward player (-Z).
        // Therefore yaw must be 180.
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                     .Where(t => t.name == "WorkflowSteps_Blockout").Select(t => t.gameObject).ToList())
            UnityEngine.Object.DestroyImmediate(t);

        var board = new GameObject("WorkflowSteps_Blockout");
        board.transform.SetParent(temp.transform, false);
        // Place above front rim, slightly toward player
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.28f, mb.min.z - 0.25f);
        board.transform.rotation = Quaternion.identity;
        board.transform.localScale = Vector3.one;

        string[] steps =
        {
            "1. ADD 1-2 WHOLE CHICKENS",
            "2. ADD AROMATICS TO BASKET",
            "3. PLACE BASKET INTO STOCK",
            "4. ADD WATER (optional)",
            "5. CLOSE LID",
            "6. START SIMMERING",
            "7. CHICKEN STOCK READY",
        };
        for (int i = 0; i < steps.Length; i++)
        {
            var go = new GameObject("Step_" + (i + 1));
            go.transform.SetParent(board.transform, false);
            go.transform.localPosition = new Vector3(0f, -i * 0.06f, 0f);
            // Face player (-Z): yaw 180. Small pitch for readability.
            go.transform.localRotation = Quaternion.Euler(8f, 180f, 0f);
            go.transform.localScale = Vector3.one;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 2.2f;
            tmp.color = new Color(1f, 0.93f, 0.45f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(3.0f, 0.08f);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Shots: one without text clutter (hide board), one with text check
        var boardGo = board;
        boardGo.SetActive(false);
        Capture(machine, "08_BrothContained.png",
            new Vector3(mb.min.x - 0.2f, 1.45f, mb.min.z - 1.0f),
            new Vector3(mb.center.x, 0.8f, mb.center.z), 48f);
        boardGo.SetActive(true);
        Capture(machine, "09_TextFacing_Check.png",
            new Vector3(mb.center.x, 1.55f, mb.min.z - 1.6f),
            new Vector3(mb.center.x, 1.2f, mb.min.z - 0.1f), 40f);

        var vb = BoundsOf(vol);
        var step1 = board.transform.Find("Step_1");
        return Json(new Dictionary<string, object>
        {
            ["volume"] = BoundsDict(vb),
            ["frontClearance"] = Round(vb.min.z - mb.min.z),
            ["sideClearanceL"] = Round(vb.min.x - mb.min.x),
            ["sideClearanceR"] = Round(mb.max.x - vb.max.x),
            ["step1Forward"] = V3(step1.forward),
            ["step1Euler"] = V3(step1.eulerAngles),
            ["facesPlayerNegZ"] = Vector3.Dot(step1.forward, Vector3.back) > 0.8f,
        });
    }

    static void Capture(GameObject machine, string file, Vector3 pos, Vector3 look, float fov)
    {
        Directory.CreateDirectory(ShotDir);
        var camGo = new GameObject("_TEMP_VerifyCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f; cam.fieldOfView = fov;
        cam.transform.position = pos; cam.transform.LookAt(look);
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, file), tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        UnityEngine.Object.DestroyImmediate(camGo);
        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
    }

    static void DestroyNamed(params string[] names)
    {
        var kill = new List<GameObject>();
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (names.Contains(t.name)) kill.Add(t.gameObject);
        foreach (var g in kill) if (g) UnityEngine.Object.DestroyImmediate(g);
    }

    static float MeasureFloor(Transform part10, Transform basket)
    {
        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y);
        var low = verts.Where(v => v.y < yMin + (yMax - yMin) * 0.18f && v.y > 0.4f).Select(v => v.y).ToList();
        if (low.Count > 20) return low.Average();
        return BoundsOf(basket.gameObject).min.y - 0.004f;
    }

    static float MeasureRim(Transform part10)
    {
        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y);
        float band = yMin + (yMax - yMin) * 0.88f;
        var rim = verts.Where(v => v.y >= band).Select(v => v.y).OrderBy(y => y).ToList();
        if (rim.Count < 8) return yMax;
        return rim.Skip(rim.Count / 10).Take(Mathf.Max(1, rim.Count * 8 / 10)).Average();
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

    static GameObject FindInc(string name)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == name) return t.gameObject;
        return null;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.01f);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static float Round(float v) => (float)Math.Round(v, 5);
    static float[] V3(Vector3 v) => new[] { Round(v.x), Round(v.y), Round(v.z) };
    static Dictionary<string, object> BoundsDict(Bounds b) => new Dictionary<string, object>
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
        if (obj is IDictionary<string, object> dict)
            return "{" + string.Join(",", dict.Select(kv => "\"" + kv.Key + "\":" + Json(kv.Value))) + "}";
        return "\"" + obj + "\"";
    }
}
