#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using RestaurantVirtualTraining.Player;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// 见青 Ye 否决后重做：扩壳、厚玻璃、不锈钢恢复、写实家具、天空、FP手、UI。
    /// 锁定设备 Transform/Collider/父子不动；指纹须 ALL_UNCHANGED_OK。禁止 StoreP4AcceptanceApplier。
    /// </summary>
    public static class StoreYeVetoRemasterApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string TablePath = "Assets/Art/Models/Store/Furniture_YeVeto/YeTable_WoodenPedestal.fbx";
        const string StoolPath = "Assets/Art/Models/Store/Furniture_YeVeto/YeStool_WoodLeather.fbx";
        const string BanqPath = "Assets/Art/Models/Store/Furniture_YeVeto/YeBanquette_LeatherModule.fbx";
        const string HdriPath = "Assets/Art/Textures/Store/YeVeto/HDRI/kloppenheim_06_2k.hdr";

        static readonly string[] ProtectedRoots =
        {
            "NoodleBoiler_AxisCorrected_TEST",
            "ServingBowl_Root",
            "ChickenBrothMachine",
            "BrothPot_Station",
            "BrothLadle_Station",
            "SeasoningPacks",
            "SharedToppingsStation",
            "MeatChoices",
            "WorkflowIntegration_Skeleton",
            "ChickenStock_GateSkeleton"
        };

        [MenuItem("RestaurantVirtualTraining/Store/Ye Veto Remaster Apply")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("YeVetoRemaster");
            var before = CaptureProtected();

            report.AppendLine(RestoreStainlessLook());
            report.AppendLine(SetupSkyboxHdri());
            report.AppendLine(BuildExpandedShellV04());
            report.AppendLine(BuildThickGlassPartition());
            report.AppendLine(PlaceRealisticFurniture());
            report.AppendLine(SetupFpHands());
            report.AppendLine(ApplyProductUi());
            report.AppendLine(ClearanceCheck());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string RestoreStainlessLook()
        {
            int n = 0;
            // Bright brushed stainless — fix dark metal_plate multiply that reads black
            void Boost(Material m, Color baseCol, float metallic, float smooth, bool clearDarkMap)
            {
                if (m == null) return;
                m.SetColor("_BaseColor", baseCol);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                if (clearDarkMap && m.HasProperty("_BaseMap"))
                {
                    var tex = m.GetTexture("_BaseMap");
                    if (tex != null && tex.name.IndexOf("metal_plate", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        m.SetTexture("_BaseMap", null); // keep normal/mask; avoid dark diffuse
                }
                EditorUtility.SetDirty(m);
                n++;
            }

            Boost(LoadMat("Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_Stainless_Exterior.mat"),
                new Color(0.82f, 0.84f, 0.86f, 1f), 0.78f, 0.62f, false);
            Boost(LoadMat("Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_Stainless_Interior.mat"),
                new Color(0.88f, 0.90f, 0.92f, 1f), 0.82f, 0.68f, false);
            Boost(LoadMat("Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_ChromeMetal.mat"),
                new Color(0.92f, 0.93f, 0.95f, 1f), 0.95f, 0.85f, false);
            Boost(LoadMat("Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_Lid.mat"),
                new Color(0.86f, 0.88f, 0.90f, 1f), 0.88f, 0.72f, false);
            Boost(LoadMat("Assets/Art/Materials/Kitchen/Workstation/M_Workstation_Stainless.mat"),
                new Color(0.84f, 0.86f, 0.88f, 1f), 0.72f, 0.58f, true);
            Boost(LoadMat("Assets/Art/Materials/Food/Tableware/M_ServingCounter_Steel.mat"),
                new Color(0.80f, 0.82f, 0.85f, 1f), 0.70f, 0.55f, true);
            Boost(LoadMat("Assets/Art/Materials/Kitchen/BrothPrep/M_BrothPot_Stainless.mat"),
                new Color(0.86f, 0.88f, 0.90f, 1f), 0.75f, 0.60f, true);
            Boost(LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterSteelTone.mat"),
                new Color(0.78f, 0.80f, 0.83f, 1f), 0.68f, 0.55f, false);
            Boost(LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat"),
                new Color(0.80f, 0.82f, 0.84f, 1f), 0.85f, 0.55f, true);

            // Add a fill light near ChickenBrothMachine (shell light, not under protected root)
            var fill = GameObject.Find("YeVeto_ChickenFillLight");
            if (fill == null)
            {
                fill = new GameObject("YeVeto_ChickenFillLight");
                fill.transform.position = new Vector3(2.55f, 2.35f, -0.85f);
                var l = fill.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.98f, 0.95f);
                l.intensity = 2.4f;
                l.range = 5.5f;
                l.shadows = LightShadows.Soft;
            }

            // Reflection probe near steel cluster
            var probeGo = GameObject.Find("YeVeto_SteelProbe");
            if (probeGo == null)
            {
                probeGo = new GameObject("YeVeto_SteelProbe");
                probeGo.transform.position = new Vector3(1.8f, 1.4f, -0.2f);
                var rp = probeGo.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Realtime;
                rp.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                rp.size = new Vector3(6f, 3.2f, 4f);
                rp.intensity = 1.15f;
                rp.RenderProbe();
            }

            return "stainless: boosted mats x" + n + " + fill light + probe";
        }

        static string SetupSkyboxHdri()
        {
            var hdri = AssetDatabase.LoadAssetAtPath<Texture>(HdriPath);
            if (hdri == null)
            {
                // Procedural fallback sky (no store photo)
                var shader = Shader.Find("Skybox/Procedural");
                if (shader != null)
                {
                    var sky = new Material(shader);
                    sky.name = "YeVeto_ProceduralSky";
                    if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.04f);
                    if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 1.0f);
                    if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.5f, 0.65f, 0.85f));
                    if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.35f, 0.35f, 0.34f));
                    if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.15f);
                    RenderSettings.skybox = sky;
                    RenderSettings.ambientMode = AmbientMode.Skybox;
                    DynamicGI.UpdateEnvironment();
                    return "sky: procedural (HDRI missing)";
                }
                return "sky: FAIL no hdri/procedural";
            }

            // Ensure cubemap import
            var importer = AssetImporter.GetAtPath(HdriPath) as TextureImporter;
            if (importer != null && importer.textureShape != TextureImporterShape.TextureCube)
            {
                importer.textureShape = TextureImporterShape.TextureCube;
                importer.SaveAndReimport();
                hdri = AssetDatabase.LoadAssetAtPath<Texture>(HdriPath);
            }

            var pan = Shader.Find("Skybox/Cubemap");
            if (pan == null) pan = Shader.Find("Skybox/Panoramic");
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Store/YeVeto/M_YeVeto_Sky_Kloppenheim.mat");
            if (mat == null)
            {
                EnsureFolder("Assets/Art/Materials/Store/YeVeto");
                mat = new Material(pan);
                AssetDatabase.CreateAsset(mat, "Assets/Art/Materials/Store/YeVeto/M_YeVeto_Sky_Kloppenheim.mat");
            }
            mat.shader = pan;
            if (mat.HasProperty("_Tex")) mat.SetTexture("_Tex", hdri);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", hdri);
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.05f);
            EditorUtility.SetDirty(mat);
            RenderSettings.skybox = mat;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.05f;
            DynamicGI.UpdateEnvironment();
            return "sky: kloppenheim_06 CC0 HDRI";
        }

        static string BuildExpandedShellV04()
        {
            // Hide old shells (do not delete protected)
            foreach (var n in new[] { "StoreShell_Unique_V03", "StoreShell_Unique_V02", "Outdoor_PrefabShell", "Outdoor_Shell_Ye", "KitchenEnvironment" })
            {
                var go = FindByName(n);
                if (go != null && n != "KitchenEnvironment") go.SetActive(false);
            }
            // Keep KitchenEnvironment floor if needed but we'll override with V04 floor
            var ke = FindByName("KitchenEnvironment");
            if (ke != null)
            {
                foreach (Transform c in ke.transform)
                {
                    if (c.name.StartsWith("Wall") || c.name.Contains("Ceiling") || c.name == "KitchenFloor")
                        c.gameObject.SetActive(false);
                }
            }

            var old = FindByName("StoreShell_Unique_V04");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("StoreShell_Unique_V04");
            // Estimated store: narrow-long ~ width 7.2m x depth 10.5m (估算)
            // Equipment cluster stays ~ x[0,3.3] z[-1,0.5]; expand shell around it.
            float x0 = -2.2f, x1 = 5.0f;   // width ~7.2m
            float z0 = -6.8f, z1 = 2.8f;   // depth ~9.6m
            float yCeil = 3.05f;
            float cx = (x0 + x1) * 0.5f;
            float cz = (z0 + z1) * 0.5f;
            float sx = x1 - x0;
            float sz = z1 - z0;

            var floorMat = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat")
                           ?? LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles_Unique_P2.mat");
            var wallUpper = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WhiteTiles.mat");
            var wallWood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            var wallTile = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_LongWhiteTiles.mat");
            var ceilMat = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Ceiling_Interior.mat")
                          ?? LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Ceiling_Interior_P2.mat");
            var asphalt = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_OutdoorGround_Flat_R3.mat");
            var cream = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterCreamTone.mat");
            var wood = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterWoodFace.mat");
            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat");

            if (floorMat != null) { floorMat.SetTextureScale("_BaseMap", new Vector2(6f, 8f)); EditorUtility.SetDirty(floorMat); }
            if (wallWood != null) { wallWood.SetTextureScale("_BaseMap", new Vector2(4f, 1.2f)); EditorUtility.SetDirty(wallWood); }
            if (wallUpper != null) { wallUpper.SetTextureScale("_BaseMap", new Vector2(6f, 3f)); EditorUtility.SetDirty(wallUpper); }
            if (wallTile != null) { wallTile.SetTextureScale("_BaseMap", new Vector2(10f, 5f)); EditorUtility.SetDirty(wallTile); }
            if (ceilMat != null) { ceilMat.SetTextureScale("_BaseMap", new Vector2(4f, 5f)); EditorUtility.SetDirty(ceilMat); }

            // Floor (indoor only — stops at door threshold z≈-5.35)
            float doorZ = -5.35f;
            CreateBox(root.transform, "Floor_Indoor", new Vector3(cx, -0.05f, (z1 + doorZ) * 0.5f),
                new Vector3(sx - 0.1f, 0.10f, z1 - doorZ), floorMat, true);

            // Ceiling
            CreateBox(root.transform, "Ceiling", new Vector3(cx, yCeil, cz), new Vector3(sx, 0.12f, sz), ceilMat, false);

            // Walls: lower wood wainscot + upper paint/tile (reference)
            float wallT = 0.14f;
            // Right wall (banquette wall) — wood lower + white upper
            CreateBox(root.transform, "Wall_Right_Lower", new Vector3(x1, 0.55f, cz), new Vector3(wallT, 1.10f, sz), wallWood, true);
            CreateBox(root.transform, "Wall_Right_Upper", new Vector3(x1, 2.05f, cz), new Vector3(wallT, 1.95f, sz), wallUpper, true);
            // Left wall (BOH side) — white tiles
            CreateBox(root.transform, "Wall_Left", new Vector3(x0, 1.5f, cz), new Vector3(wallT, 3.0f, sz), wallTile, true);
            // Back wall
            CreateBox(root.transform, "Wall_Back", new Vector3(cx, 1.5f, z1), new Vector3(sx, 3.0f, wallT), wallTile, true);
            // Front wall with door opening (hollow)
            float doorW = 1.45f, doorH = 2.25f;
            float doorCx = 1.2f;
            // Front left / right panels
            float leftW = doorCx - doorW * 0.5f - x0;
            float rightW = x1 - (doorCx + doorW * 0.5f);
            CreateBox(root.transform, "Wall_Front_L", new Vector3(x0 + leftW * 0.5f, 1.5f, z0), new Vector3(leftW, 3.0f, wallT), wallWood, true);
            CreateBox(root.transform, "Wall_Front_R", new Vector3(x1 - rightW * 0.5f, 1.5f, z0), new Vector3(rightW, 3.0f, wallT), wallWood, true);
            CreateBox(root.transform, "Wall_Front_Header", new Vector3(doorCx, doorH + (3f - doorH) * 0.5f, z0), new Vector3(doorW + 0.2f, 3f - doorH, wallT), wallUpper, true);
            // Door frame
            CreateBox(root.transform, "DoorFrame_L", new Vector3(doorCx - doorW * 0.5f, doorH * 0.5f, z0 - 0.02f), new Vector3(0.08f, doorH, 0.18f), frame, false);
            CreateBox(root.transform, "DoorFrame_R", new Vector3(doorCx + doorW * 0.5f, doorH * 0.5f, z0 - 0.02f), new Vector3(0.08f, doorH, 0.18f), frame, false);
            CreateBox(root.transform, "DoorFrame_Top", new Vector3(doorCx, doorH, z0 - 0.02f), new Vector3(doorW + 0.16f, 0.08f, 0.18f), frame, false);
            CreateBox(root.transform, "DoorThreshold", new Vector3(doorCx, 0.02f, doorZ), new Vector3(doorW + 0.1f, 0.06f, 0.18f), frame, true);

            // Outdoor: sidewalk + street + sky gap + opposite buildings (simple geometry, not photo plate)
            if (asphalt != null)
            {
                var unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit != null) asphalt.shader = unlit;
                asphalt.SetColor("_BaseColor", new Color(0.30f, 0.31f, 0.33f));
                asphalt.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(asphalt);
            }
            CreateBox(root.transform, "Outdoor_Sidewalk", new Vector3(doorCx, 0.0f, doorZ - 0.7f), new Vector3(4.5f, 0.08f, 1.2f), cream, false);
            CreateBox(root.transform, "Outdoor_Street", new Vector3(doorCx, -0.05f, doorZ - 3.2f), new Vector3(12f, 0.08f, 4.0f), asphalt, true);
            CreateBox(root.transform, "Outdoor_OppL", new Vector3(doorCx - 4.2f, 2.0f, doorZ - 5.5f), new Vector3(3.5f, 4.0f, 1.5f), cream, false);
            CreateBox(root.transform, "Outdoor_OppR", new Vector3(doorCx + 4.2f, 2.0f, doorZ - 5.5f), new Vector3(3.5f, 4.0f, 1.5f), cream, false);
            CreateBox(root.transform, "Outdoor_OppMid", new Vector3(doorCx, 1.7f, doorZ - 5.8f), new Vector3(2.6f, 3.4f, 0.5f), cream, false);
            CreateBox(root.transform, "Outdoor_OppDoor", new Vector3(doorCx, 1.1f, doorZ - 5.55f), new Vector3(1.0f, 2.2f, 0.12f), wood, false);
            CreateBox(root.transform, "Outdoor_Canopy", new Vector3(doorCx, 2.5f, doorZ - 0.55f), new Vector3(2.4f, 0.06f, 1.0f), wood, false);

            // Ceiling lamps (prefab if available)
            var lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Store/Lighting/StoreCeilingLamp_Modern.prefab");
            Vector3[] lampPos =
            {
                new Vector3(0.3f, 2.92f, -4.2f),
                new Vector3(2.2f, 2.92f, -4.2f),
                new Vector3(0.3f, 2.92f, -2.2f),
                new Vector3(2.2f, 2.92f, -2.2f),
                new Vector3(1.2f, 2.92f, -0.4f),
                new Vector3(3.5f, 2.92f, -3.0f)
            };
            for (int i = 0; i < lampPos.Length; i++)
            {
                if (lampPrefab != null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab, root.transform);
                    inst.name = "CeilingLamp_" + i;
                    inst.transform.position = lampPos[i];
                }
                else
                {
                    var lg = new GameObject("CeilingLamp_" + i);
                    lg.transform.SetParent(root.transform, false);
                    lg.transform.position = lampPos[i];
                    var l = lg.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.intensity = 1.5f;
                    l.range = 5f;
                    l.color = new Color(1f, 0.97f, 0.92f);
                }
            }

            return $"shell V04: est {sx:F1}m x {sz:F1}m x {yCeil:F1}m (wainscot+tiles+door+outdoor)";
        }

        static string BuildThickGlassPartition()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "glass: no V04";

            var old = v04.transform.Find("OpenKitchen_GlassPartition");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var part = new GameObject("OpenKitchen_GlassPartition");
            part.transform.SetParent(v04.transform, false);

            var wood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            var tile = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_LongWhiteTiles.mat");
            var cream = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterCreamTone.mat");
            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat");
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");

            if (glass != null)
            {
                glass.SetFloat("_Surface", 1f);
                glass.SetOverrideTag("RenderType", "Transparent");
                glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                glass.SetInt("_ZWrite", 0);
                glass.SetInt("_Cull", (int)CullMode.Off);
                glass.renderQueue = (int)RenderQueue.Transparent;
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                // Clear see-through both ways — not foggy blue
                glass.SetColor("_BaseColor", new Color(0.90f, 0.93f, 0.95f, 0.12f));
                glass.SetFloat("_Metallic", 0f);
                glass.SetFloat("_Smoothness", 0.85f);
                if (glass.HasProperty("_BaseMap")) glass.SetTexture("_BaseMap", null);
                glass.SetShaderPassEnabled("ShadowCaster", false);
                EditorUtility.SetDirty(glass);
            }

            // Solid tiled/wood counter base under glass (customer-facing wood + tile top)
            // Partition runs along service line roughly z=-1.55, x from -1.6 to 4.0 — keep clear of locked gear
            float z = -1.55f;
            CreateBox(part.transform, "CounterBase", new Vector3(1.2f, 0.45f, z), new Vector3(5.6f, 0.90f, 0.55f), wood, true);
            CreateBox(part.transform, "CounterTop", new Vector3(1.2f, 0.92f, z), new Vector3(5.7f, 0.06f, 0.62f), cream, false);
            CreateBox(part.transform, "CounterTileFace", new Vector3(1.2f, 0.45f, z - 0.28f), new Vector3(5.5f, 0.85f, 0.04f), tile, false);

            // Thick glass panes (thickness ~0.04) with aluminum frames
            float glassY = 1.70f, glassH = 1.35f, glassT = 0.045f;
            CreateBox(part.transform, "GlassPane_L", new Vector3(-0.5f, glassY, z), new Vector3(2.0f, glassH, glassT), glass, false);
            CreateBox(part.transform, "GlassPane_R", new Vector3(2.7f, glassY, z), new Vector3(2.6f, glassH, glassT), glass, false);

            // Frames / mullions
            void Bar(string n, Vector3 p, Vector3 s) => CreateBox(part.transform, n, p, s, frame, false);
            Bar("Frame_OuterL", new Vector3(-1.55f, glassY, z), new Vector3(0.06f, glassH + 0.1f, 0.08f));
            Bar("Frame_Mullion", new Vector3(0.55f, glassY, z), new Vector3(0.06f, glassH + 0.05f, 0.08f));
            Bar("Frame_PassL", new Vector3(1.35f, glassY, z), new Vector3(0.06f, glassH + 0.05f, 0.08f)); // pass gap
            Bar("Frame_OuterR", new Vector3(4.05f, glassY, z), new Vector3(0.06f, glassH + 0.1f, 0.08f));
            Bar("Frame_Header", new Vector3(1.2f, glassY + glassH * 0.5f + 0.04f, z), new Vector3(5.7f, 0.07f, 0.09f));
            Bar("Frame_MidRail", new Vector3(1.2f, 1.55f, z), new Vector3(5.5f, 0.045f, 0.07f));
            Bar("Frame_Sill", new Vector3(1.2f, 0.98f, z), new Vector3(5.7f, 0.05f, 0.09f));

            // Pass-through opening (no glass) between Frame_Mullion and Frame_PassL ~ x 0.55..1.35
            return "glass: thick panes+frames on tiled counter base";
        }

        static string PlaceRealisticFurniture()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "furniture: no V04";

            // Remove old FOH cubes/prefabs under V03 dining if any still active
            var oldFoh = FindByName("FOH_Dining");
            if (oldFoh != null) oldFoh.SetActive(false);

            var foh = new GameObject("FOH_Dining_YeVeto");
            foh.transform.SetParent(v04.transform, false);

            var table = AssetDatabase.LoadAssetAtPath<GameObject>(TablePath);
            var stool = AssetDatabase.LoadAssetAtPath<GameObject>(StoolPath);
            var banq = AssetDatabase.LoadAssetAtPath<GameObject>(BanqPath);
            if (table == null || stool == null || banq == null)
                return $"furniture: MISS fbx table={table != null} stool={stool != null} banq={banq != null}";

            // Along right wall x≈4.85, facing aisle (-X). Keep clear of ChickenBroth z≈0
            float wallX = 4.85f;
            float banX = wallX - 0.40f;
            float[] banZ = { -4.55f, -3.80f, -3.05f, -2.30f };
            for (int i = 0; i < banZ.Length; i++)
            {
                var inst = Object.Instantiate(banq, foh.transform);
                inst.name = "YeBanquette_" + (i + 1);
                PrefabUtility.RecordPrefabInstancePropertyModifications(inst);
                inst.transform.position = new Vector3(banX, 0f, banZ[i]);
                inst.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // face -X
            }

            float tableX = banX - 0.95f;
            float[] tableZ = { -4.20f, -3.40f, -2.60f };
            for (int i = 0; i < tableZ.Length; i++)
            {
                var t = Object.Instantiate(table, foh.transform);
                t.name = "YeTable_" + (i + 1);
                t.transform.position = new Vector3(tableX, 0f, tableZ[i]);
                t.transform.rotation = Quaternion.identity;

                var s = Object.Instantiate(stool, foh.transform);
                s.name = "YeStool_" + (i + 1);
                s.transform.position = new Vector3(tableX - 0.52f, 0f, tableZ[i]);
                s.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            }

            // Apply leather/wood textures onto banquette materials if possible
            var leatherDiff = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Store/YeVeto/Leather/brown_leather_Diffuse_1k.jpg");
            var woodDiff = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Store/YeVeto/Wood/wood_table_001_Diffuse_1k.jpg");
            foreach (var r in foh.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.name.Contains("Leather") && leatherDiff != null)
                    {
                        m.SetTexture("_BaseMap", leatherDiff);
                        m.SetColor("_BaseColor", Color.white);
                        m.SetFloat("_Smoothness", 0.42f);
                        EditorUtility.SetDirty(m);
                    }
                    if (m.name.Contains("Wood") && woodDiff != null)
                    {
                        m.SetTexture("_BaseMap", woodDiff);
                        m.SetColor("_BaseColor", Color.white);
                        m.SetFloat("_Smoothness", 0.35f);
                        EditorUtility.SetDirty(m);
                    }
                }
            }

            return "furniture: YeBanquette x4 + YeTable x3 + YeStool x3 (PH CC0 + Blender banquette)";
        }

        static string SetupFpHands()
        {
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            if (player == null) return "hands: no FirstPersonController";
            var presenter = player.GetComponent<FirstPersonHandsPresenter>();
            if (presenter == null) presenter = player.gameObject.AddComponent<FirstPersonHandsPresenter>();
            return "hands: FirstPersonHandsPresenter attached";
        }

        static string ApplyProductUi()
        {
            // Re-skin with formal system; then tighten product layout
            var msg = TrainingUiFormalSkinApplier.Apply();
            var canvas = GameObject.Find("TrainingUI_Canvas");
            if (canvas == null) return "ui: " + msg + " (no canvas)";

            // Product-style bottom HUD bar: step / timer / score strip
            var hud = canvas.transform.Find("Panel_TrainingHud");
            if (hud != null)
            {
                EnsureHudStrip(hud as RectTransform);
            }

            // Main menu title hierarchy
            var main = canvas.transform.Find("Panel_MainMenu/MainCard");
            if (main != null)
            {
                var title = main.Find("Title");
                if (title != null)
                {
                    var tmp = title.GetComponent<TMPro.TMP_Text>();
                    if (tmp != null)
                    {
                        tmp.text = "米线岗位虚拟仿真培训";
                        tmp.fontSize = 40;
                    }
                }
            }

            return "ui: formal product skin + HUD strip | " + msg;
        }

        static void EnsureHudStrip(RectTransform hud)
        {
            if (hud == null) return;
            var strip = hud.Find("ProductOpStrip");
            if (strip == null)
            {
                var go = new GameObject("ProductOpStrip", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                strip = go.transform;
                strip.SetParent(hud, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(920, 72);
                rt.anchoredPosition = new Vector2(0, 18);
                var img = go.GetComponent<UnityEngine.UI.Image>();
                img.color = new Color(0.12f, 0.15f, 0.17f, 0.82f);

                void Label(string name, string text, float x)
                {
                    var tgo = new GameObject(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
                    tgo.transform.SetParent(strip, false);
                    var tr = tgo.GetComponent<RectTransform>();
                    tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
                    tr.sizeDelta = new Vector2(280, 48);
                    tr.anchoredPosition = new Vector2(x, 0);
                    var tmp = tgo.GetComponent<TMPro.TextMeshProUGUI>();
                    tmp.text = text;
                    tmp.fontSize = 22;
                    tmp.alignment = TMPro.TextAlignmentOptions.Center;
                    tmp.color = new Color(0.96f, 0.94f, 0.90f);
                }
                Label("StepLabel", "步骤 · 进行中", -300);
                Label("TimerLabel", "计时 · --:--", 0);
                Label("ScoreLabel", "评分 · --", 300);
            }
        }

        static string ClearanceCheck()
        {
            var sb = new StringBuilder("clearance: ");
            int hits = 0;
            var protectedCols = new List<Collider>();
            foreach (var n in ProtectedRoots)
            {
                var go = FindByName(n);
                if (go == null) continue;
                protectedCols.AddRange(go.GetComponentsInChildren<Collider>(true));
            }

            var shell = FindByName("StoreShell_Unique_V04");
            if (shell == null) return "clearance: no shell";
            var shellCols = shell.GetComponentsInChildren<Collider>(true);
            foreach (var sc in shellCols)
            {
                if (sc == null || !sc.enabled) continue;
                // Skip floor/threshold broad boxes for soft check — still flag wall/furniture vs gear
                if (sc.name.Contains("Floor") || sc.name.Contains("Street") || sc.name.Contains("Sidewalk") || sc.name.Contains("Ceiling"))
                    continue;
                var sbounds = sc.bounds;
                foreach (var pc in protectedCols)
                {
                    if (pc == null || !pc.enabled) continue;
                    if (sbounds.Intersects(pc.bounds))
                    {
                        // Allow tiny threshold epsilon on Y=0 floors already skipped
                        var overlap = Vector3.Min(sbounds.max, pc.bounds.max) - Vector3.Max(sbounds.min, pc.bounds.min);
                        if (overlap.x > 0.02f && overlap.y > 0.02f && overlap.z > 0.02f)
                        {
                            hits++;
                            if (hits <= 8)
                                sb.Append(sc.name).Append("~").Append(pc.transform.root.name).Append("; ");
                        }
                    }
                }
            }
            if (hits == 0) sb.Append("OK");
            else sb.Append("HIT_COUNT=").Append(hits);
            return sb.ToString();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        static Material LoadMat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

        static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            if (!withCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        static GameObject FindByName(string n)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == n) return t.gameObject;
            return null;
        }

        static Dictionary<string, string> CaptureProtected()
        {
            var map = new Dictionary<string, string>();
            foreach (var name in ProtectedRoots)
            {
                var go = FindByName(name);
                if (go == null) { map[name] = "MISSING"; continue; }
                var t = go.transform;
                var rends = go.GetComponentsInChildren<Renderer>(true);
                var cols = go.GetComponentsInChildren<Collider>(true);
                Bounds b = new Bounds(t.position, Vector3.zero);
                bool has = false;
                foreach (var r in rends) { if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
                foreach (var c in cols) { if (!has) { b = c.bounds; has = true; } else b.Encapsulate(c.bounds); }
                map[name] = string.Format(CultureInfo.InvariantCulture,
                    "lp={0:F4},{1:F4},{2:F4}|le={3:F4},{4:F4},{5:F4}|ls={6:F4},{7:F4},{8:F4}|wp={9:F4},{10:F4},{11:F4}|we={12:F4},{13:F4},{14:F4}|ly={15:F4},{16:F4},{17:F4}|bmin={18:F4},{19:F4},{20:F4}|bmax={21:F4},{22:F4},{23:F4}|cols={24}|parent={25}",
                    t.localPosition.x, t.localPosition.y, t.localPosition.z,
                    t.localEulerAngles.x, t.localEulerAngles.y, t.localEulerAngles.z,
                    t.localScale.x, t.localScale.y, t.localScale.z,
                    t.position.x, t.position.y, t.position.z,
                    t.eulerAngles.x, t.eulerAngles.y, t.eulerAngles.z,
                    t.lossyScale.x, t.lossyScale.y, t.lossyScale.z,
                    has ? b.min.x : 0, has ? b.min.y : 0, has ? b.min.z : 0,
                    has ? b.max.x : 0, has ? b.max.y : 0, has ? b.max.z : 0,
                    cols.Length,
                    t.parent != null ? t.parent.name : "-");
            }
            return map;
        }

        static string CompareProtected(Dictionary<string, string> before, Dictionary<string, string> after)
        {
            var sb = new StringBuilder("protected-diff: ");
            int fail = 0;
            foreach (var kv in before)
            {
                after.TryGetValue(kv.Key, out var a);
                if (kv.Value != a) { fail++; sb.Append(kv.Key).Append(" CHANGED; "); }
            }
            if (fail == 0) sb.Append("ALL_UNCHANGED_OK");
            else sb.Append("FAIL_COUNT=").Append(fail);
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostYeVeto_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
