using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Sync basket/chain from repaired assets, restore URP Lit mesh-hole material (fix console error),
/// and fill broth to the open tank mouth. Scene: AdjustedPrototype only.
/// </summary>
public static class ChickenBroth_SyncAndFixAll
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string PrefabPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab";
    const string OrigFbx = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.fbx";
    const string ChainAsset = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChainAssembly_Repaired.asset";
    const string MatPath = "Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_BasketFineMesh.mat";
    const string PerfMatPath = "Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_PerforatedTray.mat";
    const string AlphaPath = "Assets/Art/Textures/Kitchen/ChickenBrothMachine/ChickenBroth_BasketFineMesh_Alpha.png";
    const string BaseAlphaPath = "Assets/Art/Textures/Kitchen/ChickenBrothMachine/ChickenBroth_BasketFineMesh_BaseWithAlpha.png";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        // 1) Restore BasketFineMesh to URP Lit AlphaClip — removes custom-shader console errors
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var basketMat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        var alphaTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseAlphaPath)
                       ?? AssetDatabase.LoadAssetAtPath<Texture2D>(AlphaPath);
        SetupBasketCutout(basketMat, lit, alphaTex);

        // Ensure perforated tray still has alpha clip (part_10 UV faces)
        var perf = AssetDatabase.LoadAssetAtPath<Material>(PerfMatPath);
        if (perf != null && !perf.IsKeywordEnabled("_ALPHATEST_ON"))
        {
            perf.EnableKeyword("_ALPHATEST_ON");
            perf.SetFloat("_AlphaClip", 1f);
            perf.SetOverrideTag("RenderType", "TransparentCutout");
            perf.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(perf);
        }

        // 2) Chain: use Unity-repaired mesh (14 links, continuous in local space)
        var repaired = AssetDatabase.LoadAssetAtPath<Mesh>(ChainAsset);
        Mesh origChain = null, origBasket = null;
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(OrigFbx))
        {
            if (a is Mesh m)
            {
                if (m.name == "ChainAssembly") origChain = m;
                if (m.name == "AromaticsBasket_Mesh") origBasket = m;
            }
        }
        if (repaired == null && origChain != null)
        {
            // rebuild if missing
            repaired = RebuildChain(origChain);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(ChainAsset) != null)
                AssetDatabase.DeleteAsset(ChainAsset);
            AssetDatabase.CreateAsset(repaired, ChainAsset);
            AssetDatabase.SaveAssets();
        }

        // Generate box UVs on a writable basket mesh copy so alpha tiling works
        Mesh basketWithUv = null;
        if (origBasket != null)
        {
            basketWithUv = UnityEngine.Object.Instantiate(origBasket);
            basketWithUv.name = "AromaticsBasket_Mesh_UV";
            GenerateBoxUVs(basketWithUv, 8f);
            var bPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/AromaticsBasket_Mesh_UV.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(bPath) != null) AssetDatabase.DeleteAsset(bPath);
            AssetDatabase.CreateAsset(basketWithUv, bPath);
            AssetDatabase.SaveAssets();
            basketWithUv = AssetDatabase.LoadAssetAtPath<Mesh>(bPath);
        }

        var chrome = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_ChromeMetal.mat");
        var flatInt = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_Stainless_Interior_NoUV.mat");

        void ApplyMeshes(GameObject root)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.name == "ChainAssembly" && repaired != null)
                {
                    mf.sharedMesh = repaired;
                    var r = mf.GetComponent<MeshRenderer>();
                    if (r != null && chrome != null) r.sharedMaterials = new[] { chrome };
                }
                if (mf.name == "AromaticsBasket_Mesh" && basketWithUv != null)
                {
                    mf.sharedMesh = basketWithUv;
                    var r = mf.GetComponent<MeshRenderer>();
                    if (r != null)
                    {
                        var mats = r.sharedMaterials;
                        if (mats.Length >= 3)
                        {
                            // Frame stays metal; fine-mesh walls get cutout; chrome trim
                            if (flatInt != null) mats[0] = flatInt;
                            mats[1] = basketMat;
                            // Also put cutout on frame-like walls that should look perforated
                            // Keep slot0 as solid frame if needed — Blender uses slot1 for mesh walls.
                            if (chrome != null) mats[2] = chrome;
                        }
                        r.sharedMaterials = mats;
                        // Apply cutout to BOTH slot0 and slot1 for denser hole look on cage
                        if (mats.Length >= 2)
                        {
                            mats[0] = basketMat;
                            mats[1] = basketMat;
                            r.sharedMaterials = mats;
                        }
                    }
                }
            }
        }

        var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        ApplyMeshes(prefab);
        PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefab);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        ApplyMeshes(machine);

        // 3) Broth: fill open mouth with small insets (user: 要铺满汤槽)
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout") ?? new GameObject("_TEMP_ChickenBroth_Blockout");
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

        // Fill nearly full — only thin wall clearance
        const float insetXZ = 0.032f;
        float x0 = mouthMinX + insetXZ, x1 = mouthMaxX - insetXZ;
        float z0 = mouthMinZ + 0.040f; // slightly more on front lip
        float z1 = mouthMaxZ - 0.030f;
        float y0 = floorY + 0.005f;
        float y1 = Mathf.Clamp(surface.position.y, y0 + 0.04f, rimY - 0.012f);

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        if (brothMat != null && brothMat.HasProperty("_BaseColor"))
        {
            var c = brothMat.GetColor("_BaseColor");
            c.a = 0.5f;
            brothMat.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(brothMat);
        }

        DestroyNamed("ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout");
        Prim(temp, "ChickenBrothVolume_Blockout", PrimitiveType.Cube, brothMat,
            new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, y1 - y0, z1 - z0));
        Prim(temp, "ChickenBrothSurface_Blockout", PrimitiveType.Cylinder, brothMat,
            new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, 0.0015f, z1 - z0));

        // Chicken reseat
        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null && basketRoot != null)
        {
            var bw = BoundsOf(basketRoot.gameObject);
            float tLen = Mathf.Min(0.17f, (x1 - x0) * 0.38f);
            float tWid = Mathf.Min(0.095f, (z1 - z0) * 0.4f);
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

        // Hide workflow text for clean view; keep in scene
        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board != null) board.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var vb = BoundsOf(GameObject.Find("ChickenBrothVolume_Blockout"));
        Capture("44_FilledBroth.png",
            new Vector3((x0 + x1) * 0.5f, 1.35f, mouthMinZ - 0.95f),
            new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f), 38f);
        var chainT = FindDeep(machine.transform, "ChainAssembly");
        Capture("45_ChainAndMesh.png",
            BoundsOf(chainT.gameObject).center + new Vector3(0.12f, 0.08f, -0.18f),
            BoundsOf(chainT.gameObject).center, 32f);

        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f),
                Quaternion.Euler(55f, 20f, 0f), 0.7f);
            view.Repaint();
        }

        return Json(new Dictionary<string, object>
        {
            ["basketShader"] = basketMat.shader.name,
            ["basketAlphaClip"] = basketMat.IsKeywordEnabled("_ALPHATEST_ON"),
            ["chainMesh"] = repaired != null ? repaired.name : null,
            ["chainVerts"] = repaired != null ? repaired.vertexCount : 0,
            ["volume"] = BoundsDict(vb),
            ["mouthSize"] = V3(new Vector3(mouthMaxX - mouthMinX, rimY - floorY, mouthMaxZ - mouthMinZ)),
            ["fillRatioXZ"] = Round((vb.size.x * vb.size.z) / ((mouthMaxX - mouthMinX) * (mouthMaxZ - mouthMinZ))),
            ["insetFront"] = Round(vb.min.z - mouthMinZ),
            ["insetSide"] = Round(vb.min.x - mouthMinX),
        });
    }

    static void SetupBasketCutout(Material mat, Shader lit, Texture2D alphaTex)
    {
        mat.shader = lit;
        // Clear unknown props from custom shader
        if (alphaTex != null)
        {
            // If alpha is grayscale holes on white, pack into base map alpha via existing BaseWithAlpha if present
            var packed = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseAlphaPath);
            mat.SetTexture("_BaseMap", packed != null ? packed : alphaTex);
        }
        mat.SetColor("_BaseColor", new Color(0.82f, 0.84f, 0.86f, 1f));
        mat.SetFloat("_Metallic", 0.85f);
        mat.SetFloat("_Smoothness", 0.48f);
        mat.SetFloat("_Cull", 0f); // double sided
        mat.SetFloat("_AlphaClip", 1f);
        mat.SetFloat("_Cutoff", 0.4f);
        mat.SetFloat("_AlphaToMask", 1f);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.SetOverrideTag("RenderType", "TransparentCutout");
        mat.renderQueue = (int)RenderQueue.AlphaTest;
        mat.SetFloat("_Surface", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.One);
        mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
        mat.SetFloat("_ZWrite", 1f);
        // Tiling for denser holes if using grid alpha without UV bake
        if (mat.HasProperty("_BaseMap"))
            mat.SetTextureScale("_BaseMap", new Vector2(6f, 6f));
        EditorUtility.SetDirty(mat);
    }

    static void GenerateBoxUVs(Mesh mesh, float tiles)
    {
        var v = mesh.vertices;
        var n = mesh.normals;
        var uv = new Vector2[v.Length];
        var b = mesh.bounds;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i];
            Vector3 nn = n.Length == v.Length ? n[i] : Vector3.up;
            Vector3 an = new Vector3(Mathf.Abs(nn.x), Mathf.Abs(nn.y), Mathf.Abs(nn.z));
            if (an.y >= an.x && an.y >= an.z)
                uv[i] = new Vector2((p.x - b.min.x) / Mathf.Max(1e-5f, b.size.x), (p.z - b.min.z) / Mathf.Max(1e-5f, b.size.z));
            else if (an.x >= an.z)
                uv[i] = new Vector2((p.z - b.min.z) / Mathf.Max(1e-5f, b.size.z), (p.y - b.min.y) / Mathf.Max(1e-5f, b.size.y));
            else
                uv[i] = new Vector2((p.x - b.min.x) / Mathf.Max(1e-5f, b.size.x), (p.y - b.min.y) / Mathf.Max(1e-5f, b.size.y));
            uv[i] *= tiles;
        }
        mesh.uv = uv;
    }

    static Mesh RebuildChain(Mesh src)
    {
        // Same algorithm as ChickenBroth_RepairChainInUnity
        var verts = src.vertices.ToList();
        var tris = src.triangles.ToList();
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
            var st = new Stack<int>(); st.Push(i); visited[i] = true;
            var comp = new List<int>();
            while (st.Count > 0)
            {
                int cur = st.Pop(); comp.Add(cur);
                foreach (var n in adj[cur]) if (!visited[n]) { visited[n] = true; st.Push(n); }
            }
            comps.Add(comp);
        }
        Vector3 Center(List<int> c) { Vector3 s = Vector3.zero; foreach (var i in c) s += verts[i]; return s / c.Count; }
        var centers = comps.Select(Center).ToList();
        Vector3 mean = centers.Aggregate(Vector3.zero, (a, b) => a + b) / centers.Count;
        Vector3 axis = Vector3.up; float bestVar = -1f;
        foreach (var cand in new[] { Vector3.right, Vector3.up, Vector3.forward })
        {
            float vv = centers.Sum(c => { float d = Vector3.Dot(c - mean, cand); return d * d; });
            if (vv > bestVar) { bestVar = vv; axis = cand; }
        }
        var order = Enumerable.Range(0, comps.Count).OrderBy(i => Vector3.Dot(centers[i], axis)).ToList();
        float MinGap(List<int> a, List<int> b)
        {
            float best = float.MaxValue;
            foreach (var i in a) foreach (var j in b) best = Mathf.Min(best, Vector3.Distance(verts[i], verts[j]));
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
            var copy = UnityEngine.Object.Instantiate(src); copy.name = "ChainAssembly_Repaired"; return copy;
        }
        var template = comps[order[0]];
        var aComp = comps[order[gapAfter]];
        var bComp = comps[order[gapAfter + 1]];
        Vector3 ca = Center(aComp), cb = Center(bComp);
        Vector3 dir = (cb - ca).normalized;
        Vector3 aEnd = aComp.Select(i => verts[i]).OrderByDescending(p => Vector3.Dot(p - ca, dir)).First();
        Vector3 bStart = bComp.Select(i => verts[i]).OrderBy(p => Vector3.Dot(p - ca, dir)).First();
        Vector3 tCenter = Center(template);
        var tLocal = template.Select(i => verts[i] - tCenter).ToList();
        var tSet = new HashSet<int>(template);
        var tFaces = new List<int[]>();
        for (int i = 0; i < tris.Count; i += 3)
        {
            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
            if (tSet.Contains(a) && tSet.Contains(b) && tSet.Contains(c))
                tFaces.Add(new[] { template.IndexOf(a), template.IndexOf(b), template.IndexOf(c) });
        }
        float spacing = Vector3.Distance(Center(comps[order[0]]), Center(comps[order[1]]));
        if (spacing < 1e-4f) spacing = 0.008f;
        float span = Vector3.Distance(aEnd, bStart);
        int nNew = Mathf.Max(1, Mathf.RoundToInt(span / spacing) - 1);
        while ((nNew + 1) * spacing < span * 0.9f) nNew++;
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
            }
            foreach (var f in tFaces) { tris.Add(baseIndex + f[0]); tris.Add(baseIndex + f[1]); tris.Add(baseIndex + f[2]); }
        }
        var mesh = new Mesh { name = "ChainAssembly_Repaired" };
        mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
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
