using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_FixBrothTight
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        if (temp == null) temp = new GameObject("_TEMP_ChickenBroth_Blockout");

        var part10 = FindDeep(machine.transform, "part_10");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var flow = FindDeep(machine.transform, "WaterFlowTarget");
        var lid = FindDeep(machine.transform, "LidPivot_Anchor");
        var mb = BoundsOf(machine);

        float floorY = MeasureFloor(part10, basket);
        float rimY = MeasureRim(part10);
        float surfY = Mathf.Clamp(surface.position.y, floorY + 0.04f, rimY - 0.015f);

        // Interior footprint from interaction anchors (more trustworthy than outer mesh AABB)
        // Tank content cluster: surface / basket / flow. Front panel is far forward of these.
        var pts = new List<Vector3> { surface.position, basket.position, flow.position };
        float cx = pts.Average(p => p.x);
        float cz = pts.Average(p => p.z);

        // Half-size: keep well inside observed opening from screenshots
        // Depth (Z): short — do NOT reach front chassis (mb.min.z)
        // Width (X): leave margin from side walls and wall on the right
        float halfX = 0.18f;  // total ~0.36m inside
        float halfZ = 0.09f;  // total ~0.18m inside — prevents front panel punch-through

        // Bias center slightly toward back (away from front panel / toward lid)
        float backBias = 0.02f;
        float tankFrontLimit = mb.min.z + 0.22f; // stay behind front fascia
        float tankBackLimit = lid.position.z - 0.12f;
        cz = Mathf.Clamp(cz + backBias, tankFrontLimit + halfZ, tankBackLimit - halfZ);

        float x0 = cx - halfX;
        float x1 = cx + halfX;
        float z0 = cz - halfZ;
        float z1 = cz + halfZ;

        // Keep clear of exterior shell
        x0 = Mathf.Max(x0, mb.min.x + 0.08f);
        x1 = Mathf.Min(x1, mb.max.x - 0.08f);
        z0 = Mathf.Max(z0, tankFrontLimit);
        z1 = Mathf.Min(z1, tankBackLimit);

        DestroyNamed("ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout");
        // Also destroy ANY leftover yellow broth under CookingTank
        var tank = FindDeep(machine.transform, "CookingTank");
        if (tank != null)
        {
            var kill = new List<GameObject>();
            foreach (var t in tank.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("ChickenBroth") || t.name.Contains("BrothFat"))
                    kill.Add(t.gameObject);
            foreach (var g in kill) if (g) UnityEngine.Object.DestroyImmediate(g);
        }

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");
        if (brothMat != null)
        {
            brothMat.SetColor("_BaseColor", new Color(0.86f, 0.72f, 0.35f, 0.65f));
            EditorUtility.SetDirty(brothMat);
        }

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
        var rng = new System.Random(5);
        for (int i = 0; i < 5; i++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Fat_" + i;
            UnityEngine.Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.GetComponent<Renderer>().sharedMaterial = fatMat;
            spot.transform.SetParent(fats.transform, false);
            spot.transform.position = new Vector3(
                Mathf.Lerp(x0 + 0.03f, x1 - 0.03f, (float)rng.NextDouble()),
                surfY + 0.0015f,
                Mathf.Lerp(z0 + 0.02f, z1 - 0.02f, (float)rng.NextDouble()));
            float s = 0.01f + (float)rng.NextDouble() * 0.012f;
            spot.transform.localScale = new Vector3(s, 0.002f, s * 0.8f);
        }

        // Reposition chicken inside this tighter volume
        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null)
        {
            var group = GameObject.Find("WholeChickens_Blockout");
            if (group == null)
            {
                group = new GameObject("WholeChickens_Blockout");
                group.transform.SetParent(temp.transform, false);
            }
            else if (!group.transform.IsChildOf(temp.transform))
                group.transform.SetParent(temp.transform, true);
            if (c1.transform.parent != group.transform)
                c1.transform.SetParent(group.transform, true);

            var basketW = BoundsOf(basket.gameObject);
            float chickenX = (basketW.center.x > cx)
                ? (x0 + basketW.min.x) * 0.5f
                : (basketW.max.x + x1) * 0.5f;
            chickenX = Mathf.Clamp(chickenX, x0 + 0.07f, x1 - 0.07f);
            float chickenZ = (z0 + z1) * 0.5f;

            float tLen = Mathf.Min(0.20f, (x1 - x0) * 0.55f);
            float tWid = Mathf.Min(0.11f, (z1 - z0) * 0.7f);
            float tH = Mathf.Min(0.075f, volH * 0.75f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);
            c1.transform.position = new Vector3(chickenX, floorY + 0.25f, chickenZ);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, floorY + 0.004f - b.min.y, 0f);
            b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, (surfY + 0.025f) - b.max.y, 0f);
            b = BoundsOf(c1);
            if (b.min.y < floorY)
                c1.transform.position += new Vector3(0f, floorY + 0.003f - b.min.y, 0f);
        }

        // --- Text: destroy ALL workflow step boards/duplicates, recreate clean ---
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t.name == "WorkflowSteps_Blockout" || t.name.StartsWith("Step_"))
            {
                // only destroy Step_ if orphan or under workflow board
            }
        }
        var boards = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Where(t => t.name == "WorkflowSteps_Blockout").Select(t => t.gameObject).ToList();
        foreach (var b in boards) UnityEngine.Object.DestroyImmediate(b);

        var board = new GameObject("WorkflowSteps_Blockout");
        board.transform.SetParent(temp.transform, false);
        // Sit just above machine front, facing player
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.18f, mb.min.z - 0.05f);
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

        // Player camera looks from -Z toward +Z. TMP default faces +Z → readable.
        // Use a small Billboard-like fixed rotation: pitch only.
        for (int i = 0; i < steps.Length; i++)
        {
            var go = new GameObject("Step_" + (i + 1));
            go.transform.SetParent(board.transform, false);
            go.transform.localPosition = new Vector3(0f, -i * 0.055f, 0f);
            go.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            go.transform.localScale = Vector3.one;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 1.8f;
            tmp.color = new Color(1f, 0.93f, 0.55f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = new Vector2(2.8f, 0.07f);
            // Ensure no negative scale / extra flip
            var r = tmp.rectTransform;
            r.localScale = Vector3.one;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Verify + shot
        var volB = BoundsOf(vol);
        bool punchesFront = volB.min.z < mb.min.z + 0.15f;
        bool punchesSide = volB.min.x < mb.min.x + 0.05f || volB.max.x > mb.max.x - 0.05f;

        Capture(machine);

        return Json(new Dictionary<string, object>
        {
            ["volumeBounds"] = BoundsDict(volB),
            ["volumeSize"] = V3(volB.size),
            ["machineMinZ"] = Round(mb.min.z),
            ["volumeMinZ"] = Round(volB.min.z),
            ["frontClearance"] = Round(volB.min.z - mb.min.z),
            ["punchesFront"] = punchesFront,
            ["punchesSide"] = punchesSide,
            ["floorY"] = Round(floorY),
            ["surfY"] = Round(surfY),
            ["textBoardPos"] = V3(board.transform.position),
        });
    }

    static void Capture(GameObject machine)
    {
        Directory.CreateDirectory(ShotDir);
        var mb = BoundsOf(machine);
        var camGo = new GameObject("_TEMP_VerifyCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f; cam.fieldOfView = 48f;
        // Match user angle: front-left looking into tank
        cam.transform.position = new Vector3(mb.min.x - 0.25f, 1.5f, mb.min.z - 1.05f);
        cam.transform.LookAt(new Vector3(mb.center.x, 0.82f, mb.center.z));
        Render(cam, Path.Combine(ShotDir, "08_BrothAndText_Fixed.png"));

        cam.fieldOfView = 42f;
        cam.transform.position = new Vector3(mb.center.x, 1.65f, mb.min.z - 1.45f);
        cam.transform.LookAt(new Vector3(mb.center.x, 1.15f, mb.center.z));
        Render(cam, Path.Combine(ShotDir, "09_TextFacing_Check.png"));

        UnityEngine.Object.DestroyImmediate(camGo);
        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
    }

    static void Render(Camera cam, string path)
    {
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex); rt.Release();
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
