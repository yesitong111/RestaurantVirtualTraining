using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Fix broth clipping through machine exterior + mirrored workflow text.
/// Only edits ChickenBrothPreparation_AdjustedPrototype.unity (scene instance).
/// </summary>
public static class ChickenBroth_FixBrothAndText
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        if (machine == null) return "{\"error\":\"no machine\"}";

        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        if (temp == null) temp = new GameObject("_TEMP_ChickenBroth_Blockout");

        var part10 = FindDeep(machine.transform, "part_10");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var rimY = MeasureRim(part10);
        var floorY = MeasureFloor(part10, basket);

        // --- Interior cavity from mesh: use ONLY verts near the open basin top rim ring,
        // then take the INNER rectangle of the rim opening (not outer shell AABB). ---
        var cavity = MeasureTankOpening(part10, floorY, rimY, basket);

        // Destroy old broth wherever it lives (under tank or temp)
        DestroyAllNamed(
            "ChickenBrothVolume_Blockout",
            "ChickenBrothSurface_Blockout",
            "BrothFatSpots_Blockout");

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");
        if (brothMat != null)
        {
            // Readable but still golden; keep translucent
            brothMat.SetColor("_BaseColor", new Color(0.86f, 0.72f, 0.35f, 0.62f));
            EditorUtility.SetDirty(brothMat);
        }

        float inset = 0.018f; // keep clear of inner walls (~18mm)
        float x0 = (float)cavity["minX"] + inset;
        float x1 = (float)cavity["maxX"] - inset;
        float z0 = (float)cavity["minZ"] + inset;
        float z1 = (float)cavity["maxZ"] - inset;
        float surfY = surface != null ? surface.position.y : Mathf.Lerp(floorY, rimY, 0.55f);
        surfY = Mathf.Min(surfY, rimY - 0.015f);
        surfY = Mathf.Max(surfY, floorY + 0.04f);
        float volH = surfY - floorY;

        // Parent under TEMP root with IDENTITY rotation — never under CookingTank
        // (CookingTank empties can warp child scale/rotation and cause exterior clipping).
        var vol = GameObject.CreatePrimitive(PrimitiveType.Cube);
        vol.name = "ChickenBrothVolume_Blockout";
        UnityEngine.Object.DestroyImmediate(vol.GetComponent<Collider>());
        vol.GetComponent<Renderer>().sharedMaterial = brothMat;
        vol.transform.SetParent(temp.transform, false);
        vol.transform.rotation = Quaternion.identity;
        vol.transform.position = new Vector3((x0 + x1) * 0.5f, floorY + volH * 0.5f, (z0 + z1) * 0.5f);
        vol.transform.localScale = new Vector3(x1 - x0, volH, z1 - z0);

        var surf = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        surf.name = "ChickenBrothSurface_Blockout";
        UnityEngine.Object.DestroyImmediate(surf.GetComponent<Collider>());
        surf.GetComponent<Renderer>().sharedMaterial = brothMat;
        surf.transform.SetParent(temp.transform, false);
        surf.transform.rotation = Quaternion.identity;
        surf.transform.position = new Vector3((x0 + x1) * 0.5f, surfY, (z0 + z1) * 0.5f);
        // Cylinder default: height=2, radius=0.5 → diameter=1
        surf.transform.localScale = new Vector3(x1 - x0, 0.0025f, z1 - z0);

        var fats = new GameObject("BrothFatSpots_Blockout");
        fats.transform.SetParent(temp.transform, false);
        var rng = new System.Random(19);
        for (int i = 0; i < 6; i++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Fat_" + i;
            UnityEngine.Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.GetComponent<Renderer>().sharedMaterial = fatMat;
            spot.transform.SetParent(fats.transform, false);
            spot.transform.position = new Vector3(
                Mathf.Lerp(x0 + 0.04f, x1 - 0.04f, (float)rng.NextDouble()),
                surfY + 0.002f,
                Mathf.Lerp(z0 + 0.03f, z1 - 0.03f, (float)rng.NextDouble()));
            float s = 0.012f + (float)rng.NextDouble() * 0.014f;
            spot.transform.localScale = new Vector3(s, 0.0025f, s * 0.85f);
        }

        // Keep chicken inside the same cavity, partially submerged
        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null)
        {
            // Unparent from CookingTank if needed, keep under a chickens group on temp
            var group = GameObject.Find("WholeChickens_Blockout");
            if (group == null)
            {
                group = new GameObject("WholeChickens_Blockout");
                group.transform.SetParent(temp.transform, false);
            }
            else if (group.transform.parent != temp.transform)
            {
                group.transform.SetParent(temp.transform, true);
            }

            if (c1.transform.parent != group.transform)
                c1.transform.SetParent(group.transform, true);

            var basketW = BoundsOf(basket.gameObject);
            // Open area: prefer side of tank with more free X away from basket
            float midX = (x0 + x1) * 0.5f;
            float cx;
            if (basketW.center.x > midX)
                cx = Mathf.Clamp((x0 + basketW.min.x) * 0.5f, x0 + 0.08f, basketW.min.x - 0.06f);
            else
                cx = Mathf.Clamp((basketW.max.x + x1) * 0.5f, basketW.max.x + 0.06f, x1 - 0.08f);
            float cz = (z0 + z1) * 0.5f;

            // Fit size to cavity
            float maxLen = Mathf.Max(0.14f, (basketW.center.x > midX ? (basketW.min.x - x0) : (x1 - basketW.max.x)) - 0.04f);
            float maxWid = (z1 - z0) - 0.04f;
            float targetLen = Mathf.Clamp(maxLen * 0.85f, 0.14f, 0.24f);
            float targetWid = Mathf.Clamp(maxWid * 0.7f, 0.09f, 0.14f);
            float targetH = Mathf.Clamp(volH * 0.7f, 0.06f, 0.09f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(targetLen / 0.24f, targetH / 0.10f, targetWid / 0.14f);
            c1.transform.position = new Vector3(cx, floorY + 0.3f, cz);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, floorY + 0.004f - b.min.y, 0f);
            // Peek slightly above surface
            b = BoundsOf(c1);
            float wantMax = surfY + 0.028f;
            c1.transform.position += new Vector3(0f, wantMax - b.max.y, 0f);
            b = BoundsOf(c1);
            if (b.min.y < floorY)
                c1.transform.position += new Vector3(0f, floorY + 0.003f - b.min.y, 0f);
        }

        // --- Fix mirrored workflow text ---
        FixWorkflowText(machine);

        // Verify broth does not exceed machine outer shell horizontally beyond tank opening
        var volB = BoundsOf(vol);
        var shell = BoundsOf(machine);
        bool clipsX = volB.min.x < shell.min.x + 0.02f || volB.max.x > shell.max.x - 0.02f;
        // More important: volume must stay inside opening
        bool insideOpening =
            volB.min.x >= x0 - 0.005f && volB.max.x <= x1 + 0.005f &&
            volB.min.z >= z0 - 0.005f && volB.max.z <= z1 + 0.005f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return Json(new Dictionary<string, object>
        {
            ["cavity"] = cavity,
            ["floorY"] = Round(floorY),
            ["rimY"] = Round(rimY),
            ["surfY"] = Round(surfY),
            ["volumeBounds"] = BoundsDict(volB),
            ["volumeSize"] = V3(volB.size),
            ["insideOpening"] = insideOpening,
            ["clipsShellRough"] = clipsX,
            ["textFixed"] = true,
            ["parent"] = " _TEMP_ChickenBroth_Blockout (not CookingTank)",
        });
    }

    static void FixWorkflowText(GameObject machine)
    {
        var board = GameObject.Find("WorkflowSteps_Blockout");
        var mb = BoundsOf(machine);
        if (board == null)
        {
            board = new GameObject("WorkflowSteps_Blockout");
            var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
            board.transform.SetParent(temp != null ? temp.transform : null, false);
        }

        // Place above front of machine, facing player (-Z)
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.22f, mb.min.z - 0.12f);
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

        // Clear old children
        var old = new List<GameObject>();
        foreach (Transform t in board.transform) old.Add(t.gameObject);
        foreach (var g in old) UnityEngine.Object.DestroyImmediate(g);

        for (int i = 0; i < steps.Length; i++)
        {
            var go = new GameObject("Step_" + (i + 1));
            go.transform.SetParent(board.transform, false);
            go.transform.localPosition = new Vector3(0f, -i * 0.06f, 0f);
            go.transform.localScale = Vector3.one;
            // Player stands at -Z looking toward +Z. TMP faces +Z by default,
            // so NO 180 yaw — that was showing the backface (mirrored look).
            // Slight tilt toward player eye height.
            go.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 2.0f;
            tmp.color = new Color(1f, 0.92f, 0.55f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(2.6f, 0.08f);
        }
    }

    /// <summary>
    /// Estimate the open tank mouth by sampling high rim verts and taking
    /// the inner span (not the outer shell). Uses percentile trimming.
    /// </summary>
    static Dictionary<string, object> MeasureTankOpening(Transform part10, float floorY, float rimY, Transform basket)
    {
        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();

        // Rim ring verts
        float yLo = rimY - 0.025f;
        var rim = verts.Where(v => v.y >= yLo).ToList();
        if (rim.Count < 50)
            rim = verts.Where(v => v.y >= floorY + (rimY - floorY) * 0.75f).ToList();

        // Also sample mid-depth interior verts (more reliable for inner wall)
        float yMid0 = floorY + (rimY - floorY) * 0.35f;
        float yMid1 = floorY + (rimY - floorY) * 0.65f;
        var mid = verts.Where(v => v.y >= yMid0 && v.y <= yMid1).ToList();

        // For each axis, use mid-depth verts' tight span if available, else rim
        var sample = mid.Count > 80 ? mid : rim;
        var xs = sample.Select(v => v.x).OrderBy(x => x).ToList();
        var zs = sample.Select(v => v.z).OrderBy(z => z).ToList();

        // Outer shell span from full mesh
        float shellMinX = verts.Min(v => v.x), shellMaxX = verts.Max(v => v.x);
        float shellMinZ = verts.Min(v => v.z), shellMaxZ = verts.Max(v => v.z);

        // Inner: use 8%–92% percentiles of mid/rim sample to reject outer flanges
        float minX = Percentile(xs, 0.08f);
        float maxX = Percentile(xs, 0.92f);
        float minZ = Percentile(zs, 0.08f);
        float maxZ = Percentile(zs, 0.92f);

        // Safety: inner must be meaningfully smaller than shell; if not, inset shell by ~4.5cm walls
        if ((maxX - minX) > (shellMaxX - shellMinX) * 0.92f)
        {
            minX = shellMinX + 0.045f;
            maxX = shellMaxX - 0.045f;
        }
        if ((maxZ - minZ) > (shellMaxZ - shellMinZ) * 0.92f)
        {
            minZ = shellMinZ + 0.045f;
            maxZ = shellMaxZ - 0.045f;
        }

        // Extra: never wider than distance from basket-aware opening.
        // Visible opening in screenshots is roughly the central basin — clamp Z depth tighter.
        // Empirically tank opening depth is ~0.20–0.28m world after scale.
        float zSpan = maxZ - minZ;
        if (zSpan > 0.30f)
        {
            float midZ = (minZ + maxZ) * 0.5f;
            minZ = midZ - 0.13f;
            maxZ = midZ + 0.13f;
        }
        float xSpan = maxX - minX;
        if (xSpan > 0.55f)
        {
            float midX = (minX + maxX) * 0.5f;
            minX = midX - 0.24f;
            maxX = midX + 0.24f;
        }

        return new Dictionary<string, object>
        {
            ["minX"] = Round(minX),
            ["maxX"] = Round(maxX),
            ["minZ"] = Round(minZ),
            ["maxZ"] = Round(maxZ),
            ["sizeX"] = Round(maxX - minX),
            ["sizeZ"] = Round(maxZ - minZ),
            ["shellSizeX"] = Round(shellMaxX - shellMinX),
            ["shellSizeZ"] = Round(shellMaxZ - shellMinZ),
            ["sampleCount"] = sample.Count,
        };
    }

    static float MeasureFloor(Transform part10, Transform basket)
    {
        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y);
        float yMax = verts.Max(v => v.y);
        var low = verts.Where(v => v.y < yMin + (yMax - yMin) * 0.18f && v.y > 0.4f)
            .Select(v => v.y).ToList();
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

    static float Percentile(List<float> sorted, float p)
    {
        if (sorted.Count == 0) return 0f;
        float idx = (sorted.Count - 1) * p;
        int i = Mathf.FloorToInt(idx);
        float f = idx - i;
        if (i + 1 < sorted.Count) return Mathf.Lerp(sorted[i], sorted[i + 1], f);
        return sorted[i];
    }

    static void DestroyAllNamed(params string[] names)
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
