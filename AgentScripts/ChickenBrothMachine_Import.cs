using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class ChickenBrothMachine_Import
{
    const string FbxPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.fbx";
    const string TexDir = "Assets/Art/Textures/Kitchen/ChickenBrothMachine";
    const string MatDir = "Assets/Art/Materials/Kitchen/ChickenBrothMachine";
    const string PrefabPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab";
    const string ScenePath = "Assets/Scenes/Tests/ChickenBrothMachine_Import_Test.unity";
    const string ReportPath = "AgentScripts/ChickenBrothMachine_Import_Report.json";

    static readonly string[] RequiredTextures =
    {
        "ChickenBroth_BaseColor_4K.png",
        "ChickenBroth_MetallicRoughness_4K.png",
        "ChickenBroth_Normal_4K.png",
        "ChickenBroth_BasketFineMesh_Alpha.png",
        "ChickenBroth_PerforatedTray_Alpha.png",
        "ChickenBroth_URP_MetallicMap_4K.png",
    };

    static readonly string[] MaterialNames =
    {
        "M_ChickenBroth_Stainless_Exterior",
        "M_ChickenBroth_Stainless_Interior",
        "M_ChickenBroth_ChromeMetal",
        "M_ChickenBroth_Lid",
        "M_ChickenBroth_ControlPanel",
        "M_ChickenBroth_Button_Black",
        "M_ChickenBroth_Button_Metal",
        "M_ChickenBroth_Indicator",
        "M_ChickenBroth_Rubber",
        "M_ChickenBroth_BasketFineMesh",
        "M_ChickenBroth_PerforatedTray",
    };

    public static string All()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        ConfigureTextures();
        ConfigureFbx();
        AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();

        var mats = CreateMaterials();
        var measureBefore = MeasureImportedFbx(identityCorrection: true);
        bool needsAxis = NeedsAxisCorrection(measureBefore);
        var prefabInfo = BuildPrefab(mats, needsAxis);
        var sceneInfo = BuildTestScene(prefabInfo.rootName, needsAxis);
        var liftInfo = VerifyBasketLift();
        var perf = MeasurePerformanceInOpenScene();
        var console = CountConsole();

        var report = new Dictionary<string, object>
        {
            ["fbxPath"] = FbxPath,
            ["texturePaths"] = RequiredTextures.Select(t => TexDir + "/" + t).ToArray(),
            ["materials"] = MaterialNames.Select(m => MatDir + "/" + m + ".mat").ToArray(),
            ["prefabPath"] = PrefabPath,
            ["scenePath"] = ScenePath,
            ["boundsBeforeCorrection"] = measureBefore,
            ["needsAxisCorrection"] = needsAxis,
            ["prefab"] = prefabInfo.data,
            ["scene"] = sceneInfo,
            ["basketLift"] = liftInfo,
            ["performance"] = perf,
            ["console"] = console,
            ["notes"] = new[]
            {
                "AromaticsBasket_Mesh/ChainAssembly/DetachableHook have no UVs; BasketFineMesh uses opaque metal (real geometric holes).",
                "PerforatedTray AlphaClip applied only where UV exists (part_10 slot).",
                "No interaction scripts added. Existing noodle/workstation assets untouched."
            }
        };

        File.WriteAllText(
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath)),
            JsonEncode(report));
        AssetDatabase.SaveAssets();
        return JsonEncode(report);
    }

    public static string ConfigureOnly()
    {
        ConfigureTextures();
        ConfigureFbx();
        AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
        return "configured";
    }

    static void ConfigureTextures()
    {
        SetTexture(TexDir + "/ChickenBroth_BaseColor_4K.png", sRGB: true, normal: false, alphaIsTransparency: false);
        SetTexture(TexDir + "/ChickenBroth_MetallicRoughness_4K.png", sRGB: false, normal: false, alphaIsTransparency: false, compression: TextureImporterCompression.Uncompressed);
        SetTexture(TexDir + "/ChickenBroth_URP_MetallicMap_4K.png", sRGB: false, normal: false, alphaIsTransparency: false, compression: TextureImporterCompression.Uncompressed);
        SetTexture(TexDir + "/ChickenBroth_Normal_4K.png", sRGB: false, normal: true, alphaIsTransparency: false);
        SetTexture(TexDir + "/ChickenBroth_BasketFineMesh_Alpha.png", sRGB: false, normal: false, alphaIsTransparency: true);
        SetTexture(TexDir + "/ChickenBroth_PerforatedTray_Alpha.png", sRGB: false, normal: false, alphaIsTransparency: true);
        AssetDatabase.SaveAssets();
    }

    static void SetTexture(string path, bool sRGB, bool normal, bool alphaIsTransparency,
        TextureImporterCompression compression = TextureImporterCompression.Compressed)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
            throw new Exception("Missing texture: " + path);

        ti.sRGBTexture = sRGB;
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.alphaIsTransparency = alphaIsTransparency;
        ti.mipmapEnabled = true;
        ti.streamingMipmaps = true;
        ti.maxTextureSize = 4096;
        ti.textureCompression = compression;
        if (!normal)
            ti.textureType = TextureImporterType.Default;
        ti.SaveAndReimport();
    }

    static void ConfigureFbx()
    {
        var mi = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (mi == null)
            throw new Exception("FBX not found: " + FbxPath);

        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.meshCompression = ModelImporterMeshCompression.Off;
        mi.isReadable = false;
        mi.optimizeMeshPolygons = true;
        mi.optimizeMeshVertices = true;
        mi.importBlendShapes = false;
        mi.importVisibility = false;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.bakeAxisConversion = false; // never Bake Space Transform for this project
        mi.preserveHierarchy = true;
        mi.importNormals = ModelImporterNormals.Import;
        mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
        mi.importTangents = ModelImporterTangents.CalculateMikk;
        mi.generateSecondaryUV = false;
        mi.addCollider = false;
        mi.SaveAndReimport();
    }

    static Dictionary<string, Material> CreateMaterials()
    {
        EnsureFolder(MatDir);
        var baseMap = LoadTex(TexDir + "/ChickenBroth_BaseColor_4K.png");
        var metalMap = LoadTex(TexDir + "/ChickenBroth_URP_MetallicMap_4K.png");
        var normalMap = LoadTex(TexDir + "/ChickenBroth_Normal_4K.png");
        var trayAlpha = LoadTex(TexDir + "/ChickenBroth_PerforatedTray_Alpha.png");
        var basketAlpha = LoadTex(TexDir + "/ChickenBroth_BasketFineMesh_Alpha.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new Exception("URP/Lit shader not found");

        var result = new Dictionary<string, Material>();
        foreach (var name in MaterialNames)
        {
            var path = MatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            // Defaults: textured stainless look
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetTexture("_MetallicGlossMap", metalMap);
            mat.SetTexture("_BumpMap", normalMap);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", 0.72f);
            mat.SetFloat("_Metallic", 0.88f);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_BumpScale", 1f);
            mat.SetFloat("_WorkflowMode", 1f); // Metallic
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.SetColor("_EmissionColor", Color.black);
            DisableAlphaClip(mat);

            switch (name)
            {
                case "M_ChickenBroth_Stainless_Exterior":
                    mat.SetFloat("_Metallic", 0.88f);
                    mat.SetFloat("_Smoothness", 0.70f);
                    break;
                case "M_ChickenBroth_Stainless_Interior":
                    mat.SetFloat("_Metallic", 0.86f);
                    mat.SetFloat("_Smoothness", 0.62f);
                    break;
                case "M_ChickenBroth_ChromeMetal":
                    mat.SetFloat("_Metallic", 0.95f);
                    mat.SetFloat("_Smoothness", 0.88f);
                    break;
                case "M_ChickenBroth_Lid":
                    mat.SetFloat("_Metallic", 0.90f);
                    mat.SetFloat("_Smoothness", 0.74f);
                    break;
                case "M_ChickenBroth_ControlPanel":
                    mat.SetFloat("_Metallic", 0.35f);
                    mat.SetFloat("_Smoothness", 0.45f);
                    break;
                case "M_ChickenBroth_Button_Black":
                    mat.SetTexture("_BaseMap", null);
                    mat.SetTexture("_MetallicGlossMap", null);
                    mat.SetTexture("_BumpMap", null);
                    mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                    mat.DisableKeyword("_NORMALMAP");
                    mat.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.05f));
                    mat.SetFloat("_Metallic", 0.1f);
                    mat.SetFloat("_Smoothness", 0.35f);
                    break;
                case "M_ChickenBroth_Button_Metal":
                    mat.SetFloat("_Metallic", 0.92f);
                    mat.SetFloat("_Smoothness", 0.80f);
                    break;
                case "M_ChickenBroth_Indicator":
                    mat.SetTexture("_BaseMap", null);
                    mat.SetTexture("_MetallicGlossMap", null);
                    mat.SetTexture("_BumpMap", null);
                    mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                    mat.DisableKeyword("_NORMALMAP");
                    mat.SetColor("_BaseColor", new Color(0.15f, 0.02f, 0.02f));
                    mat.SetFloat("_Metallic", 0.2f);
                    mat.SetFloat("_Smoothness", 0.4f);
                    // Low emission reserved for later script control — keep off by default
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    mat.SetColor("_EmissionColor", new Color(0.08f, 0.01f, 0.01f));
                    break;
                case "M_ChickenBroth_Rubber":
                    mat.SetTexture("_BaseMap", null);
                    mat.SetTexture("_MetallicGlossMap", null);
                    mat.SetTexture("_BumpMap", null);
                    mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                    mat.DisableKeyword("_NORMALMAP");
                    mat.SetColor("_BaseColor", new Color(0.08f, 0.08f, 0.08f));
                    mat.SetFloat("_Metallic", 0f);
                    mat.SetFloat("_Smoothness", 0.25f);
                    break;
                case "M_ChickenBroth_BasketFineMesh":
                    // No UVs on basket meshes + real geometric holes → opaque metal.
                    // Keep alpha texture reference unused for future UV-ready LOD.
                    mat.SetFloat("_Metallic", 0.88f);
                    mat.SetFloat("_Smoothness", 0.55f);
                    _ = basketAlpha;
                    break;
                case "M_ChickenBroth_PerforatedTray":
                    // Alpha-clipped perforated region (UV present on part_10)
                    mat.SetTexture("_BaseMap", trayAlpha);
                    mat.SetTexture("_MetallicGlossMap", metalMap);
                    mat.SetTexture("_BumpMap", normalMap);
                    EnableAlphaClip(mat, 0.5f);
                    mat.SetFloat("_Metallic", 0.85f);
                    mat.SetFloat("_Smoothness", 0.55f);
                    mat.SetColor("_BaseColor", Color.white);
                    break;
            }

            EditorUtility.SetDirty(mat);
            result[name] = mat;
        }

        AssetDatabase.SaveAssets();
        return result;
    }

    static void EnableAlphaClip(Material mat, float threshold)
    {
        mat.SetFloat("_AlphaClip", 1f);
        mat.SetFloat("_Cutoff", threshold);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.SetOverrideTag("RenderType", "TransparentCutout");
        mat.renderQueue = (int)RenderQueue.AlphaTest;
        mat.SetFloat("_Surface", 0f); // Opaque + clip
        mat.SetFloat("_CastShadows", 1f);
        mat.SetFloat("_ReceiveShadows", 1f);
    }

    static void DisableAlphaClip(Material mat)
    {
        mat.SetFloat("_AlphaClip", 0f);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.SetOverrideTag("RenderType", "Opaque");
        mat.renderQueue = -1;
        mat.SetFloat("_Surface", 0f);
    }

    static Dictionary<string, object> MeasureImportedFbx(bool identityCorrection)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (asset == null)
            throw new Exception("FBX GameObject missing after import: " + FbxPath);

        var model = PrefabUtility.InstantiatePrefab(asset) as GameObject;
        try
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new Exception("No renderers in FBX");

            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
                bounds.Encapsulate(r.bounds);

            int meshCount = 0;
            long tris = 0;
            var uvInfo = new List<object>();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                meshCount++;
                tris += mf.sharedMesh.triangles.Length / 3;
                uvInfo.Add(new Dictionary<string, object>
                {
                    ["name"] = mf.name,
                    ["uv"] = mf.sharedMesh.uv != null && mf.sharedMesh.uv.Length > 0,
                    ["uv2"] = mf.sharedMesh.uv2 != null && mf.sharedMesh.uv2.Length > 0,
                    ["tris"] = mf.sharedMesh.triangles.Length / 3,
                    ["subMeshes"] = mf.sharedMesh.subMeshCount,
                });
            }

            var materialsOnModel = model.GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials)
                .Where(m => m != null)
                .Select(m => m.name.Replace(" (Instance)", ""))
                .Distinct()
                .OrderBy(n => n)
                .ToArray();

            var anchors = FindAnchors(model.transform);

            return new Dictionary<string, object>
            {
                ["rootName"] = model.name,
                ["boundsCenter"] = V3(bounds.center),
                ["boundsSize"] = V3(bounds.size),
                ["boundsMin"] = V3(bounds.min),
                ["boundsMax"] = V3(bounds.max),
                ["meshCount"] = meshCount,
                ["triangleCount"] = tris,
                ["meshUvInfo"] = uvInfo,
                ["materialsOnModel"] = materialsOnModel,
                ["anchorsWorld"] = anchors,
                ["identityCorrection"] = identityCorrection,
                ["childNames"] = Enumerable.Range(0, model.transform.childCount)
                    .Select(i => model.transform.GetChild(i).name).ToArray(),
            };
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(model);
        }
    }

    static bool NeedsAxisCorrection(Dictionary<string, object> measure)
    {
        var size = (float[])measure["boundsSize"];
        // Expected upright Unity size ≈ (0.595, 0.964, 0.573)
        float y = size[1];
        float z = size[2];
        float x = size[0];
        // If Y is the tall axis (~0.96) already → no correction.
        // If Z is tall (Blender Z still "up" in Unity) → needs AxisCorrection.
        bool yIsTall = y > x * 1.2f && y > z * 1.2f;
        bool zIsTall = z > x * 1.2f && z > y * 1.2f;
        float minY = ((float[])measure["boundsMin"])[1];
        // Feet should be near ground when upright.
        return zIsTall || !yIsTall || minY < -0.2f || minY > 0.15f;
    }

    class PrefabBuildResult
    {
        public string rootName;
        public Dictionary<string, object> data;
    }

    static PrefabBuildResult BuildPrefab(Dictionary<string, Material> mats, bool needsAxis)
    {
        // Clean previous prefab contents if present by recreating
        var root = new GameObject("ChickenBrothMachine_Root");
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        Transform parentForModel = root.transform;
        GameObject axisGo = null;
        if (needsAxis)
        {
            axisGo = new GameObject("AxisCorrection");
            axisGo.transform.SetParent(root.transform, false);
            // Match project-validated Blender Z-up → Unity Y-up isolation: +90° X
            // (same as NoodleBoiler_AxisCorrected_TEST: quat (0.707,0.707,0,0))
            axisGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            axisGo.transform.localPosition = Vector3.zero;
            axisGo.transform.localScale = Vector3.one;
            parentForModel = axisGo.transform;
        }

        var modelRoot = PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath)) as GameObject;
        modelRoot.name = "ChickenBrothMachine_FBX";
        modelRoot.transform.SetParent(parentForModel, false);
        modelRoot.transform.localPosition = Vector3.zero;
        modelRoot.transform.localRotation = Quaternion.identity;
        modelRoot.transform.localScale = Vector3.one;

        RemapMaterials(modelRoot, mats);

        // After remapping + axis, re-measure and if feet float/sink, nudge AxisCorrection only (not Root)
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);

        // If AxisCorrection used but feet not grounded, translate AxisCorrection in Y so minY≈0
        if (axisGo != null)
        {
            float lift = -bounds.min.y;
            if (Mathf.Abs(lift) > 0.001f && Mathf.Abs(lift) < 0.5f)
            {
                axisGo.transform.localPosition += new Vector3(0f, lift, 0f);
                // recompute
                bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            }
        }

        AddColliders(root, bounds);
        AddTriggerZones(root);

        // Ensure outer root identity
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        // Capture anchor locals relative to Root
        var anchorsLocal = FindAnchorsRelative(root.transform);

        EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);

        var data = new Dictionary<string, object>
        {
            ["root"] = new Dictionary<string, object>
            {
                ["position"] = V3(Vector3.zero),
                ["rotation"] = V3(Vector3.zero),
                ["scale"] = V3(Vector3.one),
            },
            ["axisCorrection"] = new Dictionary<string, object> { ["present"] = false },
        };

        // Re-read actual transforms from saved prefab
        var saved = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var axis = saved.transform.Find("AxisCorrection");
            if (axis != null)
            {
                data["axisCorrection"] = new Dictionary<string, object>
                {
                    ["present"] = true,
                    ["localPosition"] = V3(axis.localPosition),
                    ["localEuler"] = V3(axis.localEulerAngles),
                    ["localRotation"] = new float[] { axis.localRotation.x, axis.localRotation.y, axis.localRotation.z, axis.localRotation.w },
                    ["localScale"] = V3(axis.localScale),
                };
            }
            data["anchorsLocal"] = FindAnchorsRelative(saved.transform);
            data["hierarchySample"] = DumpHierarchy(saved.transform, 0, 4);
            data["bounds"] = BoundsOf(saved);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(saved);
        }

        return new PrefabBuildResult { rootName = "ChickenBrothMachine_Root", data = data };
    }

    static Dictionary<string, object> MeasurePrefabBounds()
    {
        var go = PrefabUtility.LoadPrefabContents(PrefabPath);
        try { return BoundsOf(go); }
        finally { PrefabUtility.UnloadPrefabContents(go); }
    }

    static Dictionary<string, object> BoundsOf(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        int meshCount = 0;
        long tris = 0;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            meshCount++;
            tris += mf.sharedMesh.triangles.Length / 3;
        }
        return new Dictionary<string, object>
        {
            ["center"] = V3(bounds.center),
            ["size"] = V3(bounds.size),
            ["min"] = V3(bounds.min),
            ["max"] = V3(bounds.max),
            ["meshCount"] = meshCount,
            ["triangleCount"] = tris,
        };
    }

    static void RemapMaterials(GameObject modelRoot, Dictionary<string, Material> mats)
    {
        foreach (var r in modelRoot.GetComponentsInChildren<Renderer>(true))
        {
            var shared = r.sharedMaterials;
            var replaced = new Material[shared.Length];
            for (int i = 0; i < shared.Length; i++)
            {
                var src = shared[i];
                if (src == null) { replaced[i] = null; continue; }
                string key = NormalizeMatName(src.name);
                if (mats.TryGetValue(key, out var dst))
                    replaced[i] = dst;
                else
                {
                    // fuzzy match without .001
                    var hit = mats.Keys.FirstOrDefault(k =>
                        key.Contains(k) || k.Contains(key) ||
                        NormalizeMatName(k) == key);
                    replaced[i] = hit != null ? mats[hit] : src;
                }
            }
            r.sharedMaterials = replaced;
        }
    }

    static string NormalizeMatName(string name)
    {
        name = name.Replace(" (Instance)", "").Trim();
        while (name.EndsWith(".001") || name.EndsWith(".002"))
            name = name.Substring(0, name.Length - 4);
        // Strip trailing blender numeric suffixes like " Name"
        if (!name.StartsWith("M_ChickenBroth_"))
        {
            foreach (var n in MaterialNames)
            {
                if (name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0)
                    return n;
            }
        }
        foreach (var n in MaterialNames)
        {
            if (name.Equals(n, StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith(n, StringComparison.OrdinalIgnoreCase))
                return n;
        }
        return name;
    }

    static void AddColliders(GameObject root, Bounds worldBounds)
    {
        // Convert world bounds to root-local box for main body
        var body = new GameObject("Colliders");
        body.transform.SetParent(root.transform, false);

        var main = body.AddComponent<BoxCollider>();
        // Approximate cabinet: slightly inset
        Vector3 localCenter = root.transform.InverseTransformPoint(worldBounds.center);
        Vector3 localSize = worldBounds.size;
        // Keep a conservative body box (exclude tall lid overhang a bit)
        main.center = new Vector3(localCenter.x, localCenter.y * 0.85f, localCenter.z);
        main.size = new Vector3(localSize.x * 0.95f, localSize.y * 0.75f, localSize.z * 0.95f);

        var tank = new GameObject("CookingTank_Collider");
        tank.transform.SetParent(body.transform, false);
        var tankCol = tank.AddComponent<BoxCollider>();
        tankCol.isTrigger = false;
        tankCol.center = new Vector3(localCenter.x, localSize.y * 0.55f, localCenter.z);
        tankCol.size = new Vector3(localSize.x * 0.55f, localSize.y * 0.25f, localSize.z * 0.45f);
    }

    static void AddTriggerZones(GameObject root)
    {
        // Faucet + control panel reserved trigger volumes (no IInteractable)
        Transform FindDeep(Transform t, string token)
        {
            if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindDeep(t.GetChild(i), token);
                if (f != null) return f;
            }
            return null;
        }

        var faucet = FindDeep(root.transform, "FaucetAssembly") ?? FindDeep(root.transform, "WaterOutletAnchor");
        if (faucet != null)
        {
            var go = new GameObject("Faucet_InteractionTrigger");
            go.transform.SetParent(root.transform, false);
            go.transform.position = faucet.position;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.12f, 0.12f, 0.12f);
        }

        var panel = FindDeep(root.transform, "ControlPanel");
        if (panel != null)
        {
            var go = new GameObject("ControlPanel_InteractionTrigger");
            go.transform.SetParent(root.transform, false);
            go.transform.position = panel.position;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.25f, 0.18f, 0.08f);
        }
    }

    static Dictionary<string, object> BuildTestScene(string prefabRootName, bool needsAxis)
    {
        EnsureFolder("Assets/Scenes/Tests");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Ground
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(2f, 1f, 2f);
        var groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/M_TestGround.mat");
        if (groundMat != null)
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

        // Lights
        var sun = new GameObject("MainLight");
        var sunL = sun.AddComponent<Light>();
        sunL.type = LightType.Directional;
        sunL.intensity = 1.1f;
        sunL.color = new Color(1f, 0.98f, 0.94f);
        sunL.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

        var fill = new GameObject("FillLight");
        var fillL = fill.AddComponent<Light>();
        fillL.type = LightType.Directional;
        fillL.intensity = 0.35f;
        fillL.color = new Color(0.75f, 0.85f, 1f);
        fillL.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(20f, 140f, 0f);

        // Reflection Probe
        var probeGo = new GameObject("ReflectionProbe");
        probeGo.transform.position = new Vector3(0f, 0.8f, 0f);
        var probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.size = new Vector3(4f, 3f, 4f);
        probe.intensity = 1f;

        // Prefab instance
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        instance.name = "ChickenBrothMachine";
        instance.transform.position = Vector3.zero;

        // Camera near view
        var camGo = new GameObject("CloseupCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.tag = "MainCamera";
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(1.1f, 1.05f, -1.0f);
        camGo.transform.LookAt(new Vector3(0f, 0.55f, 0f));

        // Temp view markers
        CreateMarker("View_Front", new Vector3(0f, 0.9f, -1.4f), new Color(0.2f, 0.8f, 1f));
        CreateMarker("View_Top", new Vector3(0f, 1.8f, 0f), new Color(0.2f, 1f, 0.4f));
        CreateMarker("View_Side", new Vector3(1.5f, 0.8f, 0f), new Color(1f, 0.7f, 0.2f));

        // Temporary Anchor visualization spheres (NOT in prefab)
        foreach (var t in instance.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            if (n.Contains("Anchor") || n.Contains("Target") || n.Contains("Pivot"))
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "_TEMP_" + n;
                s.transform.position = t.position;
                s.transform.localScale = Vector3.one * 0.03f;
                UnityEngine.Object.DestroyImmediate(s.GetComponent<Collider>());
                var mr = s.GetComponent<Renderer>();
                mr.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mr.sharedMaterial.color = new Color(1f, 0.2f, 0.1f, 1f);
            }
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        return new Dictionary<string, object>
        {
            ["path"] = ScenePath,
            ["needsAxis"] = needsAxis,
            ["prefabInstance"] = instance.name,
        };
    }

    static void CreateMarker(string name, Vector3 pos, Color c)
    {
        var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
        m.name = name;
        m.transform.position = pos;
        m.transform.localScale = Vector3.one * 0.08f;
        UnityEngine.Object.DestroyImmediate(m.GetComponent<Collider>());
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = c };
        m.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static Dictionary<string, object> VerifyBasketLift()
    {
        // Operate on open test scene instance
        var instance = GameObject.Find("ChickenBrothMachine");
        if (instance == null)
            return new Dictionary<string, object> { ["error"] = "ChickenBrothMachine not in scene" };

        Transform FindDeep(Transform t, string token)
        {
            if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindDeep(t.GetChild(i), token);
                if (f != null) return f;
            }
            return null;
        }

        var basket = FindDeep(instance.transform, "AromaticsBasket_Root");
        var rest = FindDeep(instance.transform, "BasketRestAnchor");
        var lift = FindDeep(instance.transform, "BasketLiftTarget");
        var hook = FindDeep(instance.transform, "DetachableHook");
        var chain = FindDeep(instance.transform, "ChainAssembly");
        var lid = FindDeep(instance.transform, "LidAssembly");
        var faucet = FindDeep(instance.transform, "FaucetAssembly");
        var tank = FindDeep(instance.transform, "CookingTank");

        if (basket == null)
            return new Dictionary<string, object> { ["error"] = "AromaticsBasket_Root not found" };

        Vector3 originalLocal = basket.localPosition;
        Vector3 originalWorld = basket.position;

        // Align check vs rest anchor
        float restDist = rest != null ? Vector3.Distance(basket.position, rest.position) : -1f;

        // Temporary lift ~0.15m in world up
        basket.position = originalWorld + Vector3.up * 0.15f;

        bool Overlaps(Transform a, Transform b)
        {
            if (a == null || b == null) return false;
            var ra = a.GetComponentsInChildren<Renderer>();
            var rb = b.GetComponentsInChildren<Renderer>();
            if (ra.Length == 0 || rb.Length == 0) return false;
            var ba = ra[0].bounds; foreach (var r in ra) ba.Encapsulate(r.bounds);
            var bb = rb[0].bounds; foreach (var r in rb) bb.Encapsulate(r.bounds);
            // Slight shrink to ignore surface contact
            ba.Expand(-0.005f);
            bb.Expand(-0.005f);
            return ba.Intersects(bb);
        }

        var result = new Dictionary<string, object>
        {
            ["restAnchorDistance"] = restDist,
            ["liftTargetDistanceAfterLift"] = lift != null ? Vector3.Distance(basket.position, lift.position) : -1f,
            ["liftHeightApplied"] = 0.15f,
            ["overlapLid"] = Overlaps(basket, lid),
            ["overlapFaucet"] = Overlaps(basket, faucet),
            ["overlapTank"] = Overlaps(basket, tank),
            ["chainMovesWithBasket"] = chain != null && chain.IsChildOf(basket),
            ["hookStaysOnTray"] = hook != null && !hook.IsChildOf(basket),
            ["hookParent"] = hook != null ? hook.parent.name : null,
            ["chainParent"] = chain != null ? chain.parent.name : null,
            ["basketOriginalLocal"] = V3(originalLocal),
        };

        // Restore
        basket.localPosition = originalLocal;
        result["restored"] = true;
        result["restoredWorld"] = V3(basket.position);
        return result;
    }

    static Dictionary<string, object> MeasurePerformanceInOpenScene()
    {
        var instance = GameObject.Find("ChickenBrothMachine");
        if (instance == null)
            return new Dictionary<string, object> { ["error"] = "no instance" };

        int meshCount = 0;
        long tris = 0;
        int rendererCount = 0;
        int materialSlots = 0;
        foreach (var mf in instance.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            meshCount++;
            tris += mf.sharedMesh.triangles.Length / 3;
        }
        foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
        {
            rendererCount++;
            materialSlots += r.sharedMaterials.Length;
        }

        return new Dictionary<string, object>
        {
            ["meshCount"] = meshCount,
            ["triangleCount"] = tris,
            ["rendererCount"] = rendererCount,
            ["materialSlots"] = materialSlots,
            ["note"] = "DrawCalls/FPS require Play Mode sampling; triangle/mesh counts measured in Edit Mode."
        };
    }

    static Dictionary<string, object> CountConsole()
    {
        // Use reflection LogEntries if available; otherwise report unknown
        try
        {
            var logEntries = Type.GetType("UnityEditor.LogEntries,UnityEditor.dll");
            if (logEntries == null)
                return new Dictionary<string, object> { ["available"] = false };

            var getCounts = logEntries.GetMethod("GetCountsByType",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            if (getCounts == null)
                return new Dictionary<string, object> { ["available"] = false };

            object[] args = new object[] { 0, 0, 0 };
            // Some Unity versions: GetCountsByType(out int error, out int warning, out int log)
            var parameters = getCounts.GetParameters();
            if (parameters.Length == 3)
            {
                getCounts.Invoke(null, args);
                return new Dictionary<string, object>
                {
                    ["available"] = true,
                    ["errors"] = args[0],
                    ["warnings"] = args[1],
                    ["logs"] = args[2],
                };
            }
        }
        catch (Exception e)
        {
            return new Dictionary<string, object> { ["available"] = false, ["exception"] = e.Message };
        }
        return new Dictionary<string, object> { ["available"] = false };
    }

    static Dictionary<string, object> FindAnchors(Transform root)
    {
        string[] names =
        {
            "WaterOutletAnchor", "WaterFlowTarget", "WaterSurfaceAnchor",
            "BasketRestAnchor", "BasketLiftTarget", "LidPivot_Anchor", "Faucet_RotationPivot"
        };
        var dict = new Dictionary<string, object>();
        foreach (var n in names)
        {
            var t = FindByNameContains(root, n);
            if (t != null)
            {
                dict[n] = new Dictionary<string, object>
                {
                    ["name"] = t.name,
                    ["world"] = V3(t.position),
                    ["local"] = V3(t.localPosition),
                    ["path"] = PathOf(t, root),
                };
            }
            else dict[n] = null;
        }
        return dict;
    }

    static Dictionary<string, object> FindAnchorsRelative(Transform root)
    {
        string[] names =
        {
            "WaterOutletAnchor", "WaterFlowTarget", "WaterSurfaceAnchor",
            "BasketRestAnchor", "BasketLiftTarget", "LidPivot_Anchor", "Faucet_RotationPivot"
        };
        var dict = new Dictionary<string, object>();
        foreach (var n in names)
        {
            var t = FindByNameContains(root, n);
            if (t != null)
            {
                Vector3 local = root.InverseTransformPoint(t.position);
                dict[n] = new Dictionary<string, object>
                {
                    ["name"] = t.name,
                    ["localPositionFromRoot"] = V3(local),
                    ["world"] = V3(t.position),
                    ["path"] = PathOf(t, root),
                };
            }
            else dict[n] = null;
        }

        // Flow direction check
        var outlet = FindByNameContains(root, "WaterOutletAnchor");
        var target = FindByNameContains(root, "WaterFlowTarget");
        if (outlet != null && target != null)
        {
            Vector3 dir = target.position - outlet.position;
            dict["_waterFlowVector"] = V3(dir);
            dict["_waterFlowDownward"] = dir.y < -0.01f;
            dict["_waterFlowDistance"] = dir.magnitude;
        }

        var rest = FindByNameContains(root, "BasketRestAnchor");
        var lift = FindByNameContains(root, "BasketLiftTarget");
        if (rest != null && lift != null)
        {
            dict["_basketLiftDelta"] = V3(lift.position - rest.position);
            dict["_basketLiftHeight"] = lift.position.y - rest.position.y;
        }
        return dict;
    }

    static Transform FindByNameContains(Transform root, string token)
    {
        if (root.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var f = FindByNameContains(root.GetChild(i), token);
            if (f != null) return f;
        }
        return null;
    }

    static string PathOf(Transform t, Transform root)
    {
        var stack = new Stack<string>();
        var cur = t;
        while (cur != null && cur != root)
        {
            stack.Push(cur.name);
            cur = cur.parent;
        }
        stack.Push(root.name);
        return string.Join("/", stack);
    }

    static string DumpHierarchy(Transform t, int depth, int maxDepth)
    {
        if (depth > maxDepth) return "";
        var sb = new StringBuilder();
        sb.AppendLine(new string(' ', depth * 2) + t.name);
        for (int i = 0; i < t.childCount; i++)
            sb.Append(DumpHierarchy(t.GetChild(i), depth + 1, maxDepth));
        return sb.ToString();
    }

    static Texture2D LoadTex(string path)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t == null) throw new Exception("Texture missing: " + path);
        return t;
    }

    static void EnsureFolder(string assetPath)
    {
        assetPath = assetPath.Replace('\\', '/');
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        var parts = assetPath.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    static float[] V3(Vector3 v) => new[] { Round(v.x), Round(v.y), Round(v.z) };
    static float Round(float v) => (float)Math.Round(v, 5);

    // Minimal JSON encoder for nested dictionaries/arrays
    static string JsonEncode(object obj)
    {
        if (obj == null) return "null";
        if (obj is string s) return "\"" + Escape(s) + "\"";
        if (obj is bool b) return b ? "true" : "false";
        if (obj is int or long or float or double or decimal)
            return Convert.ToString(obj, System.Globalization.CultureInfo.InvariantCulture);
        if (obj is float[] fa)
            return "[" + string.Join(",", fa.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";
        if (obj is string[] sa)
            return "[" + string.Join(",", sa.Select(x => "\"" + Escape(x) + "\"")) + "]";
        if (obj is IEnumerable<object> list && !(obj is IDictionary<string, object>))
            return "[" + string.Join(",", list.Select(JsonEncode)) + "]";
        if (obj is System.Collections.IEnumerable en && !(obj is string) && !(obj is IDictionary<string, object>))
        {
            var items = new List<string>();
            foreach (var it in en) items.Add(JsonEncode(it));
            return "[" + string.Join(",", items) + "]";
        }
        if (obj is IDictionary<string, object> dict)
        {
            var parts = dict.Select(kv => "\"" + Escape(kv.Key) + "\":" + JsonEncode(kv.Value));
            return "{" + string.Join(",", parts) + "}";
        }
        return "\"" + Escape(obj.ToString()) + "\"";
    }

    static string Escape(string s) =>
        s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
}
