using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Repair ChainAssembly gap in Unity local mesh space (avoids FBX axis double-convert).
/// Also ensure broth uses tank-collider cavity and basket uses hole shader.
/// </summary>
public static class ChickenBroth_RepairChainInUnity
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string PrefabPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab";
    const string OrigFbx = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.fbx";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        // Restore ORIGINAL chain mesh from main FBX first (undo bad patch)
        Mesh origChain = null, origBasket = null;
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(OrigFbx))
        {
            if (a is Mesh m)
            {
                if (m.name == "ChainAssembly") origChain = m;
                if (m.name == "AromaticsBasket_Mesh") origBasket = m;
            }
        }
        if (origChain == null) return "{\"error\":\"orig chain missing\"}";

        Mesh repaired = BuildRepairedChain(origChain);
        AssetDatabase.CreateAsset(UnityEngine.Object.Instantiate(repaired),
            "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChainAssembly_Repaired.asset");
        // CreateAsset needs the mesh itself saved properly:
        var path = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChainAssembly_Repaired.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
            AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(repaired, path);
        AssetDatabase.SaveAssets();

        void Apply(GameObject root)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.name == "ChainAssembly")
                    mf.sharedMesh = repaired;
                // keep basket from orig OR patched-with-UV — prefer orig geo + hole shader
                if (mf.name == "AromaticsBasket_Mesh" && origBasket != null)
                    mf.sharedMesh = origBasket;
            }
        }

        var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        Apply(prefab);
        PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefab);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        Apply(machine);

        // Broth fill again with strong front inset
        RefillBroth(machine);

        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board != null) board.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var chain = machine.GetComponentsInChildren<Transform>(true).First(t => t.name == "ChainAssembly");
        var hook = machine.GetComponentsInChildren<Transform>(true).First(t => t.name == "DetachableHook");
        var cb = chain.GetComponent<Renderer>().bounds;
        var hb = hook.GetComponent<Renderer>().bounds;
        var comps = CountComponents(repaired);

        Capture("41_ChainRepaired.png",
            cb.center + new Vector3(0.1f, 0.05f, -0.15f), cb.center, 28f);
        var vol = GameObject.Find("ChickenBrothVolume_Blockout");
        Capture("42_BrothAndBasket.png",
            vol.GetComponent<Renderer>().bounds.center + new Vector3(-0.05f, 0.5f, -0.65f),
            vol.GetComponent<Renderer>().bounds.center, 36f);

        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(cb.center, Quaternion.Euler(40f, 40f, 0f), 0.28f);
            view.Repaint();
        }
        if (board != null) board.SetActive(true);

        return Json(new Dictionary<string, object>
        {
            ["origVerts"] = origChain.vertexCount,
            ["repairedVerts"] = repaired.vertexCount,
            ["components"] = comps.count,
            ["maxCenterGap"] = Round(comps.maxGap),
            ["gapToHook"] = Round(Vector3.Distance(cb.ClosestPoint(hb.center), hb.ClosestPoint(cb.center))),
            ["chainWorld"] = BoundsDict(cb),
        });
    }

    static Mesh BuildRepairedChain(Mesh src)
    {
        // Work in mesh local space
        var verts = src.vertices.ToList();
        var norms = src.normals.ToList();
        var tris = src.triangles.ToList();

        // Components via triangle adjacency
        var adj = Enumerable.Range(0, verts.Count).Select(_ => new List<int>()).ToArray();
        for (int i = 0; i < tris.Count; i += 3)
        {
            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
            adj[a].Add(b); adj[a].Add(c); adj[b].Add(a); adj[b].Add(c); adj[c].Add(a); adj[c].Add(b);
        }
        var visited = new bool[verts.Count];
        var comps = new List<List<int>>();
        for (int i = 0; i < verts.Count; i++)
        {
            if (visited[i]) continue;
            var stack = new Stack<int>(); stack.Push(i); visited[i] = true;
            var comp = new List<int>();
            while (stack.Count > 0)
            {
                int cur = stack.Pop(); comp.Add(cur);
                foreach (var n in adj[cur]) if (!visited[n]) { visited[n] = true; stack.Push(n); }
            }
            comps.Add(comp);
        }

        Vector3 Center(List<int> c)
        {
            Vector3 s = Vector3.zero;
            foreach (var i in c) s += verts[i];
            return s / c.Count;
        }

        // Sort along longest PCA-ish axis of all centers = chain direction
        var centers = comps.Select(Center).ToList();
        Vector3 mean = centers.Aggregate(Vector3.zero, (a, b) => a + b) / centers.Count;
        // Use axis with largest center variance
        Vector3 axis = Vector3.up;
        float bestVar = -1f;
        foreach (var cand in new[] { Vector3.right, Vector3.up, Vector3.forward })
        {
            float v = centers.Sum(c => { float d = Vector3.Dot(c - mean, cand); return d * d; });
            if (v > bestVar) { bestVar = v; axis = cand; }
        }
        var order = Enumerable.Range(0, comps.Count).OrderBy(i => Vector3.Dot(centers[i], axis)).ToList();

        float MinGap(List<int> a, List<int> b)
        {
            float best = float.MaxValue;
            foreach (var i in a)
                foreach (var j in b)
                    best = Mathf.Min(best, Vector3.Distance(verts[i], verts[j]));
            return best;
        }

        int gapAfter = -1; float gapSize = 0f;
        for (int i = 0; i < order.Count - 1; i++)
        {
            float g = MinGap(comps[order[i]], comps[order[i + 1]]);
            if (g > gapSize) { gapSize = g; gapAfter = i; }
        }

        if (gapAfter < 0 || gapSize < 0.01f)
        {
            // already fine
            var copy = UnityEngine.Object.Instantiate(src);
            copy.name = "ChainAssembly_Repaired";
            return copy;
        }

        var template = comps[order[0]];
        var aComp = comps[order[gapAfter]];
        var bComp = comps[order[gapAfter + 1]];
        Vector3 ca = Center(aComp), cb = Center(bComp);
        Vector3 dir = (cb - ca).normalized;
        // ends
        Vector3 aEnd = aComp.Select(i => verts[i]).OrderByDescending(p => Vector3.Dot(p - ca, dir)).First();
        Vector3 bStart = bComp.Select(i => verts[i]).OrderBy(p => Vector3.Dot(p - ca, dir)).First();

        // template relative
        Vector3 tCenter = Center(template);
        var tLocal = template.Select(i => verts[i] - tCenter).ToList();
        // faces of template
        var tSet = new HashSet<int>(template);
        var tFaces = new List<int[]>();
        for (int i = 0; i < tris.Count; i += 3)
        {
            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
            if (tSet.Contains(a) && tSet.Contains(b) && tSet.Contains(c))
            {
                int ia = template.IndexOf(a), ib = template.IndexOf(b), ic = template.IndexOf(c);
                tFaces.Add(new[] { ia, ib, ic });
            }
        }

        float spacing = Vector3.Distance(Center(comps[order[0]]), Center(comps[order[1]]));
        if (spacing < 1e-4f) spacing = 0.008f;
        float span = Vector3.Distance(aEnd, bStart);
        int nNew = Mathf.Max(1, Mathf.RoundToInt(span / spacing) - 1);
        while ((nNew + 1) * spacing < span * 0.9f) nNew++;

        // Build rotation 90 deg around dir for odd links
        Quaternion q90 = Quaternion.AngleAxis(90f, dir);

        for (int k = 1; k <= nNew; k++)
        {
            float t = k / (float)(nNew + 1);
            Vector3 center = Vector3.Lerp(aEnd, bStart, t);
            int baseIndex = verts.Count;
            for (int vi = 0; vi < tLocal.Count; vi++)
            {
                Vector3 off = tLocal[vi];
                if (k % 2 == 1) off = q90 * off;
                verts.Add(center + off);
                norms.Add(dir); // temp
            }
            foreach (var f in tFaces)
            {
                tris.Add(baseIndex + f[0]);
                tris.Add(baseIndex + f[1]);
                tris.Add(baseIndex + f[2]);
            }
        }

        var mesh = new Mesh { name = "ChainAssembly_Repaired" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void RefillBroth(GameObject machine)
    {
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var part10 = FindDeep(machine.transform, "part_10");
        var basketRoot = FindDeep(machine.transform, "AromaticsBasket_Root");
        var tankCol = FindDeep(machine.transform, "CookingTank_Collider");

        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y), ySpan = yMax - yMin;
        float rimBand = yMin + ySpan * 0.88f;
        var rim = verts.Where(v => v.y >= rimBand).ToList();
        float floorY = verts.Where(v => v.y > 0.45f && v.y < yMin + ySpan * 0.35f).Select(v => v.y).Average();
        float rimY = rim.Select(v => v.y).Average();
        float mouthMinX = rim.Min(v => v.x), mouthMaxX = rim.Max(v => v.x);
        float mouthMinZ = rim.Min(v => v.z), mouthMaxZ = rim.Max(v => v.z);

        Bounds colB = tankCol != null && tankCol.GetComponent<Collider>() != null
            ? tankCol.GetComponent<Collider>().bounds
            : new Bounds();

        float x0 = Mathf.Max(colB.min.x + 0.015f, mouthMinX + 0.055f);
        float x1 = Mathf.Min(colB.max.x - 0.015f, mouthMaxX - 0.055f);
        float z0 = Mathf.Max(colB.min.z + 0.015f, mouthMinZ + 0.08f);
        float z1 = Mathf.Min(colB.max.z - 0.015f, mouthMaxZ - 0.04f);
        float y0 = floorY + 0.006f;
        float y1 = Mathf.Clamp(surface.position.y, y0 + 0.04f, rimY - 0.015f);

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
            float tLen = Mathf.Min(0.16f, (x1 - x0) * 0.4f);
            float tWid = Mathf.Min(0.09f, (z1 - z0) * 0.45f);
            float tH = Mathf.Min(0.055f, (y1 - y0) * 0.7f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);
            float cx = Mathf.Clamp((x0 + x1) * 0.5f - 0.05f, x0 + tLen * 0.5f + 0.015f, x1 - tLen * 0.5f - 0.015f);
            if (cx + tLen * 0.5f > bw.min.x - 0.02f)
                cx = Mathf.Max(x0 + tLen * 0.5f + 0.015f, bw.min.x - 0.02f - tLen * 0.5f);
            float cz = Mathf.Clamp((z0 + z1) * 0.5f, z0 + tWid * 0.5f + 0.01f, z1 - tWid * 0.5f - 0.01f);
            c1.transform.position = new Vector3(cx, y0 + 0.1f, cz);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, y0 + 0.003f - b.min.y, 0f);
            b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, (y1 + 0.012f) - b.max.y, 0f);
        }
    }

    static (int count, float maxGap) CountComponents(Mesh mesh)
    {
        var verts = mesh.vertices;
        var tris = mesh.triangles;
        var adj = Enumerable.Range(0, verts.Length).Select(_ => new List<int>()).ToArray();
        for (int i = 0; i < tris.Length; i += 3)
        {
            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
            adj[a].Add(b); adj[a].Add(c); adj[b].Add(a); adj[b].Add(c); adj[c].Add(a); adj[c].Add(b);
        }
        var visited = new bool[verts.Length];
        var centers = new List<Vector3>();
        for (int i = 0; i < verts.Length; i++)
        {
            if (visited[i]) continue;
            var stack = new Stack<int>(); stack.Push(i); visited[i] = true;
            Vector3 sum = Vector3.zero; int n = 0;
            while (stack.Count > 0)
            {
                int cur = stack.Pop(); sum += verts[cur]; n++;
                foreach (var x in adj[cur]) if (!visited[x]) { visited[x] = true; stack.Push(x); }
            }
            centers.Add(sum / n);
        }
        centers = centers.OrderBy(c => c.y).ThenBy(c => c.z).ToList();
        float maxGap = 0f;
        for (int i = 0; i < centers.Count - 1; i++)
            maxGap = Mathf.Max(maxGap, Vector3.Distance(centers[i], centers[i + 1]));
        return (centers.Count, maxGap);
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
