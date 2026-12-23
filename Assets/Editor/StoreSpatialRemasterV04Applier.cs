#if UNITY_EDITOR
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// V4 estimated store rebuild. Allows moving core equipment roots.
    /// Does not claim measured 1:1. Does not Apply to source prefabs.
    /// </summary>
    public static class StoreSpatialRemasterV04Applier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";

        const float XMin = -0.55f;
        // 3.67 m 估宽放不下前排汤底柜和鸡汤机。按设备外包络加操作净距，右墙外移到估算 4.10 m。
        const float XMax = 3.55f;
        const float ZMin = -8.40f;
        const float ZMax = 3.20f;
        const float WallT = 0.14f;
        const float YCeil = 3.05f;
        const float PartitionZ = -2.70f;

        [MenuItem("RestaurantVirtualTraining/Store/Spatial Remaster V04 Estimated Rebuild")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var log = new StringBuilder();
            log.AppendLine("Spatial Remaster V04 estimated rebuild");

            DisableIfFound("StoreSpatial_V3");
            DisableKitchenEnvironmentLeftovers();

            RebuildShell(log);
            MoveEquipment(log);
            BuildFrontOfHouse(log);
            BuildBackOfHouse(log);
            LiftFloorStandingEquipment(log);
            PlacePlayerAndStand(log);
            ReplaceBrand(log);
            RetargetWorldLockedVisuals(log);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            var outDir = Path.GetFullPath("ProjectManagement/Reports/Store_Spatial_V4");
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "_apply_log.txt"), log.ToString(), new UTF8Encoding(false));
            return log.ToString();
        }

        static void RebuildShell(StringBuilder log)
        {
            var shell = GameObject.Find("StoreShell_Unique_V04");
            if (shell == null)
            {
                log.AppendLine("MISS StoreShell_Unique_V04");
                return;
            }

            float cx = (XMin + XMax) * 0.5f;
            float cz = (ZMin + ZMax) * 0.5f;
            float width = XMax - XMin;
            float depth = ZMax - ZMin;

            SetBox(shell.transform, "Floor_Indoor", new Vector3(cx, -0.05f, cz), new Vector3(width, 0.10f, depth), "Assets/Art/Materials/Store/Environment/M_Store_Floor_LightTiles.mat");
            SetBox(shell.transform, "Ceiling", new Vector3(cx, YCeil, cz), new Vector3(width + 0.10f, 0.12f, depth + 0.10f), "Assets/Art/Materials/Store/Environment/M_Store_Ceiling_Interior.mat");
            SetBox(shell.transform, "Wall_Left", new Vector3(XMin - WallT * 0.5f, 1.50f, cz), new Vector3(WallT, 3.00f, depth + WallT), "Assets/Art/Materials/Store/Environment/M_Store_Wall_WhiteTiles.mat");
            SetBox(shell.transform, "Wall_Right_Lower", new Vector3(XMax + WallT * 0.5f, 0.55f, cz), new Vector3(WallT, 1.10f, depth + WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_FurnitureWood.mat");
            SetBox(shell.transform, "Wall_Right_Upper", new Vector3(XMax + WallT * 0.5f, 2.05f, cz), new Vector3(WallT, 1.95f, depth + WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");
            SetBox(shell.transform, "Wall_Back", new Vector3(cx, 1.50f, ZMax + WallT * 0.5f), new Vector3(width + WallT * 2f, 3.00f, WallT), "Assets/Art/Materials/Store/Environment/M_Store_Wall_WhiteTiles.mat");
            DressFloor(shell.transform.Find("Floor_Indoor"));
            LiftIndoorFloorAboveStreet(shell.transform.Find("Floor_Indoor"));
            DressKitchenWalls(shell.transform);
            DressKitchenFloor(shell.transform);

            float doorL = 0.475f;
            float doorR = 1.925f;
            float leftW = doorL - XMin;
            float rightW = XMax - doorR;
            SetBox(shell.transform, "Wall_Front_L_V3", new Vector3(XMin + leftW * 0.5f, 1.50f, ZMin), new Vector3(leftW, 3.00f, WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");
            SetBox(shell.transform, "Wall_Front_R_V3", new Vector3(doorR + rightW * 0.5f, 1.50f, ZMin), new Vector3(rightW, 3.00f, WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");
            SetBox(shell.transform, "Wall_Front_Header_V3", new Vector3((doorL + doorR) * 0.5f, 2.625f, ZMin), new Vector3(doorR - doorL, 0.75f, WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");

            MoveLamp(shell.transform, "CeilingLamp_0", new Vector3(0.15f, 2.92f, -6.90f));
            MoveLamp(shell.transform, "CeilingLamp_1", new Vector3(2.55f, 2.92f, -6.90f));
            MoveLamp(shell.transform, "CeilingLamp_2", new Vector3(0.15f, 2.92f, -4.40f));
            MoveLamp(shell.transform, "CeilingLamp_3", new Vector3(2.55f, 2.92f, -4.40f));
            MoveLamp(shell.transform, "CeilingLamp_4", new Vector3(1.25f, 2.92f, -0.40f));
            MoveLamp(shell.transform, "CeilingLamp_5", new Vector3(1.25f, 2.92f, 1.80f));

            log.AppendLine("shell interior " + width.ToString("F2", CultureInfo.InvariantCulture) + " x " + depth.ToString("F2", CultureInfo.InvariantCulture));
        }

        static void MoveEquipment(StringBuilder log)
        {
            // 员工面向出餐玻璃（-Z）时，实拍 IMG-020/029/031：左汤底、中煮槽、右碗摞。
            MoveRoots(
                "NoodleBoiler_AxisCorrected_TEST",
                new[] { "NoodleBoiler_AxisCorrected_TEST", "LadleHoldAnchor" },
                new Vector3(1.48f, 0f, -2.08f),
                log);

            MoveRoots(
                "ServingBowl_Root",
                new[] { "ServingBowl_Root", "ServingCounter", "Ye2_BowlShelf" },
                new Vector3(0.78f, 0.84f, -2.12f),
                log);

            var broth = FindActiveRoot("BrothPot_Station");
            var oldBroth = broth != null ? broth.transform.position : new Vector3(1.265f, 0.84f, -0.115f);
            var newBroth = new Vector3(2.18f, 0.84f, -1.88f);
            MoveRoots(
                "BrothPot_Station",
                new[] { "BrothPot_Station", "RiceNoodle_Workstation", "SeasoningPacks", "SharedToppingsStation", "MeatChoices", "BrothLadle_Station" },
                newBroth,
                log);
            MoveYeBrothByDelta(oldBroth, newBroth,
                "Visual_SeasoningPack_Original_Sachet",
                "Visual_SeasoningPack_Tomato_Sachet",
                "Visual_SeasoningPack_Spicy_Sachet",
                "Visual_PotIngredients",
                "Visual_BowlVariants");

            var workstation = FindActiveRoot("RiceNoodle_Workstation");
            if (workstation != null)
            {
                workstation.transform.SetPositionAndRotation(new Vector3(2.62f, 0f, 2.48f), Quaternion.Euler(0f, 0f, 0f));
                log.AppendLine("RiceNoodle_Workstation moved to the rear so the turn-around sightline stays open");
            }

            var chicken = FindActiveRoot("ChickenBrothMachine");
            var oldChicken = chicken != null ? chicken.transform.position : new Vector3(2.90f, 0f, 0.03f);
            // 面向出餐时鸡汤机在汤底柜左侧（+X），与前排工位同区，不再挡在员工身后。
            var newChicken = new Vector3(3.05f, 0f, -1.72f);
            MoveRoots("ChickenBrothMachine", new[] { "ChickenBrothMachine", "LadleScoopPose" }, newChicken, log);
            MoveGateWithChicken(oldChicken, newChicken, log);
            MoveYeBrothByDelta(oldChicken, newChicken, "Visual_CookedChickenChunks", "Visual_AromaticBox_Hinged", "ChickenPrepVisualAnchor");
            MoveAromaticsWithChicken(newChicken, log);
            UpdateStockWaterFallback(newChicken - oldChicken, log);
        }

        static void MoveRoots(string pivotName, string[] rootNames, Vector3 newPivot, StringBuilder log)
        {
            var pivot = FindActiveRoot(pivotName);
            if (pivot == null)
            {
                log.AppendLine("MISS pivot " + pivotName);
                return;
            }
            var delta = newPivot - pivot.transform.position;
            foreach (var n in rootNames)
            {
                var go = FindActiveRoot(n);
                if (go == null) continue;
                go.transform.position += delta;
            }
            log.AppendLine("moved " + pivotName + " -> " + newPivot.ToString("F3") + " delta=" + delta.ToString("F3"));
        }

        static void MoveGateWithChicken(Vector3 oldChicken, Vector3 newChicken, StringBuilder log)
        {
            var gate = FindActiveRoot("ChickenStock_GateSkeleton");
            if (gate == null) return;
            var delta = newChicken - oldChicken;
            foreach (Transform child in gate.transform)
                child.position += delta;
            log.AppendLine("gate children shifted " + delta.ToString("F3"));
        }

        static void MoveYeBrothByDelta(Vector3 oldPivot, Vector3 newPivot, params string[] names)
        {
            var delta = newPivot - oldPivot;
            foreach (var n in names)
            {
                var go = FindActiveRoot(n);
                if (go != null) go.transform.position += delta;
            }
        }

        static void MoveAromaticsWithChicken(Vector3 chickenPos, StringBuilder log)
        {
            var set = FindActiveRoot("AromaticsIngredientSet_Blockout");
            var basket = FindActiveRoot("AromaticsBasket_Mesh");
            if (set == null || basket == null)
            {
                log.AppendLine("MISS aromatics or basket");
                return;
            }
            var target = basket.transform.position + new Vector3(0f, -0.08f, 0f);
            set.transform.position = target;
            log.AppendLine("aromatics moved with chicken basket -> " + target.ToString("F3") + " chicken=" + chickenPos.ToString("F3"));
        }

        static void UpdateStockWaterFallback(Vector3 delta, StringBuilder log)
        {
            var gate = FindActiveRoot("ChickenStock_GateSkeleton");
            if (gate == null) return;
            var ctrl = gate.GetComponent<RestaurantVirtualTraining.Training.ChickenStock.ChickenStockPreparationControllerV2>();
            if (ctrl == null) return;
            var so = new SerializedObject(ctrl);
            var vol = so.FindProperty("volumeFilledLocalPosition");
            var surf = so.FindProperty("surfaceFilledLocalPosition");
            if (vol != null) vol.vector3Value += delta;
            if (surf != null) surf.vector3Value += delta;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine("stock water fallback shifted");
        }

        static void BuildFrontOfHouse(StringBuilder log)
        {
            var root = EnsureRoot("StoreSpatial_V4");
            var foh = EnsureChild(root.transform, "FOH_V4");

            var wood = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_FurnitureWood.mat");
            var white = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_White.mat");
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_PartitionGlass_Clear_R2.mat");
            var alum = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_AlumFrame.mat");
            var paint = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");

            var counter = EnsureChild(foh.transform, "FOH_LeftCounter");
            ClearChildren(counter.transform);
            var counterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Store/KitchenEquip_T47/StoreServiceCounter_3DA.prefab");
            for (int i = 0; i < 4; i++)
            {
                var piece = PlacePrefab(counterPrefab, counter.transform, "ServiceCounter_" + i, new Vector3(-0.22f, 0.437f, -7.45f + i * 1.02f), Quaternion.identity);
                if (piece != null)
                {
                    DressCounter(piece);
                    AlignBottom(piece, 0.05f);
                }
            }
            MakeBox(counter.transform, "CounterTop", new Vector3(-0.20f, 0.93f, -5.32f), new Vector3(0.74f, 0.04f, 4.16f), white);
            MakeBox(counter.transform, "Banner", new Vector3(0.16f, 1.78f, -5.30f), new Vector3(0.03f, 0.16f, 3.20f), paint);
            for (int i = 0; i < 4; i++)
            {
                float z = -6.70f + i * 0.85f;
                MakeBox(counter.transform, "Lightbox_" + i, new Vector3(0.14f, 2.18f, z), new Vector3(0.04f, 0.58f, 0.78f), LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_LightboxEmission.mat"));
            }
            MakeLabel(counter.transform, "BannerText", "米线大王 现熬鸡汤", new Vector3(0.20f, 1.78f, -5.30f), new Vector3(0f, -90f, 0f), 0.16f);

            var dining = EnsureChild(foh.transform, "FOH_Dining");
            ClearChildren(dining.transform);
            var banquettePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Store/Furniture_YeVeto/YeBanquette_Continuous.fbx");
            var tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Store/Furniture/StoreTable_SquarePedestal.prefab");
            var stoolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Store/Furniture/StoreStool_WoodCushion.prefab");

            // 实拍卡座是贴墙连续木座，不用短模块冒充长条，也不做非均匀拉伸。
            // 模型原长 2.95 m。两段均匀缩放到 0.92，覆盖一线桌，依据是视频里卡座覆盖约五桌。
            const float banquetteScale = 0.92f;
            const float banquetteLen = 2.95f * banquetteScale;
            float banquetteStart = -8.12f;
            for (int i = 0; i < 2; i++)
            {
                float z = banquetteStart + banquetteLen * 0.5f + i * banquetteLen;
                var module = PlacePrefab(banquettePrefab, dining.transform, "Banquette_Continuous_" + i, new Vector3(XMax - 0.02f - 0.49f * banquetteScale, 0.05f, z), Quaternion.identity);
                if (module != null) module.transform.localScale = Vector3.one * banquetteScale;
                DressBanquette(module);
                AlignBottom(module, 0.05f);
            }
            MakeBox(dining.transform, "Wainscot", new Vector3(XMax - 0.03f, 0.55f, -5.45f), new Vector3(0.04f, 1.10f, 5.55f), wood);

            float[] tableZ = { -7.05f, -6.20f, -5.35f, -4.50f, -3.65f };
            for (int i = 0; i < tableZ.Length; i++)
            {
                var table = PlacePrefab(tablePrefab, dining.transform, "Table_" + (i + 1), new Vector3(2.58f, 0.05f, tableZ[i]), Quaternion.identity);
                DressTable(table);
                var stool = PlacePrefab(stoolPrefab, dining.transform, "Stool_" + (i + 1), new Vector3(1.86f, 0.05f, tableZ[i]), Quaternion.Euler(0f, 90f, 0f));
                DressStool(stool);
            }

            var windowTable = PlacePrefab(tablePrefab, dining.transform, "Table_Window", new Vector3(2.58f, 0.05f, -7.92f), Quaternion.identity);
            DressTable(windowTable);
            var windowStool = PlacePrefab(stoolPrefab, dining.transform, "Stool_Window_A", new Vector3(1.86f, 0.05f, -7.92f), Quaternion.Euler(0f, 90f, 0f));
            DressStool(windowStool);

            var part = EnsureChild(root.transform, "OpenKitchen_V4");
            float glassL = 0.58f;
            float glassR = XMax - 0.16f;
            float glassC = (glassL + glassR) * 0.5f;
            float glassW = glassR - glassL;
            MakeBox(part.transform, "CounterBase", new Vector3(glassC, 0.45f, PartitionZ), new Vector3(glassW, 0.90f, 0.55f), wood);
            MakeBox(part.transform, "CounterTop", new Vector3(glassC, 0.93f, PartitionZ), new Vector3(glassW + 0.08f, 0.06f, 0.62f), white);
            MakeBox(part.transform, "GlassPane", new Vector3(glassC, 1.70f, PartitionZ), new Vector3(glassW - 0.12f, 1.32f, 0.04f), glass);
            MakeBox(part.transform, "Frame_Header", new Vector3(glassC, 2.40f, PartitionZ), new Vector3(glassW + 0.08f, 0.08f, 0.08f), alum);
            MakeBox(part.transform, "Frame_Sill", new Vector3(glassC, 1.02f, PartitionZ), new Vector3(glassW + 0.08f, 0.06f, 0.08f), alum);
            MakeBox(part.transform, "Frame_L", new Vector3(glassL, 1.70f, PartitionZ), new Vector3(0.06f, 1.40f, 0.08f), alum);
            MakeBox(part.transform, "Frame_R", new Vector3(glassR, 1.70f, PartitionZ), new Vector3(0.06f, 1.40f, 0.08f), alum);

            var door = EnsureChild(part.transform, "StaffDoor_GreenCurtain");
            MakeBox(door.transform, "DoorFrame_L", new Vector3(-0.46f, 1.05f, PartitionZ), new Vector3(0.06f, 2.10f, 0.10f), alum);
            MakeBox(door.transform, "DoorFrame_R", new Vector3(0.46f, 1.05f, PartitionZ), new Vector3(0.06f, 2.10f, 0.10f), alum);
            MakeBox(door.transform, "DoorFrame_Top", new Vector3(0.00f, 2.12f, PartitionZ), new Vector3(0.98f, 0.06f, 0.10f), alum);
            var oldCurtain = door.transform.Find("GreenCurtain");
            if (oldCurtain != null) oldCurtain.gameObject.SetActive(false);
            var curtainMat = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_SignGreen.mat");
            for (int i = 0; i < 7; i++)
            {
                float x = -0.33f + i * 0.11f;
                var strip = MakeBox(door.transform, "CurtainStrip_" + i, new Vector3(x, 1.18f, PartitionZ + 0.02f), new Vector3(0.08f, 1.72f, 0.012f), curtainMat);
                var stripCol = strip.GetComponent<Collider>();
                if (stripCol != null) stripCol.enabled = false;
            }
            MakeLabel(door.transform, "CurtainText", "米线大王", new Vector3(0.00f, 1.55f, PartitionZ - 0.03f), Vector3.zero, 0.12f);

            log.AppendLine("FOH counter/dining/partition built");
        }

        static void BuildBackOfHouse(StringBuilder log)
        {
            var root = EnsureRoot("StoreSpatial_V4");
            var boh = EnsureChild(root.transform, "BOH_V4");
            ClearChildren(boh.transform);

            var fridge = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip_T47/StoreReachInFridge.prefab", boh.transform, "Fridge_ReachIn", new Vector3(-0.16f, 0f, -0.28f), Quaternion.Euler(0f, 90f, 0f));
            AlignBottom(fridge, 0f);
            var sink = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreSink_Double.prefab", boh.transform, "Sink_Double", new Vector3(-0.18f, 0f, 1.48f), Quaternion.Euler(0f, 90f, 0f));
            AlignBottom(sink, 0f);
            PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreShelf_Steel.prefab", boh.transform, "Shelf_Steel", new Vector3(-0.22f, 0f, 2.72f), Quaternion.Euler(0f, 90f, 0f));
            PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreCrate_Blue.prefab", boh.transform, "Crate_Blue_0", new Vector3(-0.22f, 0.42f, 2.72f), Quaternion.identity);
            PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreCrate_Blue.prefab", boh.transform, "Crate_Blue_1", new Vector3(-0.22f, 0.78f, 2.72f), Quaternion.identity);
            var prep = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StorePrepTable_Stainless.prefab", boh.transform, "PrepTable", new Vector3(0.82f, 0f, 1.52f), Quaternion.Euler(0f, 180f, 0f));
            AlignBottom(prep, 0f);
            PlacePrefabPath("Assets/Art/Models/Food/Props/CuttingBoard_PolyHaven.prefab", boh.transform, "CuttingBoard", new Vector3(0.82f, 0.92f, 1.52f), Quaternion.identity);
            PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip_T47/StoreExhaustHood_Commercial.prefab", boh.transform, "Hood", new Vector3(2.05f, 0.17f, -1.85f), Quaternion.identity);
            var induction = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreInductionRange_Cabinet.prefab", boh.transform, "InductionCabinet_Visual", new Vector3(2.18f, 0f, -1.88f), Quaternion.identity);
            AlignBottom(induction, 0f);

            // 炸炉放在员工转身可达的后排右侧，不占前排汤底和鸡汤操作位。
            var kit = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip_T47/StoreNoodleBoiler_VisualKit.prefab", boh.transform, "Fryer_VisualKit", new Vector3(2.95f, 0f, 1.35f), Quaternion.Euler(0f, 90f, 0f));
            if (kit != null)
            {
                foreach (Transform c in kit.transform)
                {
                    if (c.name.StartsWith("NB_")) c.gameObject.SetActive(false);
                }
                AlignBottom(kit, 0f);
            }

            log.AppendLine("BOH support placed; handwash and water-heater dedicated models still missing");
        }

        static void PlacePlayerAndStand(StringBuilder log)
        {
            var player = GameObject.Find("Player");
            if (player != null)
                player.transform.SetPositionAndRotation(new Vector3(1.20f, 0.08f, -7.45f), Quaternion.identity);

            var stand = GameObject.Find("Employee_Main_Working_Reference");
            if (stand == null) stand = new GameObject("Employee_Main_Working_Reference");
            stand.transform.SetPositionAndRotation(new Vector3(1.48f, 0f, -0.72f), Quaternion.Euler(0f, 180f, 0f));
            log.AppendLine("player and employee stand placed");
        }

        static void ReplaceBrand(StringBuilder log)
        {
            foreach (var tmp in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;
                if (tmp.text.Contains("蒙自源"))
                    tmp.text = tmp.text.Replace("蒙自源", "米线大王");
            }

            var shell = GameObject.Find("StoreShell_Unique_V04");
            if (shell != null)
            {
                var existing = shell.transform.Find("BrandSign_MixianDawang");
                if (existing == null)
                {
                    var sign = new GameObject("BrandSign_MixianDawang");
                    sign.transform.SetParent(shell.transform, false);
                    MakeLabel(sign.transform, "BrandText", "米线大王", new Vector3(1.20f, 2.72f, -8.28f), Vector3.zero, 0.42f);
                    MakeBox(sign.transform, "BowlMark", new Vector3(0.55f, 2.72f, -8.28f), new Vector3(0.28f, 0.18f, 0.04f), LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_SignGreen.mat"));
                }
            }
            var indoorBrand = GameObject.Find("BrandText");
            if (indoorBrand != null)
                indoorBrand.transform.rotation = Quaternion.identity;
            var banner = GameObject.Find("BannerText");
            if (banner != null)
            {
                banner.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                var bannerScale = banner.transform.localScale;
                banner.transform.localScale = new Vector3(Mathf.Abs(bannerScale.x), Mathf.Abs(bannerScale.y), Mathf.Abs(bannerScale.z));
            }
            var curtainText = GameObject.Find("CurtainText");
            if (curtainText != null)
                curtainText.transform.rotation = Quaternion.identity;
            foreach (var tmp in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                if (tmp != null && tmp.name == "BrandLabel")
                    tmp.gameObject.SetActive(false);
            }
            BrightenDiningLights();
            log.AppendLine("brand set to 米线大王");
        }

        static void RetargetWorldLockedVisuals(StringBuilder log)
        {
            foreach (var follow in Object.FindObjectsByType<RestaurantVirtualTraining.Training.ChickenStock.YeBrothFollowVisual>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(follow);
                var lockProp = so.FindProperty("lockWorldPose");
                if (lockProp != null && lockProp.boolValue)
                {
                    var target = so.FindProperty("followTarget").objectReferenceValue as Transform;
                    if (target != null)
                    {
                        so.FindProperty("lockedWorldPosition").vector3Value = follow.transform.position;
                        so.FindProperty("lockedWorldEuler").vector3Value = follow.transform.eulerAngles;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
            SnapStockWaterFallback(log);
            log.AppendLine("world-locked YeBroth visuals retargeted to current pose");
        }

        static void SnapStockWaterFallback(StringBuilder log)
        {
            var gate = FindActiveRoot("ChickenStock_GateSkeleton");
            if (gate == null) return;
            var ctrl = gate.GetComponent<RestaurantVirtualTraining.Training.ChickenStock.ChickenStockPreparationControllerV2>();
            if (ctrl == null) return;
            var so = new SerializedObject(ctrl);
            var anchor = so.FindProperty("waterSurfaceAnchor").objectReferenceValue as Transform;
            if (anchor == null) return;
            var vol = so.FindProperty("volumeFilledLocalPosition");
            var surf = so.FindProperty("surfaceFilledLocalPosition");
            if (vol != null) vol.vector3Value = new Vector3(anchor.position.x, anchor.position.y - 0.03f, anchor.position.z);
            if (surf != null) surf.vector3Value = anchor.position;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine("stock water fallback snapped to moved anchor " + anchor.position.ToString("F3"));
        }

        static void DisableKitchenEnvironmentLeftovers()
        {
            var env = GameObject.Find("KitchenEnvironment");
            if (env == null) return;
            foreach (var col in env.GetComponentsInChildren<Collider>(true))
                col.enabled = false;
        }

        static void DisableIfFound(string name)
        {
            var go = Find(name);
            if (go != null) go.SetActive(false);
        }

        static GameObject EnsureRoot(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            go.SetActive(true);
            return go;
        }

        static GameObject EnsureChild(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null)
            {
                t.gameObject.SetActive(true);
                return t.gameObject;
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(t.GetChild(i).gameObject);
        }

        static void SetBox(Transform parent, string name, Vector3 pos, Vector3 scale, string matPath)
        {
            var t = parent.Find(name);
            if (t == null) return;
            t.position = pos;
            t.rotation = Quaternion.identity;
            t.localScale = scale;
            var r = t.GetComponent<Renderer>();
            var mat = LoadMat(matPath);
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        static void MoveLamp(Transform parent, string name, Vector3 pos)
        {
            var t = parent.Find(name);
            if (t == null) return;
            var delta = pos - t.position;
            t.position = pos;
            foreach (Transform c in t)
                c.position += delta;
        }

        static void BrightenDiningLights()
        {
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.type != LightType.Point) continue;
                if (light.transform.position.z > -2.2f) continue;
                light.intensity = 3.6f;
                light.range = Mathf.Max(light.range, 8.5f);
                light.color = new Color(1f, 0.98f, 0.94f);
                if (light.transform.position.x > 0.8f)
                    light.transform.position = new Vector3(2.45f, light.transform.position.y, light.transform.position.z);
            }
        }

        static GameObject MakeBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var existing = parent.Find(name);
            GameObject go;
            if (existing != null) go = existing.gameObject;
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, true);
            }
            go.transform.SetPositionAndRotation(pos, Quaternion.identity);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        static void MakeLabel(Transform parent, string name, string text, Vector3 pos, Vector3 euler, float size)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            var tmp = go.GetComponent<TextMeshPro>();
            if (tmp == null) tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size * 10f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(3.2f, 0.4f);
        }

        static GameObject PlacePrefab(GameObject prefab, Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            if (prefab == null) return null;
            var existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (go == null) go = Object.Instantiate(prefab);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos, rot);
            return go;
        }

        static GameObject PlacePrefabPath(string path, Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            return PlacePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent, name, pos, rot);
        }

        static void DressBanquette(GameObject banq)
        {
            if (banq == null) return;
            var wood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            if (wood == null) wood = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_FurnitureWood.mat");
            if (wood == null) return;
            foreach (var r in banq.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = wood;
        }

        static void DressTable(GameObject table)
        {
            if (table == null) return;
            var top = EnsureLightTableMat();
            var black = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_TableBaseBlack.mat");
            foreach (var r in table.GetComponentsInChildren<Renderer>())
            {
                if (r.bounds.size.y < 0.12f && r.bounds.center.y > 0.55f && top != null)
                    r.sharedMaterial = top;
                else if (black != null)
                    r.sharedMaterial = black;
            }
        }

        static void DressCounter(GameObject counter)
        {
            if (counter == null) return;
            var wood = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_FurnitureWood.mat");
            if (wood == null) return;
            foreach (var r in counter.GetComponentsInChildren<Renderer>())
            {
                if (r.bounds.size.y < 0.08f && r.bounds.center.y > 0.7f) continue;
                r.sharedMaterial = wood;
            }
        }

        static void DressStool(GameObject stool)
        {
            if (stool == null) return;
            var wood = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_FurnitureWood.mat");
            if (wood == null) return;
            foreach (var r in stool.GetComponentsInChildren<Renderer>())
            {
                if (r.name.IndexOf("Cushion", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                r.sharedMaterial = wood;
            }
        }

        static void DressFloor(Transform floor)
        {
            if (floor == null) return;
            var mat = EnsureFloorMat();
            var r = floor.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        static void LiftFloorStandingEquipment(StringBuilder log)
        {
            string[] names =
            {
                "NoodleBoiler_AxisCorrected_TEST", "ChickenBrothMachine", "RiceNoodle_Workstation",
                "Fridge_ReachIn", "Sink_Double", "Shelf_Steel", "PrepTable", "Fryer_VisualKit",
                "InductionCabinet_Visual", "Hood"
            };
            foreach (var n in names)
            {
                var go = FindActiveRoot(n);
                if (go == null) continue;
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                foreach (var r in rs) if (r.enabled && r.gameObject.activeInHierarchy) b.Encapsulate(r.bounds);
                if (b.min.y < 0.045f)
                {
                    float dy = 0.05f - b.min.y;
                    go.transform.position += new Vector3(0f, dy, 0f);
                    if (n == "ChickenBrothMachine")
                        UpdateStockWaterFallback(new Vector3(0f, dy, 0f), log);
                    log.AppendLine("lifted " + n + " onto raised floor");
                }
            }

            var pot = FindActiveRoot("BrothPot_Station");
            if (pot != null && pot.transform.position.y < 0.88f)
            {
                pot.transform.position += new Vector3(0f, 0.05f, 0f);
                log.AppendLine("lifted BrothPot_Station with induction cabinet");
            }

            var prep = FindActiveRoot("PrepTable");
            var board = FindActiveRoot("CuttingBoard");
            if (prep != null && board != null)
            {
                var rs = prep.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    var b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    var bp = board.transform.position;
                    board.transform.position = new Vector3(bp.x, b.max.y + 0.01f, bp.z);
                }
            }
        }

        static void LiftIndoorFloorAboveStreet(Transform floor)
        {
            if (floor == null) return;
            // GroundFill 沥青顶面约 y=0.03，会盖住室内地坪。把室内地板抬到街道地面之上。
            var p = floor.position;
            floor.position = new Vector3(p.x, 0.00f, p.z);
        }

        static void DressKitchenWalls(Transform shell)
        {
            var mat = EnsureKitchenWallMat();
            if (mat == null) return;
            foreach (var name in new[] { "Wall_Left", "Wall_Back" })
            {
                var t = shell.Find(name);
                var r = t != null ? t.GetComponent<Renderer>() : null;
                if (r != null) r.sharedMaterial = mat;
            }

            var panel = shell.Find("Wall_Kitchen_RightTiles_V4");
            GameObject go;
            if (panel != null) go = panel.gameObject;
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Wall_Kitchen_RightTiles_V4";
                go.transform.SetParent(shell, true);
            }
            float z0 = PartitionZ;
            float z1 = ZMax;
            go.transform.SetPositionAndRotation(new Vector3(XMax - 0.02f, 1.50f, (z0 + z1) * 0.5f), Quaternion.identity);
            go.transform.localScale = new Vector3(0.04f, 3.00f, z1 - z0);
            var pr = go.GetComponent<Renderer>();
            if (pr != null) pr.sharedMaterial = mat;

            // 前厅左墙不应继续显示后厨砖色。用浅色墙板盖住隔断以前的左墙内侧。
            var fohWall = shell.Find("Wall_FOH_LeftPaint_V4");
            GameObject fohGo;
            if (fohWall != null) fohGo = fohWall.gameObject;
            else
            {
                fohGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fohGo.name = "Wall_FOH_LeftPaint_V4";
                fohGo.transform.SetParent(shell, true);
            }
            float fohZ0 = ZMin;
            float fohZ1 = PartitionZ;
            fohGo.transform.SetPositionAndRotation(new Vector3(XMin + 0.02f, 1.55f, (fohZ0 + fohZ1) * 0.5f), Quaternion.identity);
            fohGo.transform.localScale = new Vector3(0.04f, 2.90f, fohZ1 - fohZ0);
            var fohR = fohGo.GetComponent<Renderer>();
            var paint = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");
            if (fohR != null && paint != null) fohR.sharedMaterial = paint;
        }

        static void DressKitchenFloor(Transform shell)
        {
            var mat = EnsureKitchenFloorMat();
            if (mat == null || shell == null) return;
            var floor = shell.Find("Floor_Kitchen_V4");
            GameObject go;
            if (floor != null) go = floor.gameObject;
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Floor_Kitchen_V4";
                go.transform.SetParent(shell, true);
            }
            float z0 = PartitionZ;
            float z1 = ZMax;
            float cx = (XMin + XMax) * 0.5f;
            go.transform.SetPositionAndRotation(new Vector3(cx, 0.056f, (z0 + z1) * 0.5f), Quaternion.identity);
            go.transform.localScale = new Vector3(XMax - XMin, 0.012f, z1 - z0);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }

        static Material EnsureLightTableMat()
        {
            const string path = "Assets/Art/Materials/Store/Environment/M_Store_TableTop_Light_V4.mat";
            var mat = LoadMat(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) return LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_FurnitureWood.mat");
                mat = new Material(shader);
                mat.name = "M_Store_TableTop_Light_V4";
                AssetDatabase.CreateAsset(mat, path);
            }
            // 现有木纹是深褐，乘亮后仍发橙。实拍桌面是浅木色，本材质先用浅木固有色，不拿深木纹冒充。
            mat.SetTexture("_BaseMap", null);
            mat.SetColor("_BaseColor", new Color(0.86f, 0.72f, 0.48f, 1f));
            mat.SetFloat("_Smoothness", 0.28f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureFloorMat()
        {
            const string path = "Assets/Art/Materials/Store/Environment/M_Store_Floor_LightTiles_V4.mat";
            var mat = LoadMat(path);
            if (mat == null)
            {
                var source = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_LightTiles.mat");
                if (source == null) return null;
                mat = new Material(source);
                mat.name = "M_Store_Floor_LightTiles_V4";
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/Textures/Store/Environment/Floor_Tiles08/floor_tiles_08_Diffuse_2k.jpg");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(1.85f, 1.86f, 1.84f, 1f));
            mat.SetTextureScale("_BaseMap", new Vector2(0.85f, 2.6f));
            mat.SetFloat("_Smoothness", 0.42f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureKitchenFloorMat()
        {
            const string path = "Assets/Art/Materials/Store/Environment/M_Store_Floor_Kitchen_V4.mat";
            var mat = LoadMat(path);
            if (mat == null)
            {
                var source = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat");
                if (source == null) return null;
                mat = new Material(source);
                mat.name = "M_Store_Floor_Kitchen_V4";
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/Textures/Store/Environment/Floor_Tiles08/floor_tiles_08_Diffuse_2k.jpg");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(0.55f, 0.56f, 0.58f, 1f));
            mat.SetTextureScale("_BaseMap", new Vector2(2.2f, 3.4f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureKitchenWallMat()
        {
            const string path = "Assets/Art/Materials/Store/Environment/M_Store_Wall_KitchenSquare_V4.mat";
            var mat = LoadMat(path);
            if (mat == null)
            {
                var source = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WhiteTiles.mat");
                if (source == null) return null;
                mat = new Material(source);
                mat.name = "M_Store_Wall_KitchenSquare_V4";
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/Textures/Store/Environment/Wall_LongWhiteTiles/long_white_tiles_diff_2k.jpg");
            var nrm = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/Textures/Store/Environment/Wall_LongWhiteTiles/long_white_tiles_nor_gl_2k.jpg");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            if (nrm != null) mat.SetTexture("_BumpMap", nrm);
            mat.SetColor("_BaseColor", new Color(1.55f, 1.55f, 1.52f, 1f));
            mat.SetTextureScale("_BaseMap", new Vector2(3.2f, 1.6f));
            mat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void AlignBottom(GameObject go, float y)
        {
            if (go == null) return;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            go.transform.position += new Vector3(0f, y - b.min.y, 0f);
        }

        static void TintTableTop(GameObject table)
        {
            if (table == null) return;
            var mat = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_TableTop_Wood_R3.mat");
            if (mat == null) return;
            foreach (var r in table.GetComponentsInChildren<Renderer>())
            {
                if (r.bounds.size.y < 0.12f && r.bounds.center.y > 0.55f)
                    r.sharedMaterial = mat;
            }
        }

        static Material LoadMat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

        static GameObject Find(string n) => FindActiveRoot(n);

        static GameObject FindActiveRoot(string n)
        {
            GameObject fallback = null;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t.name != n) continue;
                if (t.gameObject.activeInHierarchy) return t.gameObject;
                if (fallback == null) fallback = t.gameObject;
            }
            return fallback;
        }
    }
}
#endif
