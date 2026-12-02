using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Final settle: mouth-inset broth (proven tighter), text board yaw 180 facing player,
/// inspect/fix station labels, frame Scene view, save shots.
/// </summary>
public static class ChickenBroth_Settle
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

        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y), ySpan = yMax - yMin;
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

        // Tight liquid box — large front inset so yellow never kisses outer fascia
        float x0 = mouthMinX + 0.11f;
        float x1 = mouthMaxX - 0.11f;
        float z0 = mouthMinZ + 0.125f; // front inset
        float z1 = mouthMaxZ - 0.06f;
        float surfY = Mathf.Clamp(surface.position.y, floorY + 0.03f, rimY - 0.02f);
        float y0 = floorY + 0.008f;
        float y1 = surfY;

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");
        if (brothMat != null && brothMat.HasProperty("_BaseColor"))
        {
            var c = brothMat.GetColor("_BaseColor");
            c.a = 0.5f;
            brothMat.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(brothMat);
        }

        DestroyNamed("ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout",
            "TankInterior_DimBox");

        var vol = Prim(temp, "ChickenBrothVolume_Blockout", PrimitiveType.Cube, brothMat,
            new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, y1 - y0, z1 - z0));
        Prim(temp, "ChickenBrothSurface_Blockout", PrimitiveType.Cylinder, brothMat,
            new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, 0.0015f, z1 - z0));

        var fats = new GameObject("BrothFatSpots_Blockout");
        fats.transform.SetParent(temp.transform, false);
        var rng = new System.Random(9);
        for (int i = 0; i < 4; i++)
        {
            var s = Prim(fats, "Fat_" + i, PrimitiveType.Sphere, fatMat,
                new Vector3(
                    Mathf.Lerp(x0 + 0.02f, x1 - 0.02f, (float)rng.NextDouble()),
                    y1 + 0.001f,
                    Mathf.Lerp(z0 + 0.01f, z1 - 0.01f, (float)rng.NextDouble())),
                Vector3.one);
            float r = 0.008f + (float)rng.NextDouble() * 0.01f;
            s.transform.localScale = new Vector3(r, 0.0015f, r * 0.75f);
        }

        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null)
        {
            var group = GameObject.Find("WholeChickens_Blockout") ?? new GameObject("WholeChickens_Blockout");
            group.transform.SetParent(temp.transform, false);
            if (c1.transform.parent != group.transform) c1.transform.SetParent(group.transform, true);
            var bw = BoundsOf(basket.gameObject);
            float tLen = Mathf.Min(0.13f, (x1 - x0) * 0.42f);
            float tWid = Mathf.Min(0.065f, (z1 - z0) * 0.42f);
            float tH = Mathf.Min(0.048f, (y1 - y0) * 0.65f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);
            float cx = (x0 + x1) * 0.5f - 0.03f;
            if (cx + tLen * 0.5f > bw.min.x - 0.015f)
                cx = bw.min.x - 0.015f - tLen * 0.5f;
            cx = Mathf.Clamp(cx, x0 + tLen * 0.5f + 0.01f, x1 - tLen * 0.5f - 0.01f);
            float cz = Mathf.Clamp((z0 + z1) * 0.5f, z0 + tWid * 0.5f + 0.008f, z1 - tWid * 0.5f - 0.008f);
            c1.transform.position = new Vector3(cx, y0 + 0.12f, cz);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, y0 + 0.003f - b.min.y, 0f);
            b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, (y1 + 0.012f) - b.max.y, 0f);
        }

        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            string n = t.name;
            if (n.Contains("Facing") || n.Contains("ActualFront") || n.Contains("TargetFront")
                || n.Contains("Locator") || n == "TankInterior_DimBox")
                t.gameObject.SetActive(false);
        }

        // Workflow steps — parent yaw 180 faces player at -Z
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                     .Where(t => t.name == "WorkflowSteps_Blockout").Select(t => t.gameObject).ToList())
            UnityEngine.Object.DestroyImmediate(t);

        var mb = BoundsOf(machine);
        var board = new GameObject("WorkflowSteps_Blockout");
        board.transform.SetParent(temp.transform, false);
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.14f, mb.min.z - 0.32f);
        board.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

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
            go.transform.localPosition = new Vector3(0f, -i * 0.052f, 0f);
            go.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 1.6f;
            tmp.color = new Color(1f, 0.93f, 0.45f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(2.5f, 0.055f);
        }

        // Station labels — any text component
        var labelsRoot = GameObject.Find("_TempStationLabels");
        var labelReport = new List<Dictionary<string, object>>();
        if (labelsRoot != null)
        {
            foreach (var tmp in labelsRoot.GetComponentsInChildren<TMP_Text>(true))
            {
                var e = tmp.transform.eulerAngles;
                // Face into room (-Z) like the workflow board
                tmp.transform.rotation = Quaternion.Euler(e.x, 180f, e.z);
                var ls = tmp.transform.localScale;
                if (ls.x < 0f) tmp.transform.localScale = new Vector3(Mathf.Abs(ls.x), ls.y, ls.z);
                labelReport.Add(new Dictionary<string, object>
                {
                    ["name"] = tmp.gameObject.name,
                    ["text"] = tmp.text,
                    ["euler"] = V3(tmp.transform.eulerAngles),
                    ["forward"] = V3(tmp.transform.forward),
                    ["type"] = tmp.GetType().Name
                });
            }
            foreach (var tm in labelsRoot.GetComponentsInChildren<TextMesh>(true))
            {
                var e = tm.transform.eulerAngles;
                tm.transform.rotation = Quaternion.Euler(e.x, 180f, e.z);
                var ls = tm.transform.localScale;
                if (ls.x < 0f) tm.transform.localScale = new Vector3(Mathf.Abs(ls.x), ls.y, ls.z);
                labelReport.Add(new Dictionary<string, object>
                {
                    ["name"] = tm.gameObject.name,
                    ["text"] = tm.text,
                    ["euler"] = V3(tm.transform.eulerAngles),
                    ["forward"] = V3(tm.transform.forward),
                    ["type"] = "TextMesh"
                });
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(
                new Vector3((x0 + x1) * 0.5f, surfY + 0.02f, (z0 + z1) * 0.5f),
                Quaternion.Euler(40f, 20f, 0f),
                0.75f);
            view.Repaint();
        }

        var vb = BoundsOf(vol);
        board.SetActive(false);
        Capture("22_Settle_Broth.png",
            new Vector3((x0 + x1) * 0.5f, 1.2f, mouthMinZ - 1.0f),
            new Vector3((x0 + x1) * 0.5f, surfY, (z0 + z1) * 0.5f), 34f);
        board.SetActive(true);
        Capture("23_Settle_Text.png",
            new Vector3(mb.center.x, 1.25f, mb.min.z - 1.35f),
            new Vector3(mb.center.x, 1.15f, mb.min.z - 0.3f), 30f);

        // Also capture SceneView to disk if possible
        if (view != null)
        {
            view.Repaint();
            // Force a camera-like shot from SceneView orientation is hard; rely on Capture above.
        }

        return Json(new Dictionary<string, object>
        {
            ["volume"] = BoundsDict(vb),
            ["frontInset"] = Round(vb.min.z - mouthMinZ),
            ["sideL"] = Round(vb.min.x - mouthMinX),
            ["sideR"] = Round(mouthMaxX - vb.max.x),
            ["backInset"] = Round(mouthMaxZ - vb.max.z),
            ["yOk"] = vb.min.y >= floorY - 0.01f && vb.max.y <= rimY,
            ["stepForward"] = V3(board.transform.Find("Step_1").forward),
            ["boardYaw"] = 180f,
            ["labels"] = labelReport,
        });
    }

    static GameObject Prim(GameObject parent, string name, PrimitiveType type, Material mat, Vector3 pos, Vector3 scale)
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
        cam.backgroundColor = new Color(0.14f, 0.16f, 0.19f);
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
