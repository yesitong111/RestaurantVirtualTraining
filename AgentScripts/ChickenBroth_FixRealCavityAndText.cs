using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Place broth in the real open-tank cavity (part_10 floor/rim/mouth),
/// not the stale DimBox. Fix yellow text so it's readable from the machine front (-Z).
/// </summary>
public static class ChickenBroth_FixRealCavityAndText
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        if (machine == null || temp == null) return "{\"error\":\"missing\"}";

        var part10 = FindDeep(machine.transform, "part_10");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");

        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y);
        float ySpan = yMax - yMin;

        float rimBand = yMin + ySpan * 0.88f;
        var rimVerts = verts.Where(v => v.y >= rimBand).ToList();
        float rimY = rimVerts.Select(v => v.y).OrderBy(y => y).Skip(rimVerts.Count / 10)
            .Take(Mathf.Max(1, rimVerts.Count * 8 / 10)).Average();

        var floorCandidates = verts.Where(v => v.y > 0.45f && v.y < yMin + ySpan * 0.35f).ToList();
        float floorY = floorCandidates.Count > 30
            ? floorCandidates.Select(v => v.y).Average()
            : BoundsOf(basket.gameObject).min.y - 0.004f;

        float mouthMinX = rimVerts.Min(v => v.x), mouthMaxX = rimVerts.Max(v => v.x);
        float mouthMinZ = rimVerts.Min(v => v.z), mouthMaxZ = rimVerts.Max(v => v.z);

        // Liquid volume: inset from open mouth; keep below rim; surface near WaterSurfaceAnchor
        const float insetX = 0.070f;
        const float insetZFront = 0.055f; // toward panel (-Z)
        const float insetZBack = 0.045f;
        float x0 = mouthMinX + insetX;
        float x1 = mouthMaxX - insetX;
        float z0 = mouthMinZ + insetZFront;
        float z1 = mouthMaxZ - insetZBack;

        float surfY = Mathf.Clamp(surface.position.y, floorY + 0.035f, rimY - 0.018f);
        float y0 = floorY + 0.004f;
        float y1 = surfY;

        // Keep clear of basket footprint a bit on +X if needed — broth can underlap basket slightly
        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");

        DestroyNamed("ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout",
            "TankInterior_DimBox");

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
        var rng = new System.Random(3);
        for (int i = 0; i < 5; i++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Fat_" + i;
            UnityEngine.Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.GetComponent<Renderer>().sharedMaterial = fatMat;
            spot.transform.SetParent(fats.transform, false);
            spot.transform.position = new Vector3(
                Mathf.Lerp(x0 + 0.03f, x1 - 0.03f, (float)rng.NextDouble()),
                y1 + 0.0015f,
                Mathf.Lerp(z0 + 0.02f, z1 - 0.02f, (float)rng.NextDouble()));
            float s = 0.01f + (float)rng.NextDouble() * 0.012f;
            spot.transform.localScale = new Vector3(s, 0.002f, s * 0.8f);
        }

        // Chicken inside liquid
        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null)
        {
            var group = GameObject.Find("WholeChickens_Blockout") ?? new GameObject("WholeChickens_Blockout");
            group.transform.SetParent(temp.transform, false);
            if (c1.transform.parent != group.transform) c1.transform.SetParent(group.transform, true);

            var bw = BoundsOf(basket.gameObject);
            float tLen = Mathf.Min(0.17f, (x1 - x0) * 0.5f);
            float tWid = Mathf.Min(0.095f, (z1 - z0) * 0.55f);
            float tH = Mathf.Min(0.065f, volH * 0.72f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);

            float chickenX = (x0 + x1) * 0.5f - 0.05f;
            if (chickenX + tLen * 0.5f > bw.min.x - 0.015f)
                chickenX = bw.min.x - 0.015f - tLen * 0.5f;
            chickenX = Mathf.Clamp(chickenX, x0 + tLen * 0.5f + 0.01f, x1 - tLen * 0.5f - 0.01f);
            float chickenZ = Mathf.Clamp((z0 + z1) * 0.5f, z0 + tWid * 0.5f + 0.01f, z1 - tWid * 0.5f - 0.01f);

            c1.transform.position = new Vector3(chickenX, y0 + 0.2f, chickenZ);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, y0 + 0.003f - b.min.y, 0f);
            b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, (y1 + 0.02f) - b.max.y, 0f);
        }

        var c2 = FindInc("WholeChicken_Blockout_02");
        if (c2 != null && c2.transform.childCount == 0)
            UnityEngine.Object.DestroyImmediate(c2);

        // Hide debug gizmos
        foreach (var t in temp.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            if (n.Contains("Facing") || n.Contains("ActualFront") || n.Contains("TargetFront")
                || n.Contains("Locator") || n == "TankInterior_DimBox")
                t.gameObject.SetActive(false);
        }

        // Text: rebuild facing player. Also flip station labels.
        // Scene view from front was still showing mirrored with yaw 180 — verify both,
        // use yaw 0 if that's what reads correctly from front camera (TMP quirk / double flip).
        FixAllYellowLabelsFacingPlayer(temp, BoundsOf(machine), preferYaw: 0f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var vb = BoundsOf(vol);
        var mb = BoundsOf(machine);
        // Containment vs mouth
        bool insideMouth =
            vb.min.x >= mouthMinX + 0.02f && vb.max.x <= mouthMaxX - 0.02f &&
            vb.min.z >= mouthMinZ + 0.02f && vb.max.z <= mouthMaxZ - 0.02f &&
            vb.min.y >= floorY - 0.01f && vb.max.y <= rimY + 0.01f;

        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board != null) board.SetActive(false);
        Capture("13_BrothInTank.png",
            new Vector3(mouthMinX - 0.25f, 1.5f, mouthMinZ - 0.9f),
            new Vector3((mouthMinX + mouthMaxX) * 0.5f, surfY, (mouthMinZ + mouthMaxZ) * 0.5f), 44f);
        Capture("14_BrothNoFrontClip.png",
            new Vector3((mouthMinX + mouthMaxX) * 0.5f, 1.05f, mouthMinZ - 1.25f),
            new Vector3((mouthMinX + mouthMaxX) * 0.5f, 0.78f, (mouthMinZ + mouthMaxZ) * 0.5f), 40f);
        if (board != null) board.SetActive(true);
        Capture("15_TextFromFront.png",
            new Vector3(mb.center.x, 1.4f, mb.min.z - 1.55f),
            new Vector3(mb.center.x, 1.15f, mb.min.z - 0.15f), 36f);

        var step1 = board != null ? board.transform.Find("Step_1") : null;
        return Json(new Dictionary<string, object>
        {
            ["floorY"] = Round(floorY),
            ["rimY"] = Round(rimY),
            ["surfY"] = Round(surfY),
            ["mouth"] = new Dictionary<string, object>
            {
                ["min"] = V3(new Vector3(mouthMinX, floorY, mouthMinZ)),
                ["max"] = V3(new Vector3(mouthMaxX, rimY, mouthMaxZ))
            },
            ["volume"] = BoundsDict(vb),
            ["insideMouth"] = insideMouth,
            ["marginFront"] = Round(vb.min.z - mouthMinZ),
            ["marginBack"] = Round(mouthMaxZ - vb.max.z),
            ["marginL"] = Round(vb.min.x - mouthMinX),
            ["marginR"] = Round(mouthMaxX - vb.max.x),
            ["stepYaw"] = step1 != null ? Round(step1.eulerAngles.y) : -1f,
            ["stepForward"] = step1 != null ? V3(step1.forward) : null,
        });
    }

    /// <summary>
    /// preferYaw 0 ⇒ forward +Z (readable when looking from +Z / behind machine?).
    /// preferYaw 180 ⇒ forward -Z (readable from player in front).
    /// We set preferYaw empirically from prior capture feedback.
    /// </summary>
    static void FixAllYellowLabelsFacingPlayer(GameObject temp, Bounds mb, float preferYaw)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                     .Where(t => t.name == "WorkflowSteps_Blockout").Select(t => t.gameObject).ToList())
            UnityEngine.Object.DestroyImmediate(t);

        var board = new GameObject("WorkflowSteps_Blockout");
        board.transform.SetParent(temp.transform, false);
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.20f, mb.min.z - 0.18f);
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
            go.transform.localRotation = Quaternion.Euler(8f, preferYaw, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 2.0f;
            tmp.color = new Color(1f, 0.93f, 0.45f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(3.0f, 0.08f);
        }

        var labelsRoot = GameObject.Find("_TempStationLabels");
        if (labelsRoot != null)
        {
            foreach (var tmp in labelsRoot.GetComponentsInChildren<TextMeshPro>(true))
            {
                var e = tmp.transform.eulerAngles;
                tmp.transform.rotation = Quaternion.Euler(e.x, preferYaw, e.z);
                var ls = tmp.transform.localScale;
                if (ls.x < 0f) tmp.transform.localScale = new Vector3(-ls.x, ls.y, ls.z);
            }
        }
    }

    static void Capture(string file, Vector3 pos, Vector3 look, float fov)
    {
        Directory.CreateDirectory(ShotDir);
        var camGo = new GameObject("_TEMP_VerifyCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f; cam.fieldOfView = fov;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.18f, 0.22f);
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
