using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_FixBrothToCollider
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string PatchFbx = "Assets/Art/Models/Kitchen/ChickenBrothMachine/AromaticsBasket_Chain_Patched.fbx";
    const string PrefabPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab";
    const string MatDir = "Assets/Art/Materials/Kitchen/ChickenBrothMachine";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        // Re-copy latest blender export
        var src = @"G:\RestaurantVirtualTraining_Art\Export_FBX\ChickenBrothMachine_Patches\AromaticsBasket_Chain_Patched.fbx";
        var dst = Path.Combine(Directory.GetParent(Application.dataPath).FullName, PatchFbx.Replace('/', Path.DirectorySeparatorChar));
        File.Copy(src, dst, true);
        AssetDatabase.ImportAsset(PatchFbx, ImportAssetOptions.ForceUpdate);

        var basketMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_ChickenBroth_BasketFineMesh.mat");
        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_ChickenBroth_ChromeMetal.mat");
        var flatInterior = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_ChickenBroth_Stainless_Interior_NoUV.mat");

        Mesh basketMesh = null, chainMesh = null;
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(PatchFbx))
        {
            if (a is Mesh mesh)
            {
                if (mesh.name.IndexOf("AromaticsBasket_Mesh", StringComparison.OrdinalIgnoreCase) >= 0)
                    basketMesh = mesh;
                if (mesh.name.IndexOf("Chain", StringComparison.OrdinalIgnoreCase) >= 0)
                    chainMesh = mesh;
            }
        }

        void ApplyMeshes(GameObject root)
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
                        if (mats.Length >= 3)
                        {
                            if (flatInterior != null) mats[0] = flatInterior;
                            mats[1] = basketMat;
                            if (chrome != null) mats[2] = chrome;
                        }
                        r.sharedMaterials = mats;
                    }
                }
                if (mf.name.IndexOf("ChainAssembly", StringComparison.OrdinalIgnoreCase) >= 0 && chainMesh != null)
                {
                    mf.sharedMesh = chainMesh;
                    var r = mf.GetComponent<MeshRenderer>();
                    if (r != null && chrome != null) r.sharedMaterials = new[] { chrome };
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

        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var basketRoot = FindDeep(machine.transform, "AromaticsBasket_Root");
        var part10 = FindDeep(machine.transform, "part_10");
        var tankCol = FindDeep(machine.transform, "CookingTank_Collider");

        // Prefer physics collider bounds as true inner cavity
        Bounds cavity;
        string cavitySource;
        if (tankCol != null)
        {
            var col = tankCol.GetComponent<Collider>();
            cavity = col != null ? col.bounds : BoundsOf(tankCol.gameObject);
            cavitySource = "CookingTank_Collider";
        }
        else
        {
            // Fallback: mouth with larger front inset
            var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices
                .Select(v => part10.TransformPoint(v)).ToList();
            float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y), ySpan = yMax - yMin;
            float rimBand = yMin + ySpan * 0.88f;
            var rimVerts = verts.Where(v => v.y >= rimBand).ToList();
            float mouthMinX = rimVerts.Min(v => v.x), mouthMaxX = rimVerts.Max(v => v.x);
            float mouthMinZ = rimVerts.Min(v => v.z), mouthMaxZ = rimVerts.Max(v => v.z);
            float floorY = verts.Where(v => v.y > 0.45f && v.y < yMin + ySpan * 0.35f).Select(v => v.y).DefaultIfEmpty(0.69f).Average();
            float rimY = rimVerts.Select(v => v.y).Average();
            cavity = new Bounds();
            cavity.SetMinMax(
                new Vector3(mouthMinX + 0.06f, floorY + 0.006f, mouthMinZ + 0.08f),
                new Vector3(mouthMaxX - 0.06f, Mathf.Clamp(surface.position.y, floorY + 0.04f, rimY - 0.02f), mouthMaxZ - 0.05f));
            cavitySource = "mouth+inset";
        }

        // Shrink slightly so we never kiss walls
        const float pad = 0.012f;
        float x0 = cavity.min.x + pad, x1 = cavity.max.x - pad;
        float z0 = cavity.min.z + pad, z1 = cavity.max.z - pad;
        float y0 = cavity.min.y + 0.002f;
        float y1 = Mathf.Min(cavity.max.y, surface.position.y);

        // If collider is taller/wrong, clamp to measured floor/surface
        var verts2 = part10.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(v => part10.TransformPoint(v)).ToList();
        float yMin2 = verts2.Min(v => v.y), yMax2 = verts2.Max(v => v.y), ySpan2 = yMax2 - yMin2;
        float floorY2 = verts2.Where(v => v.y > 0.45f && v.y < yMin2 + ySpan2 * 0.35f).Select(v => v.y).DefaultIfEmpty(0.69f).Average();
        float rimBand2 = yMin2 + ySpan2 * 0.88f;
        float rimY2 = verts2.Where(v => v.y >= rimBand2).Select(v => v.y).Average();
        y0 = Mathf.Max(y0, floorY2 + 0.006f);
        y1 = Mathf.Clamp(surface.position.y, y0 + 0.04f, rimY2 - 0.015f);

        // XZ: also clamp into open mouth with safer front inset
        float mouthMinX2 = verts2.Where(v => v.y >= rimBand2).Min(v => v.x);
        float mouthMaxX2 = verts2.Where(v => v.y >= rimBand2).Max(v => v.x);
        float mouthMinZ2 = verts2.Where(v => v.y >= rimBand2).Min(v => v.z);
        float mouthMaxZ2 = verts2.Where(v => v.y >= rimBand2).Max(v => v.z);
        x0 = Mathf.Max(x0, mouthMinX2 + 0.055f);
        x1 = Mathf.Min(x1, mouthMaxX2 - 0.055f);
        z0 = Mathf.Max(z0, mouthMinZ2 + 0.075f); // strong front inset past outer lip
        z1 = Mathf.Min(z1, mouthMaxZ2 - 0.04f);

        var brothMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_ChickenBroth.mat");
        var fatMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Materials/Kitchen/_TEMP_ChickenBroth_Blockout/M_TEMP_BrothFatSpot.mat");

        DestroyNamed("ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout");
        Prim(temp, "ChickenBrothVolume_Blockout", PrimitiveType.Cube, brothMat,
            new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, y1 - y0, z1 - z0));
        Prim(temp, "ChickenBrothSurface_Blockout", PrimitiveType.Cylinder, brothMat,
            new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, 0.0015f, z1 - z0));

        var fats = new GameObject("BrothFatSpots_Blockout");
        fats.transform.SetParent(temp.transform, false);
        var rng = new System.Random(6);
        for (int i = 0; i < 6; i++)
        {
            var s = Prim(fats, "Fat_" + i, PrimitiveType.Sphere, fatMat,
                new Vector3(
                    Mathf.Lerp(x0 + 0.03f, x1 - 0.03f, (float)rng.NextDouble()),
                    y1 + 0.001f,
                    Mathf.Lerp(z0 + 0.02f, z1 - 0.02f, (float)rng.NextDouble())),
                Vector3.one);
            float r = 0.01f + (float)rng.NextDouble() * 0.012f;
            s.transform.localScale = new Vector3(r, 0.0015f, r * 0.7f);
        }

        var c1 = FindInc("WholeChicken_Blockout_01");
        if (c1 != null)
        {
            var bw = BoundsOf(basketRoot.gameObject);
            float tLen = Mathf.Min(0.16f, (x1 - x0) * 0.4f);
            float tWid = Mathf.Min(0.09f, (z1 - z0) * 0.45f);
            float tH = Mathf.Min(0.055f, (y1 - y0) * 0.7f);
            c1.transform.rotation = Quaternion.identity;
            c1.transform.localScale = new Vector3(tLen / 0.24f, tH / 0.10f, tWid / 0.14f);
            float cx = (x0 + x1) * 0.5f - 0.05f;
            if (cx + tLen * 0.5f > bw.min.x - 0.02f)
                cx = bw.min.x - 0.02f - tLen * 0.5f;
            cx = Mathf.Clamp(cx, x0 + tLen * 0.5f + 0.015f, x1 - tLen * 0.5f - 0.015f);
            float cz = Mathf.Clamp((z0 + z1) * 0.5f, z0 + tWid * 0.5f + 0.01f, z1 - tWid * 0.5f - 0.01f);
            c1.transform.position = new Vector3(cx, y0 + 0.12f, cz);
            var b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, y0 + 0.003f - b.min.y, 0f);
            b = BoundsOf(c1);
            c1.transform.position += new Vector3(0f, (y1 + 0.012f) - b.max.y, 0f);
        }

        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board != null) board.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var vb = BoundsOf(GameObject.Find("ChickenBrothVolume_Blockout"));
        Capture("35_BrothInCavity.png",
            new Vector3((x0 + x1) * 0.5f, 1.25f, mouthMinZ2 - 1.0f),
            new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f), 36f);
        Capture("36_BasketTop.png",
            BoundsOf(basketRoot.gameObject).center + new Vector3(0.25f, 0.45f, -0.35f),
            BoundsOf(basketRoot.gameObject).center + new Vector3(0f, 0.02f, 0.02f), 40f);

        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(new Vector3((x0 + x1) * 0.5f, y1, (z0 + z1) * 0.5f), Quaternion.Euler(55f, 25f, 0f), 0.65f);
            view.Repaint();
        }

        if (board != null) board.SetActive(true);

        return Json(new Dictionary<string, object>
        {
            ["cavitySource"] = cavitySource,
            ["cavity"] = BoundsDict(cavity),
            ["volume"] = BoundsDict(vb),
            ["frontInsetFromMouth"] = Round(vb.min.z - mouthMinZ2),
            ["sideL"] = Round(vb.min.x - mouthMinX2),
            ["sideR"] = Round(mouthMaxX2 - vb.max.x),
            ["basketMeshTris"] = basketMesh != null ? basketMesh.triangles.Length / 3 : 0,
            ["chainMeshTris"] = chainMesh != null ? chainMesh.triangles.Length / 3 : 0,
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
        return "\"" + obj + "\"";
    }
}
