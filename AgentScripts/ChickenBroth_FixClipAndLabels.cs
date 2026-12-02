using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Fit broth strictly inside TankInterior_DimBox (measured cavity),
/// and make all yellow workflow / station labels readable from player (-Z).
/// </summary>
public static class ChickenBroth_FixClipAndLabels
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        var dim = FindInc("TankInterior_DimBox");
        if (machine == null || temp == null || dim == null)
            return "{\"error\":\"missing machine/temp/dimbox\"}";

        // DimBox is the measured interior cavity AABB (axis-aligned cube primitive).
        var dimR = dim.GetComponent<Renderer>();
        Bounds cavity = dimR != null ? dimR.bounds : BoundsOf(dim);

        // Inset so yellow never kisses outer walls / fascia.
        const float insetX = 0.035f;
        const float insetZ = 0.040f;
        const float insetYTop = 0.008f;
        const float insetYBot = 0.006f;

        float x0 = cavity.min.x + insetX;
        float x1 = cavity.max.x - insetX;
        float z0 = cavity.min.z + insetZ;
        float z1 = cavity.max.z - insetZ;
        float y0 = cavity.min.y + insetYBot;
        float y1 = cavity.max.y - insetYTop;
        if (x1 <= x0 || z1 <= z0 || y1 <= y0)
            return "{\"error\":\"cavity too small after inset\"}";

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");

        DestroyNamed("ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout");

        float volH = y1 - y0;
        var vol = GameObject.CreatePrimitive(PrimitiveType.Cube);
        vol.name = "ChickenBrothVolume_Blockout";
        UnityEngine.Object.DestroyImmediate(vol.GetComponent<Collider>());
        vol.GetComponent<Renderer>().sharedMaterial = brothMat;
        vol.transform.SetParent(temp.transform, false);
        vol.transform.SetPositionAndRotation(
            new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
            Quaternion.identity);
        vol.transform.localScale = new Vector3(x1 - x0, volH, z1 - z0);

        var surf = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        surf.name = "ChickenBrothSurface_Blockout";
        UnityEngine.Object.DestroyImmediate(surf.GetComponent<Collider>());
        surf.GetComponent<Renderer>().sharedMaterial = brothMat;
        surf.transform.SetParent(temp.transform, false);
        surf.transform.SetPositionAndRotation(
            new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f),
            Quaternion.identity);
        surf.transform.localScale = new Vector3(x1 - x0, 0.002f, z1 - z0);

        var fats = new GameObject("BrothFatSpots_Blockout");
        fats.transform.SetParent(temp.transform, false);
        var rng = new System.Random(11);
        for (int i = 0; i < 5; i++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Fat_" + i;
            UnityEngine.Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.GetComponent<Renderer>().sharedMaterial = fatMat;
            spot.transform.SetParent(fats.transform, false);
            spot.transform.position = new Vector3(
                Mathf.Lerp(x0 + 0.02f, x1 - 0.02f, (float)rng.NextDouble()),
                y1 + 0.0015f,
                Mathf.Lerp(z0 + 0.015f, z1 - 0.015f, (float)rng.NextDouble()));
            float s = 0.01f + (float)rng.NextDouble() * 0.012f;
            spot.transform.localScale = new Vector3(s, 0.002f, s * 0.8f);
        }

        // Re-seat chicken fully inside cavity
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

            float tLen = Mathf.Min(0.16f, (x1 - x0) * 0.55f);
            float tWid = Mathf.Min(0.09f, (z1 - z0) * 0.55f);
            float tH = Mathf.Min(0.06f, volH * 0.7f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);

            var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
            float chickenX = (x0 + x1) * 0.5f - 0.04f;
            float chickenZ = (z0 + z1) * 0.5f;
            if (basket != null)
            {
                var bw = BoundsOf(basket.gameObject);
                // Keep clear of basket on +X side of tank
                if (chickenX + tLen * 0.5f > bw.min.x - 0.02f)
                    chickenX = bw.min.x - 0.02f - tLen * 0.5f;
            }
            chickenX = Mathf.Clamp(chickenX, x0 + tLen * 0.5f + 0.01f, x1 - tLen * 0.5f - 0.01f);
            chickenZ = Mathf.Clamp(chickenZ, z0 + tWid * 0.5f + 0.01f, z1 - tWid * 0.5f - 0.01f);

            c1.transform.position = new Vector3(chickenX, y0 + 0.2f, chickenZ);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, y0 + 0.004f - b.min.y, 0f);
            b = BoundsOf(c1);
            float targetTop = Mathf.Min(y1 + 0.018f, b.max.y);
            c1.transform.position += new Vector3(0f, targetTop - b.max.y, 0f);
        }

        // Hide empty chicken_02 stub at origin if present
        var c2 = FindInc("WholeChicken_Blockout_02");
        if (c2 != null)
        {
            bool hasMesh = c2.GetComponentsInChildren<Renderer>(true).Length > 0;
            if (!hasMesh || (c2.transform.position.sqrMagnitude < 0.01f && c2.transform.childCount == 0))
                UnityEngine.Object.DestroyImmediate(c2);
            else if (c2.transform.childCount == 0)
                c2.SetActive(false);
        }

        // --- Labels: face player at -Z ---
        // Empirically: if capture from front still shows mirrored with yaw 180,
        // try yaw 0. Machine front faces -Z; player looks +Z.
        // TMP readable face = transform.forward. Need forward ≈ -Z ⇒ yaw 180.
        // Also fix station Label_Broth if present.
        FixStationLabels();
        RebuildWorkflowSteps(temp, BoundsOf(machine));

        // Hide dim box / facing debug so shots are clean
        dim.SetActive(false);
        foreach (var t in temp.GetComponentsInChildren<Transform>(true))
            if (t.name.Contains("Facing") || t.name.Contains("ActualFront") || t.name.Contains("TargetFront")
                || t.name.Contains("Locator"))
                t.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var vb = BoundsOf(vol);
        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board != null) board.SetActive(false);
        Capture(machine, "10_BrothInsideCavity.png",
            new Vector3(cavity.min.x - 0.35f, 1.55f, cavity.min.z - 0.85f),
            new Vector3(cavity.center.x, cavity.center.y + 0.15f, cavity.center.z), 42f);
        Capture(machine, "11_BrothFrontCheck.png",
            new Vector3(cavity.center.x, 1.15f, cavity.min.z - 1.35f),
            new Vector3(cavity.center.x, 0.78f, cavity.center.z), 40f);
        if (board != null) board.SetActive(true);
        Capture(machine, "12_TextReadable.png",
            new Vector3(cavity.center.x, 1.45f, cavity.min.z - 1.7f),
            new Vector3(cavity.center.x, 1.25f, cavity.min.z - 0.2f), 38f);

        // Containment vs cavity
        bool inside =
            vb.min.x >= cavity.min.x - 0.001f && vb.max.x <= cavity.max.x + 0.001f &&
            vb.min.z >= cavity.min.z - 0.001f && vb.max.z <= cavity.max.z + 0.001f &&
            vb.min.y >= cavity.min.y - 0.001f && vb.max.y <= cavity.max.y + 0.02f;

        var step1 = board != null ? board.transform.Find("Step_1") : null;
        return Json(new Dictionary<string, object>
        {
            ["cavity"] = BoundsDict(cavity),
            ["volume"] = BoundsDict(vb),
            ["insideCavity"] = inside,
            ["marginL"] = Round(vb.min.x - cavity.min.x),
            ["marginR"] = Round(cavity.max.x - vb.max.x),
            ["marginFront"] = Round(vb.min.z - cavity.min.z),
            ["marginBack"] = Round(cavity.max.z - vb.max.z),
            ["step1Euler"] = step1 != null ? V3(step1.eulerAngles) : null,
            ["step1Forward"] = step1 != null ? V3(step1.forward) : null,
        });
    }

    static void FixStationLabels()
    {
        var labelsRoot = GameObject.Find("_TempStationLabels");
        if (labelsRoot == null) return;
        foreach (var tmp in labelsRoot.GetComponentsInChildren<TextMeshPro>(true))
        {
            // Face player (-Z)
            var e = tmp.transform.eulerAngles;
            tmp.transform.rotation = Quaternion.Euler(e.x, 180f, e.z);
            // If negative X scale mirrors glyphs, flip it
            var ls = tmp.transform.localScale;
            if (ls.x < 0f) tmp.transform.localScale = new Vector3(Mathf.Abs(ls.x), ls.y, ls.z);
        }
        // Also any world TMP near machine with yellow color
        foreach (var tmp in UnityEngine.Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include))
        {
            if (tmp.transform.IsChildOf(labelsRoot.transform)) continue;
            if (tmp.transform.parent != null && tmp.transform.parent.name == "WorkflowSteps_Blockout") continue;
            // leave others
        }
    }

    static void RebuildWorkflowSteps(GameObject temp, Bounds mb)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                     .Where(t => t.name == "WorkflowSteps_Blockout").Select(t => t.gameObject).ToList())
            UnityEngine.Object.DestroyImmediate(t);

        var board = new GameObject("WorkflowSteps_Blockout");
        board.transform.SetParent(temp.transform, false);
        // Slightly in front of machine, above rim — player side (-Z)
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.22f, mb.min.z - 0.22f);
        board.transform.rotation = Quaternion.identity;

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
            go.transform.localPosition = new Vector3(0f, -i * 0.055f, 0f);
            // Readable from player standing at -Z looking +Z
            go.transform.localRotation = Quaternion.Euler(8f, 180f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 2.0f;
            tmp.color = new Color(1f, 0.93f, 0.45f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(3.0f, 0.08f);
        }
    }

    static void Capture(GameObject machine, string file, Vector3 pos, Vector3 look, float fov)
    {
        Directory.CreateDirectory(ShotDir);
        var camGo = new GameObject("_TEMP_VerifyCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f; cam.fieldOfView = fov;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.18f, 0.2f, 0.24f);
        cam.transform.position = pos; cam.transform.LookAt(look);
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, file), tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        UnityEngine.Object.DestroyImmediate(camGo);
    }

    static void DestroyNamed(params string[] names)
    {
        var kill = new List<GameObject>();
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (names.Contains(t.name)) kill.Add(t.gameObject);
        foreach (var g in kill) if (g) UnityEngine.Object.DestroyImmediate(g);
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
        var rs = go.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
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
