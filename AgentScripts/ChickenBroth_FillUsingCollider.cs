using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Broth footprint = CookingTank_Collider XZ (true inner cavity),
/// height = measured floor → water surface. This fixes the "shifted to front" look
/// caused by using outer rim AABB which is biased toward -Z.
/// </summary>
public static class ChickenBroth_FillUsingCollider
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        var part10 = FindDeep(machine.transform, "part_10");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var basketRoot = FindDeep(machine.transform, "AromaticsBasket_Root");
        var tankCol = FindDeep(machine.transform, "CookingTank_Collider");
        if (tankCol == null) return "{\"error\":\"no CookingTank_Collider\"}";

        var col = tankCol.GetComponent<Collider>();
        Bounds cb = col.bounds;

        var worldVerts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin = worldVerts.Min(v => v.y), yMax = worldVerts.Max(v => v.y), ySpan = yMax - yMin;
        float floorY = worldVerts.Where(v => v.y > 0.45f && v.y < yMin + ySpan * 0.35f)
            .Select(v => v.y).DefaultIfEmpty(cb.min.y + 0.15f).Average();
        float rimBand = yMin + ySpan * 0.88f;
        float rimY = worldVerts.Where(v => v.y >= rimBand).Select(v => v.y).Average();

        // Collider XZ is the gameplay tank cavity — pad slightly inside walls
        const float pad = 0.018f;
        float x0 = cb.min.x + pad, x1 = cb.max.x - pad;
        float z0 = cb.min.z + pad, z1 = cb.max.z - pad;
        float y0 = Mathf.Max(floorY + 0.004f, cb.min.y + 0.12f); // collider includes cabinet below
        float y1 = Mathf.Clamp(surface.position.y, y0 + 0.04f, rimY - 0.012f);

        // Safety: don't stick past open mouth front lip
        float mouthMinZ = worldVerts.Where(v => v.y >= rimBand).Min(v => v.z);
        float mouthMaxZ = worldVerts.Where(v => v.y >= rimBand).Max(v => v.z);
        float mouthMinX = worldVerts.Where(v => v.y >= rimBand).Min(v => v.x);
        float mouthMaxX = worldVerts.Where(v => v.y >= rimBand).Max(v => v.x);
        z0 = Mathf.Max(z0, mouthMinZ + 0.02f);
        z1 = Mathf.Min(z1, mouthMaxZ - 0.01f);
        x0 = Mathf.Max(x0, mouthMinX + 0.02f);
        x1 = Mathf.Min(x1, mouthMaxX - 0.02f);

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");

        DestroyNamed("ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout");
        Prim(temp, "ChickenBrothVolume_Blockout", PrimitiveType.Cube, brothMat,
            new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, y1 - y0, z1 - z0));
        Prim(temp, "ChickenBrothSurface_Blockout", PrimitiveType.Cylinder, brothMat,
            new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, 0.0015f, z1 - z0));

        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null)
        {
            var bw = BoundsOf(basketRoot.gameObject);
            float tLen = Mathf.Min(0.16f, (x1 - x0) * 0.35f);
            float tWid = Mathf.Min(0.09f, (z1 - z0) * 0.35f);
            float tH = Mathf.Min(0.055f, (y1 - y0) * 0.65f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);
            float cx = (x0 + x1) * 0.5f - 0.04f;
            if (cx + tLen * 0.5f > bw.min.x - 0.02f)
                cx = Mathf.Max(x0 + tLen * 0.5f + 0.01f, bw.min.x - 0.02f - tLen * 0.5f);
            float cz = Mathf.Clamp((z0 + z1) * 0.45f, z0 + tWid * 0.5f + 0.01f, z1 - tWid * 0.5f - 0.01f);
            c1.transform.position = new Vector3(cx, y0 + 0.1f, cz);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, y0 + 0.003f - b.min.y, 0f);
            b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, (y1 + 0.012f) - b.max.y, 0f);
        }

        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board) board.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var vb = BoundsOf(GameObject.Find("ChickenBrothVolume_Blockout"));
        Capture("48_BrothColliderFill.png",
            new Vector3(vb.center.x, 1.35f, mouthMinZ - 1.05f),
            vb.center, 40f);

        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(vb.center, Quaternion.Euler(60f, 10f, 0f), 0.8f);
            view.Repaint();
        }
        if (board) board.SetActive(true);

        float colArea = (cb.size.x - 2 * pad) * (cb.size.z - 2 * pad);
        return Json(new Dictionary<string, object>
        {
            ["collider"] = BoundsDict(cb),
            ["volume"] = BoundsDict(vb),
            ["fillVsColliderXZ"] = Round((vb.size.x * vb.size.z) / (cb.size.x * cb.size.z)),
            ["centerDeltaFromCol"] = V3(vb.center - cb.center),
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
        cam.enabled = false; cam.nearClipPlane = 0.02f; cam.farClipPlane = 40f; cam.fieldOfView = fov;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.14f, 0.16f);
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
