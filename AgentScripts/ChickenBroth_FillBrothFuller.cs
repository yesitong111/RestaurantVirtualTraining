using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_FillBrothFuller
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

        var worldVerts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin = worldVerts.Min(v => v.y), yMax = worldVerts.Max(v => v.y), ySpan = yMax - yMin;
        float rimBand = yMin + ySpan * 0.88f;
        var rimVerts = worldVerts.Where(v => v.y >= rimBand).ToList();
        float floorY = worldVerts.Where(v => v.y > 0.45f && v.y < yMin + ySpan * 0.35f)
            .Select(v => v.y).DefaultIfEmpty(0.69f).Average();
        float rimY = rimVerts.Select(v => v.y).OrderBy(y => y).Skip(rimVerts.Count / 10)
            .Take(Mathf.Max(1, rimVerts.Count * 8 / 10)).Average();
        float mouthMinX = rimVerts.Min(v => v.x), mouthMaxX = rimVerts.Max(v => v.x);
        float mouthMinZ = rimVerts.Min(v => v.z), mouthMaxZ = rimVerts.Max(v => v.z);

        // Near-full fill of the open tank
        float x0 = mouthMinX + 0.022f, x1 = mouthMaxX - 0.022f;
        float z0 = mouthMinZ + 0.028f, z1 = mouthMaxZ - 0.022f;
        float y0 = floorY + 0.004f;
        float y1 = Mathf.Clamp(surface.position.y, y0 + 0.04f, rimY - 0.012f);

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
            float tLen = Mathf.Min(0.17f, (x1 - x0) * 0.35f);
            float tWid = Mathf.Min(0.095f, (z1 - z0) * 0.35f);
            float tH = Mathf.Min(0.055f, (y1 - y0) * 0.7f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);
            float cx = (x0 + x1) * 0.5f - 0.05f;
            if (cx + tLen * 0.5f > bw.min.x - 0.02f)
                cx = Mathf.Max(x0 + tLen * 0.5f + 0.015f, bw.min.x - 0.02f - tLen * 0.5f);
            float cz = Mathf.Clamp((z0 + z1) * 0.5f, z0 + tWid * 0.5f + 0.01f, z1 - tWid * 0.5f - 0.01f);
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
        float mouthArea = (mouthMaxX - mouthMinX) * (mouthMaxZ - mouthMinZ);
        Capture("46_BrothFull.png",
            new Vector3((x0 + x1) * 0.5f, 1.4f, mouthMinZ - 1.0f),
            new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f), 40f);

        if (board) board.SetActive(true);

        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(vb.center, Quaternion.Euler(58f, 15f, 0f), 0.75f);
            view.Repaint();
        }

        return "{\"fillRatio\":" + ((vb.size.x * vb.size.z) / mouthArea).ToString("0.###")
            + ",\"size\":[" + vb.size.x + "," + vb.size.y + "," + vb.size.z + "]"
            + ",\"center\":[" + vb.center.x + "," + vb.center.y + "," + vb.center.z + "]}";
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
}
