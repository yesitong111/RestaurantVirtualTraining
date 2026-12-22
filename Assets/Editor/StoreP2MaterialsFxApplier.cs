#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// P2: fix FX_Bubbles/FX_Steam NULL mats; apply metal_plate to stainless;
    /// retune water/lighting. Prefers existing assets; does not rewrite state machines.
    /// </summary>
    public static class StoreP2MaterialsFxApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string MetalPlateTex = "Assets/Art/Textures/Store/Environment/Metal_Plate/metal_plate_Diffuse_2k.jpg";
        const string ParticleMat = "Assets/Art/Materials/M_HotWater_Particle.mat";

        [MenuItem("RestaurantVirtualTraining/Store/P2 Apply Materials + FX Fix")]
        public static void ApplyFromMenu()
        {
            var msg = Apply();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("P2 Materials FX", msg, "OK");
        }

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("P2 Materials+FX");
            report.AppendLine(FixBrothFxNullMaterials());
            report.AppendLine(ApplyStainlessBaseMaps());
            report.AppendLine(RetuneWaterSurfaces());
            report.AppendLine(RetuneUniqueShellTiles());
            report.AppendLine(SoftenCeilingLighting());
            report.AppendLine(EnsureGlassReadable());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string FixBrothFxNullMaterials()
        {
            var particle = AssetDatabase.LoadAssetAtPath<Material>(ParticleMat);
            if (particle == null) return "FX: M_HotWater_Particle missing";

            int n = 0;
            // Scene instances
            foreach (var name in new[] { "FX_Bubbles", "FX_Steam" })
            {
                var go = GameObject.Find(name);
                if (go == null)
                {
                    // may be inactive — search all
                    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                    {
                        if (t.name == name) { go = t.gameObject; break; }
                    }
                }
                if (go == null) continue;
                var r = go.GetComponent<ParticleSystemRenderer>();
                if (r == null) continue;
                r.sharedMaterial = particle;
                n++;
            }

            // Prefab asset so future instances inherit
            var prefabPath = "Assets/Art/Models/Kitchen/BrothPrep/BrothPot_Station.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                int pn = 0;
                foreach (var r in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    if (r.gameObject.name != "FX_Bubbles" && r.gameObject.name != "FX_Steam") continue;
                    if (r.sharedMaterial == null)
                    {
                        r.sharedMaterial = particle;
                        pn++;
                    }
                }
                if (pn > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    n += pn;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return $"FX: assigned HotWater_Particle to Bubbles/Steam (scene+prefab) n={n}";
        }

        static string ApplyStainlessBaseMaps()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MetalPlateTex);
            if (tex == null) return "stainless: metal_plate tex missing";

            int n = 0;
            n += PatchStainless("Assets/Art/Materials/Kitchen/M_Boiler_Stainless.mat", tex, 0.55f, 0.62f, new Vector2(2.5f, 2.5f));
            n += PatchStainless("Assets/Art/Materials/Kitchen/BrothPrep/M_BrothPot_Stainless.mat", tex, 0.50f, 0.58f, new Vector2(2.0f, 2.0f));
            n += PatchStainless("Assets/Art/Materials/Kitchen/Workstation/M_Workstation_Stainless.mat", tex, 0.45f, 0.55f, new Vector2(2.0f, 2.0f));

            // Soften boiler body chrome plastic if BaseMap present but metal=1/smooth=1
            var body = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/M_Boiler_Body.mat");
            if (body != null)
            {
                if (body.HasProperty("_Metallic")) body.SetFloat("_Metallic", 0.65f);
                if (body.HasProperty("_Smoothness")) body.SetFloat("_Smoothness", 0.55f);
                EditorUtility.SetDirty(body);
                n++;
            }

            // Serving counter steel tone if present
            var serving = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Food/Tableware/M_ServingCounter_Steel.mat");
            if (serving != null && tex != null)
            {
                if (serving.HasProperty("_BaseMap") && serving.GetTexture("_BaseMap") == null)
                {
                    serving.SetTexture("_BaseMap", tex);
                    serving.SetTextureScale("_BaseMap", new Vector2(1.5f, 1.5f));
                }
                if (serving.HasProperty("_Metallic")) serving.SetFloat("_Metallic", 0.55f);
                if (serving.HasProperty("_Smoothness")) serving.SetFloat("_Smoothness", 0.50f);
                EditorUtility.SetDirty(serving);
                n++;
            }

            return $"stainless: BaseMap+retune n={n}";
        }

        static int PatchStainless(string path, Texture2D tex, float metallic, float smooth, Vector2 tiling)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) return 0;
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", new Color(0.92f, 0.93f, 0.94f, 1f));
            EditorUtility.SetDirty(mat);
            return 1;
        }

        static string RetuneWaterSurfaces()
        {
            int n = 0;
            // Slightly clearer hot water surface for readable steam/bubble context
            var surf = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_HotWater_Surface.mat");
            if (surf != null && surf.HasProperty("_BaseColor"))
            {
                surf.SetColor("_BaseColor", new Color(0.58f, 0.70f, 0.76f, 0.50f));
                EditorUtility.SetDirty(surf);
                n++;
            }
            var vol = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_HotWater_Volume.mat");
            if (vol != null && vol.HasProperty("_BaseColor"))
            {
                vol.SetColor("_BaseColor", new Color(0.52f, 0.66f, 0.72f, 0.28f));
                EditorUtility.SetDirty(vol);
                n++;
            }
            var broth = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/BrothPrep/M_BrothPrep_Liquid.mat");
            if (broth != null)
            {
                if (broth.HasProperty("_Smoothness")) broth.SetFloat("_Smoothness", Mathf.Min(0.85f, broth.GetFloat("_Smoothness")));
                EditorUtility.SetDirty(broth);
                n++;
            }

            // Ensure noodle boiler bubble/steam particles keep particle mat
            foreach (var name in new[] { "HotWaterBubbles_PS", "HotWaterSteam_PS" })
            {
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                {
                    if (t.name != name) continue;
                    var r = t.GetComponent<ParticleSystemRenderer>();
                    if (r != null && r.sharedMaterial == null)
                    {
                        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ParticleMat);
                        n++;
                    }
                }
            }
            return $"water/FX retune n={n}";
        }

        static string RetuneUniqueShellTiles()
        {
            var unique = GameObject.Find("StoreShell_Unique_V02");
            if (unique == null) return "tiles: no Unique shell";

            // Prefer subtler dining wall (avoid log-cabin scale) on Wall_Right only via MPB-like shared instance
            var wallRight = unique.transform.Find("Envelope/Wall_Right");
            var longWhite = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Art/Materials/Store/Environment/M_Store_Wall_LongWhiteTiles.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            int n = 0;
            if (wallRight != null && longWhite != null)
            {
                var ren = wallRight.GetComponent<Renderer>();
                if (ren != null)
                {
                    // Upper wall white tile; keep wood only as a short baseboard strip if missing
                    ren.sharedMaterial = longWhite;
                    n++;
                }
            }

            // Floor tiling denser for Unique floor (instance material so KE inactive mats unaffected if shared)
            var floor = unique.transform.Find("Envelope/Floor_Unique");
            if (floor != null)
            {
                var ren = floor.GetComponent<Renderer>();
                var src = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat");
                if (ren != null && src != null)
                {
                    var inst = new Material(src);
                    inst.name = "M_Store_Floor_GreyTiles_Unique_P2";
                    if (inst.HasProperty("_BaseMap"))
                        inst.SetTextureScale("_BaseMap", new Vector2(5f, 5f));
                    var matPath = "Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles_Unique_P2.mat";
                    AssetDatabase.CreateAsset(inst, matPath);
                    ren.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    n++;
                }
            }

            // Optional wood baseboard along dining wall
            if (wallRight != null && wood != null)
            {
                var existing = unique.transform.Find("Envelope/Baseboard_Right_Dining");
                if (existing == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "Baseboard_Right_Dining";
                    go.transform.SetParent(unique.transform.Find("Envelope"), true);
                    go.transform.position = new Vector3(2.90f, 0.08f, 1.30f);
                    go.transform.localScale = new Vector3(0.06f, 0.16f, 8.8f);
                    Object.DestroyImmediate(go.GetComponent<Collider>());
                    go.GetComponent<Renderer>().sharedMaterial = wood;
                    n++;
                }
            }

            return $"tiles/wall retune n={n}";
        }

        static string SoftenCeilingLighting()
        {
            int n = 0;
            var lamps = GameObject.Find("CeilingLamps_V02");
            if (lamps != null)
            {
                foreach (var light in lamps.GetComponentsInChildren<Light>(true))
                {
                    light.intensity = Mathf.Clamp(light.intensity, 0.4f, 1.6f);
                    light.range = Mathf.Min(light.range, 4.5f);
                    light.shadows = LightShadows.Soft;
                    n++;
                }
            }
            // Unique ceiling material: reduce specular punch if Lit
            var ceil = GameObject.Find("Ceiling_Unique");
            if (ceil != null)
            {
                var ren = ceil.GetComponent<Renderer>();
                var src = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Art/Materials/Store/Environment/M_Store_Ceiling_Interior.mat");
                if (ren != null && src != null)
                {
                    var inst = new Material(src);
                    inst.name = "M_Store_Ceiling_Interior_P2";
                    if (inst.HasProperty("_Smoothness")) inst.SetFloat("_Smoothness", 0.25f);
                    if (inst.HasProperty("_Metallic")) inst.SetFloat("_Metallic", 0f);
                    var path = "Assets/Art/Materials/Store/Environment/M_Store_Ceiling_Interior_P2.mat";
                    AssetDatabase.CreateAsset(inst, path);
                    ren.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
                    n++;
                }
            }
            return $"lighting soften n={n}";
        }

        static string EnsureGlassReadable()
        {
            var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");
            if (glass == null) return "glass: missing";
            if (glass.HasProperty("_BaseColor"))
            {
                var c = glass.GetColor("_BaseColor");
                // Slightly clearer, less foggy cyan
                glass.SetColor("_BaseColor", new Color(0.82f, 0.90f, 0.93f, Mathf.Clamp(c.a, 0.18f, 0.32f)));
            }
            if (glass.HasProperty("_Smoothness")) glass.SetFloat("_Smoothness", 0.92f);
            if (glass.HasProperty("_Metallic")) glass.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(glass);
            return "glass: clearer Mat_DoorGlass";
        }
    }
}
#endif
