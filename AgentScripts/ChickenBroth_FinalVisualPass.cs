using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_FinalVisualPass
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        var part10 = FindDeep(machine.transform, "part_10");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var basketMesh = FindDeep(machine.transform, "AromaticsBasket_Mesh");

        // Inner cavity from basket mesh + surface: liquid should sit under/around basket
        // but not poke past the tank's inner front wall. Use basket outer bounds as
        // lateral guide; front wall estimated from part_10 mid-height verts near front.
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

        // Mid-height verts: find front-most INNER wall by taking verts near mouthMinZ+epsilon
        // that are not the outer shell. Use 20th percentile Z of mid verts as outer front,
        // then add wall thickness.
        float midLo = floorY + 0.015f, midHi = rimY - 0.025f;
        var midZs = verts.Where(v => v.y >= midLo && v.y <= midHi).Select(v => v.z).OrderBy(z => z).ToList();
        float outerFrontZ = midZs[Mathf.Clamp(midZs.Count / 12, 0, midZs.Count - 1)];
        float outerBackZ = midZs[Mathf.Clamp(midZs.Count * 11 / 12, 0, midZs.Count - 1)];
        const float wallThick = 0.028f; // stainless wall + rim lip
        float innerFrontZ = outerFrontZ + wallThick;
        float innerBackZ = outerBackZ - wallThick;

        var midXs = verts.Where(v => v.y >= midLo && v.y <= midHi).Select(v => v.x).OrderBy(x => x).ToList();
        float outerLeftX = midXs[Mathf.Clamp(midXs.Count / 12, 0, midXs.Count - 1)];
        float outerRightX = midXs[Mathf.Clamp(midXs.Count * 11 / 12, 0, midXs.Count - 1)];
        float innerLeftX = outerLeftX + wallThick + 0.02f;
        float innerRightX = outerRightX - wallThick - 0.02f;

        // Extra safety inset for liquid so no z-fight / rim bleed
        float x0 = innerLeftX + 0.025f;
        float x1 = innerRightX - 0.025f;
        float z0 = innerFrontZ + 0.030f;
        float z1 = innerBackZ - 0.020f;

        float surfY = Mathf.Clamp(surface.position.y, floorY + 0.03f, rimY - 0.02f);
        float y0 = floorY + 0.008f;
        float y1 = surfY;

        if (x1 - x0 < 0.12f || z1 - z0 < 0.06f)
            return "{\"error\":\"cavity too small\",\"x0\":" + x0 + ",\"x1\":" + x1 + ",\"z0\":" + z0 + ",\"z1\":" + z1 + "}";

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");

        DestroyNamed("ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout",
            "TankInterior_DimBox");

        // Soften broth material alpha a bit so rim contact is less "solid slab through wall"
        if (brothMat != null && brothMat.HasProperty("_BaseColor"))
        {
            var c = brothMat.GetColor("_BaseColor");
            c.a = 0.55f;
            brothMat.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(brothMat);
        }

        var vol = MakePrim("ChickenBrothVolume_Blockout", PrimitiveType.Cube, brothMat, temp,
            new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, y1 - y0, z1 - z0));
        MakePrim("ChickenBrothSurface_Blockout", PrimitiveType.Cylinder, brothMat, temp,
            new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, 0.0015f, z1 - z0));

        var fats = new GameObject("BrothFatSpots_Blockout");
        fats.transform.SetParent(temp.transform, false);
        var rng = new System.Random(7);
        for (int i = 0; i < 4; i++)
        {
            var spot = MakePrim("Fat_" + i, PrimitiveType.Sphere, fatMat, fats,
                new Vector3(
                    Mathf.Lerp(x0 + 0.02f, x1 - 0.02f, (float)rng.NextDouble()),
                    y1 + 0.0012f,
                    Mathf.Lerp(z0 + 0.012f, z1 - 0.012f, (float)rng.NextDouble())),
                Vector3.one);
            float s = 0.009f + (float)rng.NextDouble() * 0.01f;
            spot.transform.localScale = new Vector3(s, 0.0015f, s * 0.75f);
        }

        // Chicken
        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null)
        {
            var group = GameObject.Find("WholeChickens_Blockout") ?? new GameObject("WholeChickens_Blockout");
            group.transform.SetParent(temp.transform, false);
            if (c1.transform.parent != group.transform) c1.transform.SetParent(group.transform, true);
            var bw = BoundsOf(basket.gameObject);
            float tLen = Mathf.Min(0.14f, (x1 - x0) * 0.45f);
            float tWid = Mathf.Min(0.07f, (z1 - z0) * 0.45f);
            float tH = Mathf.Min(0.05f, (y1 - y0) * 0.65f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);
            float chickenX = Mathf.Clamp((x0 + x1) * 0.5f - 0.035f, x0 + tLen * 0.5f + 0.01f, x1 - tLen * 0.5f - 0.01f);
            if (chickenX + tLen * 0.5f > bw.min.x - 0.015f)
                chickenX = Mathf.Max(x0 + tLen * 0.5f + 0.01f, bw.min.x - 0.015f - tLen * 0.5f);
            float chickenZ = Mathf.Clamp((z0 + z1) * 0.5f, z0 + tWid * 0.5f + 0.008f, z1 - tWid * 0.5f - 0.008f);
            c1.transform.position = new Vector3(chickenX, y0 + 0.15f, chickenZ);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, y0 + 0.003f - b.min.y, 0f);
            b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, (y1 + 0.015f) - b.max.y, 0f);
        }

        // Hide ALL debug helpers
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            string n = t.name;
            if (n.Contains("Facing") || n.Contains("ActualFront") || n.Contains("TargetFront")
                || n.Contains("Locator") || n == "TankInterior_DimBox")
                t.gameObject.SetActive(false);
        }

        // --- Text: face the front. Use scale.x = -1 trick if yaw alone fails ---
        // Rebuild steps with yaw 180. Also set TMP enableVertexGradient off etc.
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                     .Where(t => t.name == "WorkflowSteps_Blockout").Select(t => t.gameObject).ToList())
            UnityEngine.Object.DestroyImmediate(t);

        var mb = BoundsOf(machine);
        var board = new GameObject("WorkflowSteps_Blockout");
        board.transform.SetParent(temp.transform, false);
        // Put board slightly toward player in front of machine
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.16f, mb.min.z - 0.28f);
        board.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // board itself faces player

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
            go.transform.localRotation = Quaternion.Euler(8f, 0f, 0f); // parent already yaw 180
            go.transform.localScale = Vector3.one;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 1.7f;
            tmp.color = new Color(1f, 0.93f, 0.45f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(2.6f, 0.06f);
        }

        // Station labels on wall — ensure readable from kitchen floor looking at wall
        var labelsRoot = GameObject.Find("_TempStationLabels");
        object labelInfo = null;
        if (labelsRoot != null)
        {
            var infos = new List<object>();
            foreach (var tmp in labelsRoot.GetComponentsInChildren<TextMeshPro>(true))
            {
                // Keep wall labels facing into the room. Inspect current forward;
                // if they face into the wall, flip.
                var ls = tmp.transform.localScale;
                if (ls.x < 0f) tmp.transform.localScale = new Vector3(Mathf.Abs(ls.x), ls.y, ls.z);
                infos.Add(new Dictionary<string, object>
                {
                    ["name"] = tmp.name,
                    ["text"] = tmp.text,
                    ["euler"] = V3(tmp.transform.eulerAngles),
                    ["forward"] = V3(tmp.transform.forward),
                    ["pos"] = V3(tmp.transform.position),
                    ["scale"] = V3(tmp.transform.localScale),
                });
            }
            labelInfo = infos;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Frame SceneView tightly on tank from front-left looking into cavity
        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            var look = new Vector3((x0 + x1) * 0.5f, surfY, (z0 + z1) * 0.5f);
            view.LookAt(look, Quaternion.Euler(35f, 15f, 0f), 0.85f);
            view.Repaint();
        }

        var vb = BoundsOf(vol);
        board.SetActive(false);
        Capture("19_BrothOnly_Front.png",
            new Vector3((x0 + x1) * 0.5f, 1.15f, mouthMinZ - 1.05f),
            new Vector3((x0 + x1) * 0.5f, surfY, (z0 + z1) * 0.5f), 36f);
        Capture("20_BrothOnly_High.png",
            new Vector3((x0 + x1) * 0.5f - 0.35f, 1.55f, (z0 + z1) * 0.5f - 0.55f),
            new Vector3((x0 + x1) * 0.5f, surfY, (z0 + z1) * 0.5f), 40f);
        board.SetActive(true);
        Capture("21_TextFacingPlayer.png",
            new Vector3(mb.center.x, 1.3f, mb.min.z - 1.4f),
            new Vector3(mb.center.x, 1.2f, mb.min.z - 0.25f), 32f);

        bool clearFront = vb.min.z > innerFrontZ + 0.01f;
        bool clearSides = vb.min.x > innerLeftX && vb.max.x < innerRightX;

        return Json(new Dictionary<string, object>
        {
            ["inner"] = new Dictionary<string, object>
            {
                ["frontZ"] = Round(innerFrontZ),
                ["backZ"] = Round(innerBackZ),
                ["leftX"] = Round(innerLeftX),
                ["rightX"] = Round(innerRightX),
            },
            ["volume"] = BoundsDict(vb),
            ["clearFront"] = clearFront,
            ["clearSides"] = clearSides,
            ["gapFront"] = Round(vb.min.z - innerFrontZ),
            ["gapL"] = Round(vb.min.x - innerLeftX),
            ["gapR"] = Round(innerRightX - vb.max.x),
            ["boardEuler"] = V3(board.transform.eulerAngles),
            ["step1Forward"] = V3(board.transform.Find("Step_1").forward),
            ["labels"] = labelInfo,
        });
    }

    static GameObject MakePrim(string name, PrimitiveType type, Material mat, GameObject parent, Vector3 pos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        go.transform.SetParent(parent.transform, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.identity);
        go.transform.localScale = scale;
        return go;
    }

    static void Capture(string file, Vector3 pos, Vector3 look, float fov)
    {
        Directory.CreateDirectory(ShotDir);
        var camGo = new GameObject("_TEMP_VerifyCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f; cam.fieldOfView = fov;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.17f, 0.2f);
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
        if (obj is System.Collections.IEnumerable en && !(obj is string))
        {
            var parts = new List<string>();
            foreach (var item in en) parts.Add(Json(item));
            return "[" + string.Join(",", parts) + "]";
        }
        return "\"" + obj + "\"";
    }
}
