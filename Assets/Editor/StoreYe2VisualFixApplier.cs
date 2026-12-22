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
    /// 见青 ye2：修桌椅穿模/连续卡座、白碗落台、藏卡通手、门面、拉丝不锈钢、墙地贴图。
    /// 锁定设备 Transform/Collider/父子/FSM 不动；指纹须 ALL_UNCHANGED_OK。
    /// </summary>
    public static class StoreYe2VisualFixApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string ContBanqPath = "Assets/Art/Models/Store/Furniture_YeVeto/YeBanquette_Continuous.fbx";
        const string StoolPath = "Assets/Art/Models/Store/Furniture_YeVeto/YeStool_WoodLeather.fbx";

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

        [MenuItem("RestaurantVirtualTraining/Store/Ye2 Visual Fix Apply")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("Ye2VisualFix");
            var before = CaptureProtected();

            report.AppendLine(FixFloorAndWalls());
            report.AppendLine(BoostBrushedStainless());
            report.AppendLine(RebuildStorefront());
            report.AppendLine(RebuildFurnitureNoClip());
            report.AppendLine(SeatBowlOnShelf());
            report.AppendLine(HideFpCartoonHands());
            report.AppendLine(FurnitureClearance());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string FixFloorAndWalls()
        {
            // 地砖：换非大棋盘的盐胡椒砖，提高 tiling
            var floorMat = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat");
            var tiles08 = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Textures/Store/Environment/Floor_Tiles08/floor_tiles_08_Diffuse_2k.jpg");
            var tiles08N = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Textures/Store/Environment/Floor_Tiles08/floor_tiles_08_nor_gl_2k.jpg");
            if (floorMat != null && tiles08 != null)
            {
                floorMat.SetTexture("_BaseMap", tiles08);
                if (tiles08N != null) floorMat.SetTexture("_BumpMap", tiles08N);
                floorMat.SetTextureScale("_BaseMap", new Vector2(14f, 16f));
                if (floorMat.HasProperty("_BumpMap")) floorMat.SetTextureScale("_BumpMap", new Vector2(14f, 16f));
                floorMat.SetColor("_BaseColor", new Color(0.92f, 0.93f, 0.94f, 1f));
                floorMat.SetFloat("_Smoothness", 0.22f);
                floorMat.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(floorMat);
            }

            // 墙面：取消整墙壁纸感 —— 上墙素色漆，下墙木裙；左侧密砖
            var paint = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat",
                new Color(0.93f, 0.91f, 0.86f, 1f), 0f, 0.18f);
            var wood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            if (wood != null)
            {
                wood.SetTextureScale("_BaseMap", new Vector2(2.2f, 0.85f));
                EditorUtility.SetDirty(wood);
            }
            var tile = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_LongWhiteTiles.mat");
            if (tile != null)
            {
                tile.SetTextureScale("_BaseMap", new Vector2(18f, 9f));
                tile.SetColor("_BaseColor", new Color(0.96f, 0.96f, 0.95f, 1f));
                EditorUtility.SetDirty(tile);
            }

            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 != null)
            {
                void SetMat(string n, Material m)
                {
                    var t = v04.transform.Find(n);
                    if (t == null) return;
                    var r = t.GetComponent<Renderer>();
                    if (r != null && m != null) r.sharedMaterial = m;
                }
                SetMat("Wall_Right_Upper", paint);
                SetMat("Wall_Front_Header", paint);
                SetMat("Wall_Back", paint);
                // Left stays dense tile (kitchen wet wall), not one wallpaper sheet
                SetMat("Wall_Left", tile);
                SetMat("Wall_Right_Lower", wood);
                SetMat("Wall_Front_L", wood);
                SetMat("Wall_Front_R", wood);
            }

            return "walls/floor: paint upper + dense tiles left + FloorTiles08 scale 14x16";
        }

        static string BoostBrushedStainless()
        {
            var brushN = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Textures/Store/Environment/Metal_Plate/metal_plate_nor_gl_2k.jpg");
            var brushDiff = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Textures/Store/Environment/Metal_Plate/metal_plate_Diffuse_2k.jpg");
            int n = 0;

            void Brush(Material m, Color tint, float metallic, float smooth, bool clearDarkAlbedo)
            {
                if (m == null) return;
                m.SetColor("_BaseColor", tint);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                if (clearDarkAlbedo && m.HasProperty("_BaseMap"))
                {
                    // Keep chicken albedo only if not making plastic-grey; use light multiply tint
                    // For workstation / serving counter: clear map so tint+normal read as brushed steel
                    m.SetTexture("_BaseMap", null);
                }
                // 不用 metal_plate 法线（易读成菱形花纹/塑料黑）；靠高金属度+探针出拉丝高光
                if (m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", null);
                    m.DisableKeyword("_NORMALMAP");
                }
                if (clearDarkAlbedo && m.HasProperty("_BaseMap"))
                    m.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(m);
                n++;
            }

            // Induction / workstation — materials only
            Brush(LoadMat("Assets/Art/Materials/Kitchen/Workstation/M_Workstation_Stainless.mat"),
                new Color(0.92f, 0.93f, 0.95f, 1f), 0.92f, 0.68f, true);
            Brush(LoadMat("Assets/Art/Materials/Food/Tableware/M_ServingCounter_Steel.mat"),
                new Color(0.90f, 0.91f, 0.93f, 1f), 0.88f, 0.62f, true);
            Brush(LoadMat("Assets/Art/Materials/Kitchen/BrothPrep/M_BrothPot_Stainless.mat"),
                new Color(0.91f, 0.92f, 0.94f, 1f), 0.90f, 0.65f, true);
            Brush(LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterSteelTone.mat"),
                new Color(0.88f, 0.89f, 0.91f, 1f), 0.85f, 0.60f, false);

            // Chicken broth — keep BaseColor map but brighten + brush normal
            void Chicken(Material m, Color tint, float metallic, float smooth)
            {
                if (m == null) return;
                m.SetColor("_BaseColor", tint);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                if (m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", null);
                    m.DisableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(m);
                n++;
            }
            Chicken(LoadMat("Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_Stainless_Exterior.mat"),
                new Color(0.95f, 0.96f, 0.97f, 1f), 0.90f, 0.72f);
            Chicken(LoadMat("Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_Stainless_Interior.mat"),
                new Color(0.96f, 0.97f, 0.98f, 1f), 0.88f, 0.70f);
            Chicken(LoadMat("Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_ChromeMetal.mat"),
                new Color(0.97f, 0.97f, 0.98f, 1f), 0.96f, 0.88f);
            Chicken(LoadMat("Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_Lid.mat"),
                new Color(0.94f, 0.95f, 0.96f, 1f), 0.92f, 0.78f);

            // Stronger steel fill + probe refresh
            var fill = GameObject.Find("YeVeto_ChickenFillLight");
            if (fill != null)
            {
                var l = fill.GetComponent<Light>();
                if (l != null) { l.intensity = 3.2f; l.range = 6.5f; }
            }
            var fill2 = GameObject.Find("Ye2_WorkstationFillLight");
            if (fill2 == null)
            {
                fill2 = new GameObject("Ye2_WorkstationFillLight");
                fill2.transform.position = new Vector3(1.6f, 2.2f, -0.55f);
                var l = fill2.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.99f, 0.97f);
                l.intensity = 2.6f;
                l.range = 5.5f;
                l.shadows = LightShadows.Soft;
            }
            var probeGo = GameObject.Find("YeVeto_SteelProbe");
            if (probeGo != null)
            {
                var rp = probeGo.GetComponent<ReflectionProbe>();
                if (rp != null)
                {
                    rp.intensity = 1.35f;
                    rp.RenderProbe();
                }
            }

            return "stainless: brushed normal + bright tint x" + n;
        }

        static string RebuildStorefront()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "storefront: no V04";

            // Remove beige slab / dark rectangle / box buildings in door sightline
            foreach (var n in new[] { "Outdoor_OppL", "Outdoor_OppR", "Outdoor_OppMid", "Outdoor_OppDoor", "Outdoor_Canopy", "Ye2_Storefront" })
            {
                var t = v04.transform.Find(n);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            float doorZ = -5.35f;
            float doorCx = 1.2f;
            float doorW = 1.45f;
            float doorH = 2.25f;
            float z0 = -6.8f;

            var grey = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_FacadeGrey.mat",
                new Color(0.55f, 0.57f, 0.58f, 1f), 0.35f, 0.45f);
            var alum = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_AlumFrame.mat",
                new Color(0.72f, 0.74f, 0.76f, 1f), 0.75f, 0.55f);
            var signGreen = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_SignGreen.mat",
                new Color(0.12f, 0.55f, 0.28f, 1f), 0.05f, 0.35f);
            var signWhite = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_SignWhite.mat",
                new Color(0.95f, 0.96f, 0.94f, 1f), 0.05f, 0.4f);
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");
            var pave = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_Sidewalk.mat",
                new Color(0.78f, 0.78f, 0.76f, 1f), 0f, 0.15f);
            var asphalt = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_OutdoorGround_Flat_R3.mat");
            if (asphalt != null)
            {
                asphalt.SetColor("_BaseColor", new Color(0.28f, 0.29f, 0.30f));
                EditorUtility.SetDirty(asphalt);
            }

            var root = new GameObject("Ye2_Storefront");
            root.transform.SetParent(v04.transform, false);

            // Own facade above/around door (street-side shop), NOT a plate in the grass
            // Fascia panels above door
            CreateBox(root.transform, "Fascia", new Vector3(doorCx, 2.72f, z0 - 0.08f),
                new Vector3(4.8f, 0.72f, 0.12f), grey, false);
            // Vertical seams
            for (int i = 0; i < 5; i++)
            {
                float x = doorCx - 2.2f + i * 1.1f;
                CreateBox(root.transform, "FasciaSeam_" + i, new Vector3(x, 2.72f, z0 - 0.14f),
                    new Vector3(0.03f, 0.68f, 0.02f), alum, false);
            }
            // Sign: green logo disc + white bar (no store photo)
            CreateBox(root.transform, "SignLogo", new Vector3(doorCx - 1.15f, 2.72f, z0 - 0.18f),
                new Vector3(0.42f, 0.42f, 0.06f), signGreen, false);
            CreateBox(root.transform, "SignTextBar", new Vector3(doorCx + 0.35f, 2.78f, z0 - 0.18f),
                new Vector3(2.0f, 0.28f, 0.05f), signWhite, false);
            CreateBox(root.transform, "SignSubBar", new Vector3(doorCx + 0.35f, 2.52f, z0 - 0.16f),
                new Vector3(1.6f, 0.10f, 0.04f), signGreen, false);

            // Soffit / canopy with depth (overhang over sidewalk)
            CreateBox(root.transform, "Soffit", new Vector3(doorCx, 2.32f, doorZ - 0.55f),
                new Vector3(4.6f, 0.08f, 1.35f), grey, false);
            CreateBox(root.transform, "SoffitEdge", new Vector3(doorCx, 2.28f, doorZ - 1.18f),
                new Vector3(4.6f, 0.12f, 0.06f), alum, false);

            // Glass storefront sidelights flanking door (exterior)
            if (glass != null)
            {
                glass.SetColor("_BaseColor", new Color(0.88f, 0.92f, 0.95f, 0.18f));
                EditorUtility.SetDirty(glass);
            }
            CreateBox(root.transform, "GlassSide_L", new Vector3(doorCx - doorW * 0.5f - 0.85f, 1.15f, z0 - 0.06f),
                new Vector3(1.5f, 2.2f, 0.04f), glass, false);
            CreateBox(root.transform, "GlassSide_R", new Vector3(doorCx + doorW * 0.5f + 0.85f, 1.15f, z0 - 0.06f),
                new Vector3(1.5f, 2.2f, 0.04f), glass, false);
            CreateBox(root.transform, "Mullion_L", new Vector3(doorCx - doorW * 0.5f - 0.1f, 1.15f, z0 - 0.08f),
                new Vector3(0.06f, 2.25f, 0.08f), alum, false);
            CreateBox(root.transform, "Mullion_R", new Vector3(doorCx + doorW * 0.5f + 0.1f, 1.15f, z0 - 0.08f),
                new Vector3(0.06f, 2.25f, 0.08f), alum, false);

            // Sidewalk paving (replace cream box)
            var oldSide = v04.transform.Find("Outdoor_Sidewalk");
            if (oldSide != null) Object.DestroyImmediate(oldSide.gameObject);
            CreateBox(v04.transform, "Outdoor_Sidewalk", new Vector3(doorCx, 0.0f, doorZ - 0.75f),
                new Vector3(5.5f, 0.08f, 1.5f), pave, false);

            // Large plaza/road so HDRI grass is not a board behind a thin strip
            var oldStreet = v04.transform.Find("Outdoor_Street");
            if (oldStreet != null) Object.DestroyImmediate(oldStreet.gameObject);
            CreateBox(v04.transform, "Outdoor_Plaza", new Vector3(doorCx, -0.05f, doorZ - 10f),
                new Vector3(50f, 0.14f, 30f), pave, false);
            CreateBox(v04.transform, "Outdoor_Road", new Vector3(doorCx, 0.01f, doorZ - 7f),
                new Vector3(6.5f, 0.10f, 20f), asphalt, false);
            for (int i = 0; i < 5; i++)
            {
                CreateBox(root.transform, "Crosswalk_" + i,
                    new Vector3(doorCx - 1.2f + i * 0.55f, 0.06f, doorZ - 2.3f),
                    new Vector3(0.35f, 0.02f, 1.2f), alum, false);
            }

            return "storefront: fascia+sign+soffit+sidelights+plaza/road; no door-blocking Opp slabs";
        }

        static string RebuildFurnitureNoClip()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "furniture: no V04";

            var old = FindByName("FOH_Dining_YeVeto");
            if (old != null) Object.DestroyImmediate(old);

            var foh = new GameObject("FOH_Dining_YeVeto");
            foh.transform.SetParent(v04.transform, false);

            var leatherDiff = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Textures/Store/YeVeto/Leather/brown_leather_Diffuse_1k.jpg");
            var leatherN = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Textures/Store/YeVeto/Leather/brown_leather_nor_gl_1k.jpg");
            var woodDiff = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Textures/Store/YeVeto/Wood/wood_table_001_Diffuse_1k.jpg");
            var woodN = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Textures/Store/YeVeto/Wood/wood_table_001_nor_gl_1k.jpg");

            var matLeather = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_BanquetteLeather.mat",
                Color.white, 0f, 0.38f);
            if (leatherDiff != null) matLeather.SetTexture("_BaseMap", leatherDiff);
            if (leatherN != null) { matLeather.SetTexture("_BumpMap", leatherN); matLeather.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(matLeather);

            var matWood = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_FurnitureWood.mat",
                Color.white, 0f, 0.32f);
            if (woodDiff != null) matWood.SetTexture("_BaseMap", woodDiff);
            if (woodN != null) { matWood.SetTexture("_BumpMap", woodN); matWood.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(matWood);

            var matBlack = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_TableBaseBlack.mat",
                new Color(0.08f, 0.08f, 0.09f, 1f), 0.4f, 0.35f);

            // Continuous banquette against right wall
            float wallX = 4.85f;
            var banqPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ContBanqPath);
            if (banqPrefab != null)
            {
                var banq = Object.Instantiate(banqPrefab, foh.transform);
                banq.name = "YeBanquette_Continuous";
                // FBX faces -X with wall at x=0 of mesh; place wall side at wallX
                // Mesh wall-side at local +X after FBX; yaw 180 so seat extends -X into room
                banq.transform.position = new Vector3(wallX, 0f, -3.42f);
                banq.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                foreach (var r in banq.GetComponentsInChildren<Renderer>(true))
                {
                    // Assign leather to higher parts, wood to base by name/bounds
                    var b = r.bounds;
                    if (b.center.y > 0.4f) r.sharedMaterial = matLeather;
                    else r.sharedMaterial = matWood;
                }
            }
            else
            {
                // Fallback continuous boxes
                CreateBox(foh.transform, "Banq_WoodBase", new Vector3(wallX - 0.22f, 0.21f, -3.42f),
                    new Vector3(0.44f, 0.42f, 2.95f), matWood, true);
                CreateBox(foh.transform, "Banq_Seat", new Vector3(wallX - 0.28f, 0.48f, -3.42f),
                    new Vector3(0.50f, 0.10f, 2.92f), matLeather, false);
                CreateBox(foh.transform, "Banq_Back", new Vector3(wallX - 0.06f, 0.78f, -3.42f),
                    new Vector3(0.10f, 0.55f, 2.92f), matLeather, false);
            }

            // Pedestal tables (solid top — no open trestle "broken" look) + stools with clearance
            var stoolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StoolPath);
            float[] tableZ = { -4.20f, -3.40f, -2.60f };
            float tableX = wallX - 1.35f; // clear of continuous banquette
            for (int i = 0; i < tableZ.Length; i++)
            {
                var table = new GameObject("YeTable_" + (i + 1));
                table.transform.SetParent(foh.transform, false);
                table.transform.position = new Vector3(tableX, 0f, tableZ[i]);
                var tp = table.transform.position;
                // Black metal base + pole (real-store style) — world positions
                CreateBox(table.transform, "Base", tp + new Vector3(0f, 0.03f, 0f),
                    new Vector3(0.42f, 0.06f, 0.42f), matBlack, true);
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "Pole";
                pole.transform.SetParent(table.transform, false);
                pole.transform.localPosition = new Vector3(0f, 0.36f, 0f);
                pole.transform.localScale = new Vector3(0.07f, 0.33f, 0.07f);
                Object.DestroyImmediate(pole.GetComponent<Collider>());
                pole.GetComponent<Renderer>().sharedMaterial = matBlack;
                // Wood top
                CreateBox(table.transform, "Top", tp + new Vector3(0f, 0.72f, 0f),
                    new Vector3(0.85f, 0.04f, 0.70f), matWood, false);

                if (stoolPrefab != null)
                {
                    var s = Object.Instantiate(stoolPrefab, foh.transform);
                    s.name = "YeStool_" + (i + 1);
                    // Clear of table apron/rungs — aisle side
                    s.transform.position = new Vector3(tableX - 0.85f, 0f, tableZ[i]);
                    s.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                    foreach (var r in s.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.name.ToLower().Contains("seat") || r.name.ToLower().Contains("cushion") ||
                            r.name.ToLower().Contains("leather"))
                            r.sharedMaterial = matLeather;
                        else if (r.sharedMaterial != null && r.sharedMaterial.name.ToLower().Contains("leather"))
                            r.sharedMaterial = matLeather;
                        else
                            r.sharedMaterial = matWood;
                    }
                }
            }

            return "furniture: continuous banquette + pedestal tables + stools cleared";
        }

        static string SeatBowlOnShelf()
        {
            // ServingBowl_Root is protected — do NOT move it. Build/extend shelf under its bounds.
            var bowl = FindByName("ServingBowl_Root");
            if (bowl == null) return "bowl: MISSING ServingBowl_Root";

            Bounds bb = default;
            bool has = false;
            foreach (var r in bowl.GetComponentsInChildren<Renderer>(true))
            {
                if (!has) { bb = r.bounds; has = true; }
                else bb.Encapsulate(r.bounds);
            }
            if (!has) return "bowl: no renderer";

            var old = FindByName("Ye2_BowlShelf");
            if (old != null) Object.DestroyImmediate(old);

            var steel = LoadMat("Assets/Art/Materials/Food/Tableware/M_ServingCounter_Steel.mat")
                        ?? EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_BowlShelfSteel.mat",
                            new Color(0.88f, 0.89f, 0.91f, 1f), 0.85f, 0.55f);

            var shelf = new GameObject("Ye2_BowlShelf");
            // Top face exactly at bowl bottom
            float topY = bb.min.y;
            float cx = bb.center.x;
            float cz = bb.center.z;
            // Wide countertop under bowl so it clearly rests (not floating over floor)
            CreateBox(shelf.transform, "ShelfTop", new Vector3(cx, topY - 0.02f, cz),
                new Vector3(0.55f, 0.04f, 0.50f), steel, false);
            CreateBox(shelf.transform, "ShelfLeg_L", new Vector3(cx - 0.20f, topY * 0.5f, cz),
                new Vector3(0.05f, topY - 0.04f, 0.05f), steel, true);
            CreateBox(shelf.transform, "ShelfLeg_R", new Vector3(cx + 0.20f, topY * 0.5f, cz),
                new Vector3(0.05f, topY - 0.04f, 0.05f), steel, true);
            CreateBox(shelf.transform, "ShelfBrace", new Vector3(cx, 0.35f, cz),
                new Vector3(0.45f, 0.03f, 0.03f), steel, false);

            // Also ensure ServingCounter top reads under bowl if present
            var sc = FindByName("ServingCounter");
            if (sc != null)
            {
                var r = sc.GetComponent<Renderer>();
                if (r != null && steel != null) r.sharedMaterial = steel;
            }

            return $"bowl: shelf under y={topY:F3} at ({cx:F2},{cz:F2}) — root untouched";
        }

        static string HideFpCartoonHands()
        {
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            if (player == null) return "hands: no player";

            // 彻底移除表现层手，避免绿白红道具手穿进电磁炉
            var presenter = player.GetComponent<FirstPersonHandsPresenter>();
            if (presenter != null) Object.DestroyImmediate(presenter);

            var kill = new List<GameObject>();
            foreach (var t in player.GetComponentsInChildren<Transform>(true))
            {
                var n = t.name;
                if (n == "FP_Hands_Presenter" || n.StartsWith("Hand_") || n.StartsWith("Finger_")
                    || n == "Forearm" || n == "Palm" || n.StartsWith("Prop_"))
                    kill.Add(t.gameObject);
            }
            kill.Sort((a, b) => b.transform.hierarchyCount.CompareTo(a.transform.hierarchyCount));
            foreach (var go in kill)
                if (go != null) Object.DestroyImmediate(go);

            return "hands: presenter+meshes removed (no idle cartoon gloves)";
        }

        static string FurnitureClearance()
        {
            var foh = FindByName("FOH_Dining_YeVeto");
            if (foh == null) return "clearance: no FOH";
            var sb = new StringBuilder("furniture-clearance: ");
            int hits = 0;

            Bounds BoundsOf(Transform t)
            {
                Bounds b = default;
                bool h = false;
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    if (!h) { b = r.bounds; h = true; }
                    else b.Encapsulate(r.bounds);
                }
                return b;
            }

            bool Overlap(Bounds a, Bounds b)
            {
                var o = Vector3.Min(a.max, b.max) - Vector3.Max(a.min, b.min);
                return o.x > 0.01f && o.y > 0.01f && o.z > 0.01f;
            }

            for (int i = 1; i <= 3; i++)
            {
                var table = foh.transform.Find("YeTable_" + i);
                var stool = foh.transform.Find("YeStool_" + i);
                if (table == null || stool == null) { sb.Append("MISS_pair").Append(i).Append("; "); hits++; continue; }
                var tb = BoundsOf(table);
                var stb = BoundsOf(stool);
                if (Overlap(tb, stb))
                {
                    hits++;
                    sb.Append("table~stool").Append(i).Append(";");
                }
                else
                {
                    float gapX = tb.min.x - stb.max.x;
                    sb.Append("pair").Append(i).Append(" gapX=").Append(gapX.ToString("F3")).Append("; ");
                }
            }

            // Banquette vs tables
            var banq = foh.transform.Find("YeBanquette_Continuous");
            if (banq == null) banq = foh.transform.Find("Banq_Seat");
            if (banq != null)
            {
                var bb = BoundsOf(banq);
                for (int i = 1; i <= 3; i++)
                {
                    var table = foh.transform.Find("YeTable_" + i);
                    if (table == null) continue;
                    if (Overlap(bb, BoundsOf(table)))
                    {
                        hits++;
                        sb.Append("banq~table").Append(i).Append(";");
                    }
                }
            }

            // Floor contact: furniture minY should be ~0
            foreach (Transform c in foh.transform)
            {
                var b = BoundsOf(c);
                if (b.size.sqrMagnitude < 0.0001f) continue;
                if (b.min.y > 0.05f || b.min.y < -0.05f)
                {
                    hits++;
                    sb.Append(c.name).Append(" floorY=").Append(b.min.y.ToString("F3")).Append(";");
                }
            }

            if (hits == 0) sb.Append("OK");
            else sb.Append(" HIT=").Append(hits);
            return sb.ToString();
        }

        static Material EnsureMat(string path, Color col, float metallic, float smooth)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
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
            var path = Path.GetFullPath(Path.Combine(Application.dataPath,
                "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostYe2_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
