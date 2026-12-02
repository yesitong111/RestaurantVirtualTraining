using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 1) Import patched basket+chain FBX (UVs + repaired middle links)
/// 2) Restore BasketFineMesh alpha-cutout (Voronoi bake / hole grid)
/// 3) Refill broth to fill the open tank mouth
/// Scene-only for AdjustedPrototype; also updates prefab meshes/mats.
/// </summary>
public static class ChickenBroth_FixBasketChainBroth
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string PrefabPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab";
    const string PatchFbx = "Assets/Art/Models/Kitchen/ChickenBrothMachine/AromaticsBasket_Chain_Patched.fbx";
    const string MatDir = "Assets/Art/Materials/Kitchen/ChickenBrothMachine";
    const string TexDir = "Assets/Art/Textures/Kitchen/ChickenBrothMachine";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        AssetDatabase.ImportAsset(PatchFbx, ImportAssetOptions.ForceUpdate);
        var fbxImporter = AssetImporter.GetAtPath(PatchFbx) as ModelImporter;
        if (fbxImporter != null)
        {
            fbxImporter.materialImportMode = ModelImporterMaterialImportMode.None;
            fbxImporter.importAnimation = false;
            fbxImporter.importBlendShapes = false;
            fbxImporter.SaveAndReimport();
        }

        // Build alpha-ready base map from bake (RGB metal, A = holes)
        var bakePath = TexDir + "/ChickenBroth_BasketFineMesh_AlphaBake.png";
        var bake = AssetDatabase.LoadAssetAtPath<Texture2D>(bakePath);
        var gridPath = TexDir + "/ChickenBroth_BasketFineMesh_Alpha.png";
        var grid = AssetDatabase.LoadAssetAtPath<Texture2D>(gridPath);
        EnsureReadable(bakePath);
        EnsureReadable(gridPath);
        bake = AssetDatabase.LoadAssetAtPath<Texture2D>(bakePath);
        grid = AssetDatabase.LoadAssetAtPath<Texture2D>(gridPath);

        var baseMapPath = TexDir + "/ChickenBroth_BasketFineMesh_BaseWithAlpha.png";
        BuildBaseWithAlpha(bake, grid, baseMapPath);
        AssetDatabase.ImportAsset(baseMapPath, ImportAssetOptions.ForceUpdate);
        var baseImporter = AssetImporter.GetAtPath(baseMapPath) as TextureImporter;
        if (baseImporter != null)
        {
            baseImporter.sRGBTexture = true;
            baseImporter.alphaSource = TextureImporterAlphaSource.FromInput;
            baseImporter.alphaIsTransparency = true;
            baseImporter.SaveAndReimport();
        }
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(baseMapPath);

        // Restore basket fine mesh material as alpha cutout, double-sided
        var basketMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_ChickenBroth_BasketFineMesh.mat");
        SetupCutoutMeshMat(basketMat, baseMap);

        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_ChickenBroth_ChromeMetal.mat");
        var flatInterior = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_ChickenBroth_Stainless_Interior_NoUV.mat");

        // Load meshes from patch FBX
        var assets = AssetDatabase.LoadAllAssetsAtPath(PatchFbx);
        Mesh basketMesh = null, chainMesh = null;
        foreach (var a in assets)
        {
            if (a is Mesh mesh)
            {
                if (mesh.name.IndexOf("AromaticsBasket_Mesh", StringComparison.OrdinalIgnoreCase) >= 0
                    || mesh.name.IndexOf("Basket", StringComparison.OrdinalIgnoreCase) >= 0 && basketMesh == null)
                    basketMesh = mesh;
                if (mesh.name.IndexOf("Chain", StringComparison.OrdinalIgnoreCase) >= 0)
                    chainMesh = mesh;
            }
        }
        // Fallback by triangle count
        if (basketMesh == null || chainMesh == null)
        {
            var meshes = assets.OfType<Mesh>().OrderByDescending(m => m.triangles.Length).ToList();
            if (basketMesh == null && meshes.Count > 0) basketMesh = meshes[0];
            if (chainMesh == null && meshes.Count > 1) chainMesh = meshes.Last();
        }

        void ApplyMeshesAndMats(GameObject root)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.name.IndexOf("AromaticsBasket_Mesh", StringComparison.OrdinalIgnoreCase) >= 0 && basketMesh != null)
                {
                    mf.sharedMesh = basketMesh;
                    var r = mf.GetComponent<MeshRenderer>();
                    if (r != null)
                    {
                        var mats = r.sharedMaterials;
                        // Keep 3 slots: interior / fine mesh / chrome
                        if (mats.Length >= 3)
                        {
                            if (flatInterior != null) mats[0] = flatInterior;
                            mats[1] = basketMat;
                            if (chrome != null) mats[2] = chrome;
                        }
                        else if (mats.Length == 1)
                        {
                            mats[0] = basketMat;
                        }
                        else
                        {
                            for (int i = 0; i < mats.Length; i++)
                                if (mats[i] != null && mats[i].name.Contains("BasketFineMesh"))
                                    mats[i] = basketMat;
                        }
                        r.sharedMaterials = mats;
                    }
                }
                if (mf.name.IndexOf("ChainAssembly", StringComparison.OrdinalIgnoreCase) >= 0 && chainMesh != null)
                {
                    mf.sharedMesh = chainMesh;
                    var r = mf.GetComponent<MeshRenderer>();
                    if (r != null && chrome != null)
                        r.sharedMaterials = new[] { chrome };
                }
            }
        }

        // Prefab
        var prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        ApplyMeshesAndMats(prefabRoot);
        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        // Scene
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        if (machine == null) return "{\"error\":\"no machine\"}";
        ApplyMeshesAndMats(machine);

        // --- Broth fills tank mouth ---
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        if (temp == null)
        {
            temp = new GameObject("_TEMP_ChickenBroth_Blockout");
        }
        var part10 = FindDeep(machine.transform, "part_10");
        var basketRoot = FindDeep(machine.transform, "AromaticsBasket_Root");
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
            : BoundsOf(basketRoot.gameObject).min.y - 0.004f;

        float mouthMinX = rimVerts.Min(v => v.x), mouthMaxX = rimVerts.Max(v => v.x);
        float mouthMinZ = rimVerts.Min(v => v.z), mouthMaxZ = rimVerts.Max(v => v.z);

        // Fill the slot: modest wall inset (~4cm), broth should reach under/through basket
        const float inset = 0.045f;
        float x0 = mouthMinX + inset, x1 = mouthMaxX - inset;
        float z0 = mouthMinZ + inset, z1 = mouthMaxZ - inset;
        float surfY = Mathf.Clamp(surface.position.y, floorY + 0.04f, rimY - 0.015f);
        float y0 = floorY + 0.006f;
        float y1 = surfY;

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");
        if (brothMat != null && brothMat.HasProperty("_BaseColor"))
        {
            var c = brothMat.GetColor("_BaseColor");
            c.a = 0.55f;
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

        var fats = new GameObject("BrothFatSpots_Blockout");
        fats.transform.SetParent(temp.transform, false);
        var rng = new System.Random(4);
        for (int i = 0; i < 6; i++)
        {
            var s = Prim(fats, "Fat_" + i, PrimitiveType.Sphere, fatMat,
                new Vector3(
                    Mathf.Lerp(x0 + 0.03f, x1 - 0.03f, (float)rng.NextDouble()),
                    y1 + 0.001f,
                    Mathf.Lerp(z0 + 0.02f, z1 - 0.02f, (float)rng.NextDouble())),
                Vector3.one);
            float r = 0.01f + (float)rng.NextDouble() * 0.014f;
            s.transform.localScale = new Vector3(r, 0.0015f, r * 0.75f);
        }

        // Reseat chicken inside filled broth, clear of basket
        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null)
        {
            var bw = BoundsOf(basketRoot.gameObject);
            float tLen = Mathf.Min(0.18f, (x1 - x0) * 0.35f);
            float tWid = Mathf.Min(0.10f, (z1 - z0) * 0.45f);
            float tH = Mathf.Min(0.06f, (y1 - y0) * 0.7f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);
            float cx = (x0 + x1) * 0.5f - 0.06f;
            if (cx + tLen * 0.5f > bw.min.x - 0.02f)
                cx = bw.min.x - 0.02f - tLen * 0.5f;
            cx = Mathf.Clamp(cx, x0 + tLen * 0.5f + 0.02f, x1 - tLen * 0.5f - 0.02f);
            float cz = Mathf.Clamp((z0 + z1) * 0.5f, z0 + tWid * 0.5f + 0.02f, z1 - tWid * 0.5f - 0.02f);
            c1.transform.position = new Vector3(cx, y0 + 0.15f, cz);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, y0 + 0.004f - b.min.y, 0f);
            b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, (y1 + 0.015f) - b.max.y, 0f);
        }

        // Hide debug helpers / keep workflow text but don't focus shots on it
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            string n = t.name;
            if (n.Contains("Facing") || n.Contains("ActualFront") || n.Contains("TargetFront")
                || n.Contains("Locator") || n == "TankInterior_DimBox" || n == "_TEMP_YawTest")
                t.gameObject.SetActive(false);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var vol = GameObject.Find("ChickenBrothVolume_Blockout");
        var vb = BoundsOf(vol);
        var chain = FindDeep(machine.transform, "ChainAssembly");
        var hook = FindDeep(machine.transform, "DetachableHook");
        var basketMf = FindDeep(machine.transform, "AromaticsBasket_Mesh");
        float gap = 0f;
        if (chain != null && hook != null)
        {
            var cb = BoundsOf(chain.gameObject);
            var hb = BoundsOf(hook.gameObject);
            gap = Vector3.Distance(cb.ClosestPoint(hb.center), hb.ClosestPoint(cb.center));
        }

        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board != null) board.SetActive(false);
        Capture("32_BrothFillsTank.png",
            new Vector3((x0 + x1) * 0.5f - 0.2f, 1.45f, mouthMinZ - 0.85f),
            new Vector3((x0 + x1) * 0.5f, surfY, (z0 + z1) * 0.5f), 40f);
        Capture("33_BasketMeshAndChain.png",
            new Vector3(BoundsOf(basketRoot.gameObject).center.x + 0.15f, 1.15f, mouthMinZ - 0.55f),
            BoundsOf(basketRoot.gameObject).center + new Vector3(0f, 0.05f, 0.05f), 35f);
        if (board != null) board.SetActive(true);

        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(BoundsOf(basketRoot.gameObject).center, Quaternion.Euler(50f, 30f, 0f), 0.55f);
            view.Repaint();
        }

        var bm = basketMf != null ? basketMf.GetComponent<MeshFilter>().sharedMesh : null;
        return Json(new Dictionary<string, object>
        {
            ["basketMesh"] = basketMesh != null ? basketMesh.name : null,
            ["chainMesh"] = chainMesh != null ? chainMesh.name : null,
            ["basketHasUV"] = bm != null && bm.uv != null && bm.uv.Length == bm.vertexCount,
            ["basketVerts"] = bm != null ? bm.vertexCount : 0,
            ["chainGap"] = Round(gap),
            ["volume"] = BoundsDict(vb),
            ["mouth"] = new Dictionary<string, object>
            {
                ["min"] = V3(new Vector3(mouthMinX, floorY, mouthMinZ)),
                ["max"] = V3(new Vector3(mouthMaxX, rimY, mouthMaxZ))
            },
            ["inset"] = inset,
            ["fillsMouth"] = vb.min.x >= mouthMinX && vb.max.x <= mouthMaxX
                             && vb.min.z >= mouthMinZ && vb.max.z <= mouthMaxZ,
            ["baseMap"] = baseMapPath,
        });
    }

    static void SetupCutoutMeshMat(Material mat, Texture2D baseMap)
    {
        mat.shader = Shader.Find("Universal Render Pipeline/Lit");
        mat.SetTexture("_BaseMap", baseMap);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Metallic", 0.85f);
        mat.SetFloat("_Smoothness", 0.45f);
        mat.SetFloat("_Cull", 0f); // double sided — mesh looks open from inside
        mat.SetFloat("_AlphaClip", 1f);
        mat.SetFloat("_Cutoff", 0.35f);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.SetOverrideTag("RenderType", "TransparentCutout");
        mat.renderQueue = (int)RenderQueue.AlphaTest;
        mat.SetFloat("_Surface", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.One);
        mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
        mat.SetFloat("_ZWrite", 1f);
        mat.SetFloat("_AlphaToMask", 1f);
        EditorUtility.SetDirty(mat);
    }

    static void BuildBaseWithAlpha(Texture2D bake, Texture2D grid, string outPath)
    {
        // Prefer bake if it has content; else use tiling grid baked into 1k
        Texture2D src = bake != null ? bake : grid;
        int w = 1024, h = 1024;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
        Color metal = new Color(0.78f, 0.80f, 0.82f, 1f);

        if (src != null)
        {
            // Sample source into alpha; RGB = metal * alpha brightness for nicer look
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float v = (y + 0.5f) / h;
                Color s = src.GetPixelBilinear(u, v);
                float a = Mathf.Max(s.r, Mathf.Max(s.g, s.b));
                // bake: white=solid, black=hole. Keep as-is.
                tex.SetPixel(x, y, new Color(metal.r, metal.g, metal.b, a));
            }
        }
        else if (grid != null)
        {
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = ((x + 0.5f) / w) * 8f;
                float v = ((y + 0.5f) / h) * 8f;
                Color s = grid.GetPixelBilinear(u - Mathf.Floor(u), v - Mathf.Floor(v));
                // grid: black dots on white → holes where dark
                float a = Mathf.Max(s.r, Mathf.Max(s.g, s.b));
                tex.SetPixel(x, y, new Color(metal.r, metal.g, metal.b, a));
            }
        }
        else
        {
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, metal);
        }
        tex.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), outPath.Replace('/', Path.DirectorySeparatorChar)),
            tex.EncodeToPNG());
        // Absolute write for safety
        var abs = Path.GetFullPath(outPath);
        if (!abs.StartsWith(Path.GetFullPath("Assets")))
            abs = Path.Combine(Application.dataPath, "..", outPath);
        abs = Path.GetFullPath(outPath.StartsWith("Assets")
            ? Path.Combine(Directory.GetParent(Application.dataPath).FullName, outPath)
            : outPath);
        Directory.CreateDirectory(Path.GetDirectoryName(abs));
        File.WriteAllBytes(abs, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    static void EnsureReadable(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        if (!imp.isReadable)
        {
            imp.isReadable = true;
            imp.SaveAndReimport();
        }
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
        return "\"" + obj + "\"";
    }
}
