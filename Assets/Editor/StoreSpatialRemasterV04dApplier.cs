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
    /// V4d: photo-estimated store rebuild with a usable staff aisle.
    /// Employee faces the glass. Not a measured 1:1 survey.
    /// </summary>
    public static class StoreSpatialRemasterV04dApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";

        const float XMin = -2.40f;
        const float XMax = 4.28f;
        const float ZMin = -8.40f;
        const float ZMax = 3.20f;
        const float WallT = 0.14f;
        const float YCeil = 3.05f;
        const float SplitX = 1.48f;
        const float CounterEndZ = -3.24f;
        const float StaffGapZ0 = -3.22f;
        const float StaffGapZ1 = -2.28f;
        const float LineX = 0.18f;
        const float StandX = -0.88f;

        [MenuItem("RestaurantVirtualTraining/Store/Spatial Remaster V04c Photo Topology")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var log = new StringBuilder();
            log.AppendLine("Spatial Remaster V04d photo-estimated topology");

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
            FitHoodInsideKitchen(log);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            var outDir = Path.GetFullPath("ProjectManagement/Reports/Store_Spatial_V4");
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "_apply_log_v4d.txt"), log.ToString(), new UTF8Encoding(false));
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

            SetBox(shell.transform, "Floor_Indoor", new Vector3(cx, 0.00f, cz), new Vector3(width, 0.10f, depth), null);
            DressFloor(shell.transform.Find("Floor_Indoor"));
            SetBox(shell.transform, "Ceiling", new Vector3(cx, YCeil, cz), new Vector3(width + 0.10f, 0.12f, depth + 0.10f), "Assets/Art/Materials/Store/Environment/M_Store_Ceiling_Interior.mat");
            SetBox(shell.transform, "Wall_Left", new Vector3(XMin - WallT * 0.5f, 1.50f, cz), new Vector3(WallT, 3.00f, depth + WallT), null);
            SetBox(shell.transform, "Wall_Right_Lower", new Vector3(XMax + WallT * 0.5f, 0.55f, cz), new Vector3(WallT, 1.10f, depth + WallT), "Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            SetBox(shell.transform, "Wall_Right_Upper", new Vector3(XMax + WallT * 0.5f, 2.05f, cz), new Vector3(WallT, 1.95f, depth + WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");
            SetBox(shell.transform, "Wall_Back", new Vector3(cx, 1.50f, ZMax + WallT * 0.5f), new Vector3(width + WallT * 2f, 3.00f, WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");
            var back = shell.transform.Find("Wall_Back");
            if (back != null) back.gameObject.SetActive(true);

            DressKitchenSurfaces(shell.transform);

            float doorL = 1.18f;
            float doorR = 2.63f;
            float leftW = doorL - XMin;
            float rightW = XMax - doorR;
            SetBox(shell.transform, "Wall_Front_L_V3", new Vector3(XMin + leftW * 0.5f, 1.50f, ZMin), new Vector3(leftW, 3.00f, WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");
            SetBox(shell.transform, "Wall_Front_R_V3", new Vector3(doorR + rightW * 0.5f, 1.50f, ZMin), new Vector3(rightW, 3.00f, WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");
            SetBox(shell.transform, "Wall_Front_Header_V3", new Vector3((doorL + doorR) * 0.5f, 2.625f, ZMin), new Vector3(doorR - doorL, 0.75f, WallT), "Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");

            MoveLamp(shell.transform, "CeilingLamp_0", new Vector3(-0.55f, 2.92f, -6.60f));
            MoveLamp(shell.transform, "CeilingLamp_1", new Vector3(2.85f, 2.92f, -6.60f));
            MoveLamp(shell.transform, "CeilingLamp_2", new Vector3(-0.55f, 2.92f, -3.80f));
            MoveLamp(shell.transform, "CeilingLamp_3", new Vector3(2.85f, 2.92f, -3.80f));
            MoveLamp(shell.transform, "CeilingLamp_4", new Vector3(-0.55f, 2.92f, 0.20f));
            MoveLamp(shell.transform, "CeilingLamp_5", new Vector3(2.85f, 2.92f, 1.80f));

            var oldRightTiles = shell.transform.Find("Wall_Kitchen_RightTiles_V4");
            if (oldRightTiles != null) oldRightTiles.gameObject.SetActive(false);
            var oldFohPaint = shell.transform.Find("Wall_FOH_LeftPaint_V4");
            if (oldFohPaint != null) oldFohPaint.gameObject.SetActive(false);
            var oldKitchenFloor = shell.transform.Find("Floor_Kitchen_V4");
            if (oldKitchenFloor != null) oldKitchenFloor.gameObject.SetActive(false);

            log.AppendLine("shell interior " + width.ToString("F2", CultureInfo.InvariantCulture) + " x " + depth.ToString("F2", CultureInfo.InvariantCulture));
        }

        static void MoveEquipment(StringBuilder log)
        {
            // Employee faces glass (+X). From the entrance toward the curtain:
            // noodle boiler, bowls, broth induction, chicken machine.
            PlaceCluster(
                "NoodleBoiler_AxisCorrected_TEST",
                new[] { "NoodleBoiler_AxisCorrected_TEST", "LadleHoldAnchor" },
                new Vector3(LineX, 0.05f, -7.05f),
                Quaternion.Euler(0f, 90f, 0f),
                log);

            PlaceCluster(
                "Ye2_BowlShelf",
                new[] { "ServingBowl_Root", "ServingCounter", "Ye2_BowlShelf" },
                new Vector3(LineX + 0.04f, 0.00f, -6.05f),
                Quaternion.Euler(0f, 90f, 0f),
                log);

            PlaceCluster(
                "BrothPot_Station",
                new[] { "BrothPot_Station", "SeasoningPacks", "SharedToppingsStation", "MeatChoices", "BrothLadle_Station" },
                new Vector3(LineX + 0.02f, 0.89f, -5.05f),
                Quaternion.Euler(0f, 90f, 0f),
                log);

            var chicken = FindActiveRoot("ChickenBrothMachine");
            var oldChickenPos = chicken != null ? chicken.transform.position : new Vector3(3.05f, 0.05f, -1.72f);
            var oldChickenRot = chicken != null ? chicken.transform.rotation : Quaternion.Euler(0f, 180f, 0f);
            PlaceCluster(
                "ChickenBrothMachine",
                new[] { "ChickenBrothMachine", "LadleScoopPose" },
                new Vector3(LineX, 0.05f, -4.00f),
                Quaternion.Euler(0f, 90f, 0f),
                log);
            MoveGateWithChicken(oldChickenPos, oldChickenRot, log);
            MoveAromaticsWithChicken(log);
            SnapBoundsCenterZ("Ye2_BowlShelf", -6.05f, new[] { "ServingBowl_Root", "ServingCounter", "Ye2_BowlShelf" }, log);
            KeepLineClearOfCounter(log);
        }

        static void SnapBoundsCenterZ(string boundsName, float targetZ, string[] rootNames, StringBuilder log)
        {
            var boundsGo = FindActiveRoot(boundsName);
            if (boundsGo == null) return;
            var b = ActiveBounds(boundsGo);
            if (b.size.sqrMagnitude < 0.0001f) return;
            float dz = targetZ - b.center.z;
            if (Mathf.Abs(dz) < 0.01f) return;
            foreach (var n in rootNames)
            {
                var go = FindActiveRoot(n);
                if (go == null) continue;
                go.transform.position += new Vector3(0f, 0f, dz);
            }
            log.AppendLine("snapped " + boundsName + " bounds center z by " + dz.ToString("F3", CultureInfo.InvariantCulture));
        }

        static void KeepLineClearOfCounter(StringBuilder log)
        {
            PullClusterOffCounter("NoodleBoiler_AxisCorrected_TEST", new[] { "NoodleBoiler_AxisCorrected_TEST", "LadleHoldAnchor" }, log);
            PullClusterOffCounter("Ye2_BowlShelf", new[] { "ServingBowl_Root", "ServingCounter", "Ye2_BowlShelf" }, log);
            PullClusterOffCounter("BrothPot_Station", new[] { "BrothPot_Station", "SeasoningPacks", "SharedToppingsStation", "MeatChoices", "BrothLadle_Station", "InductionCabinet_Visual" }, log);
            PullClusterOffCounter("ChickenBrothMachine", new[] { "ChickenBrothMachine", "LadleScoopPose" }, log);
            var chicken = FindActiveRoot("ChickenBrothMachine");
            if (chicken != null)
            {
                var gate = FindActiveRoot("ChickenStock_GateSkeleton");
                if (gate != null)
                {
                    // Gate children already followed the chicken pose; keep them with any later pull.
                }
            }
        }

        static void PullClusterOffCounter(string boundsName, string[] rootNames, StringBuilder log)
        {
            var boundsGo = FindActiveRoot(boundsName);
            if (boundsGo == null) return;
            var b = ActiveBounds(boundsGo);
            if (b.size.sqrMagnitude < 0.0001f) return;
            float limit = SplitX - 0.84f;
            if (b.max.x <= limit) return;
            float dx = limit - b.max.x;
            foreach (var n in rootNames)
            {
                var go = FindActiveRoot(n);
                if (go == null) continue;
                go.transform.position += new Vector3(dx, 0f, 0f);
            }
            if (boundsName == "ChickenBrothMachine")
            {
                var gate = FindActiveRoot("ChickenStock_GateSkeleton");
                if (gate != null)
                {
                    foreach (Transform child in gate.transform)
                        child.position += new Vector3(dx, 0f, 0f);
                }
                MoveAromaticsWithChicken(log);
            }
            log.AppendLine("pulled " + boundsName + " off counter by " + dx.ToString("F3", CultureInfo.InvariantCulture));
        }

        static void PlaceCluster(string pivotName, string[] rootNames, Vector3 newPivot, Quaternion newRot, StringBuilder log)
        {
            var pivot = FindActiveRoot(pivotName);
            if (pivot == null)
            {
                log.AppendLine("MISS pivot " + pivotName);
                return;
            }

            var oldPos = pivot.transform.position;
            var oldRot = pivot.transform.rotation;
            var deltaRot = newRot * Quaternion.Inverse(oldRot);
            foreach (var n in rootNames)
            {
                var go = FindActiveRoot(n);
                if (go == null) continue;
                var rel = go.transform.position - oldPos;
                go.transform.SetPositionAndRotation(newPivot + deltaRot * rel, deltaRot * go.transform.rotation);
            }
            log.AppendLine("placed " + pivotName + " -> " + newPivot.ToString("F3") + " yaw=" + newRot.eulerAngles.y.ToString("F1", CultureInfo.InvariantCulture));
        }

        static void MoveGateWithChicken(Vector3 oldPos, Quaternion oldRot, StringBuilder log)
        {
            var chicken = FindActiveRoot("ChickenBrothMachine");
            var gate = FindActiveRoot("ChickenStock_GateSkeleton");
            if (chicken == null || gate == null) return;
            var deltaRot = chicken.transform.rotation * Quaternion.Inverse(oldRot);
            foreach (Transform child in gate.transform)
            {
                var rel = child.position - oldPos;
                child.SetPositionAndRotation(chicken.transform.position + deltaRot * rel, deltaRot * child.rotation);
            }
            log.AppendLine("gate children followed chicken");
        }

        static void MoveAromaticsWithChicken(StringBuilder log)
        {
            var basket = FindActiveRoot("AromaticsBasket_Mesh");
            var set = FindActiveRoot("AromaticsIngredientSet_Blockout");
            if (basket == null || set == null)
            {
                log.AppendLine("MISS aromatics or basket");
                return;
            }
            set.transform.position = basket.transform.position + new Vector3(0f, -0.08f, 0f);
            log.AppendLine("aromatics snapped to chicken basket");
        }

        static void BuildFrontOfHouse(StringBuilder log)
        {
            var root = EnsureRoot("StoreSpatial_V4");
            var foh = EnsureChild(root.transform, "FOH_V4");

            var wood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat")
                       ?? LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_FurnitureWood.mat");
            var white = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_White.mat");
            var glass = EnsureGlassMat();
            var alum = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_AlumFrame.mat");
            var paint = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_WallPaint.mat");
            var green = LoadMat("Assets/Art/Materials/Store/YeVeto/M_Ye2_SignGreen.mat");

            var counter = EnsureChild(foh.transform, "FOH_LeftCounter");
            ClearChildren(counter.transform);
            var counterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Store/KitchenEquip_T47/StoreServiceCounter_3DA.prefab");
            for (int i = 0; i < 6; i++)
            {
                float z = -7.95f + i * 0.78f;
                var piece = PlacePrefab(counterPrefab, counter.transform, "ServiceCounter_" + i, new Vector3(SplitX - 0.34f, 0.437f, z), Quaternion.identity);
                if (piece != null)
                {
                    DressCounter(piece);
                    AlignBottom(piece, 0.05f);
                }
            }
            MakeBox(counter.transform, "CounterTop", new Vector3(SplitX - 0.36f, 0.93f, -5.55f), new Vector3(0.72f, 0.04f, 4.90f), white);
            MakeBox(counter.transform, "CounterKick", new Vector3(SplitX + 0.03f, 0.46f, -5.55f), new Vector3(0.08f, 0.88f, 4.90f), wood);
            MakeBox(counter.transform, "Banner", new Vector3(SplitX + 0.01f, 1.78f, -5.45f), new Vector3(0.02f, 0.18f, 3.40f), paint);
            for (int i = 0; i < 4; i++)
            {
                float z = -6.75f + i * 0.88f;
                MakeBox(counter.transform, "Lightbox_" + i, new Vector3(SplitX + 0.02f, 2.22f, z), new Vector3(0.03f, 0.52f, 0.80f), LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_LightboxEmission.mat"));
            }
            // Dining face uses the normal string. Curtain text at the same yaw is readable from the aisle.
            MakeLabel(counter.transform, "BannerText", "米线大王 现熬鸡汤", new Vector3(SplitX + 0.05f, 1.78f, -5.45f), new Vector3(0f, -90f, 0f), 0.14f);
            MakeLabel(counter.transform, "BannerText_Back", "米线大王 现熬鸡汤", new Vector3(SplitX - 0.02f, 1.78f, -5.45f), new Vector3(0f, 90f, 0f), 0.12f);

            var dining = EnsureChild(foh.transform, "FOH_Dining");
            ClearChildren(dining.transform);
            var tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Store/Furniture/StoreTable_SquarePedestal.prefab");
            var stoolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Store/Furniture/StoreStool_WoodCushion.prefab");

            BuildBanquetteRun(dining.transform, wood);
            MakeBox(dining.transform, "Wainscot", new Vector3(XMax - 0.03f, 0.55f, -2.40f), new Vector3(0.04f, 1.10f, 11.40f), wood);
            MakeBox(dining.transform, "Wainscot_Back", new Vector3(2.90f, 0.55f, ZMax - 0.03f), new Vector3(2.60f, 1.10f, 0.04f), wood);

            float[] tableZ = { -7.05f, -6.15f, -5.25f, -4.35f, -3.45f };
            for (int i = 0; i < tableZ.Length; i++)
            {
                var table = PlacePrefab(tablePrefab, dining.transform, "Table_" + (i + 1), new Vector3(3.22f, 0.05f, tableZ[i]), Quaternion.identity);
                DressTable(table);
                AlignBottom(table, 0.05f);
                var stool = PlacePrefab(stoolPrefab, dining.transform, "Stool_" + (i + 1), new Vector3(2.68f, 0.05f, tableZ[i]), Quaternion.Euler(0f, 90f, 0f));
                DressStool(stool);
                AlignBottom(stool, 0.05f);
            }

            PlaceDiningSet(dining.transform, tablePrefab, stoolPrefab, "Table_Window_A", "Stool_Window_A", new Vector3(3.28f, 0.05f, -8.00f), new Vector3(2.72f, 0.05f, -8.00f));
            PlaceDiningSet(dining.transform, tablePrefab, stoolPrefab, "Table_Rear_A", "Stool_Rear_A", new Vector3(2.70f, 0.05f, 2.35f), new Vector3(2.70f, 0.05f, 1.82f));
            PlaceDiningSet(dining.transform, tablePrefab, stoolPrefab, "Table_Rear_B", "Stool_Rear_B", new Vector3(3.52f, 0.05f, 2.35f), new Vector3(3.52f, 0.05f, 1.82f));

            var part = EnsureChild(root.transform, "OpenKitchen_V4");
            ClearChildren(part.transform);
            float glassZ0 = -7.85f;
            float glassZ1 = CounterEndZ;
            float glassC = (glassZ0 + glassZ1) * 0.5f;
            float glassLen = glassZ1 - glassZ0;
            MakeBox(part.transform, "CounterBase", new Vector3(SplitX, 0.45f, glassC), new Vector3(0.16f, 0.90f, glassLen), wood);
            MakeBox(part.transform, "GlassPane", new Vector3(SplitX, 1.70f, glassC), new Vector3(0.03f, 1.28f, glassLen - 0.08f), glass);
            MakeBox(part.transform, "Frame_Header", new Vector3(SplitX, 2.38f, glassC), new Vector3(0.07f, 0.07f, glassLen), alum);
            MakeBox(part.transform, "Frame_Sill", new Vector3(SplitX, 1.04f, glassC), new Vector3(0.07f, 0.05f, glassLen), alum);
            MakeBox(part.transform, "Frame_Front", new Vector3(SplitX, 1.70f, glassZ0), new Vector3(0.07f, 1.36f, 0.05f), alum);
            MakeBox(part.transform, "Frame_Rear", new Vector3(SplitX, 1.70f, glassZ1), new Vector3(0.07f, 1.36f, 0.05f), alum);

            float rearWallZ0 = StaffGapZ1;
            float rearWallC = (rearWallZ0 + ZMax) * 0.5f;
            float rearWallLen = ZMax - rearWallZ0;
            MakeBox(part.transform, "KitchenDiningWall", new Vector3(SplitX, 1.50f, rearWallC), new Vector3(0.12f, 3.00f, rearWallLen), paint);
            MakeBox(part.transform, "KitchenFrontBulkhead", new Vector3((XMin + SplitX) * 0.5f, 1.35f, ZMin + 0.28f), new Vector3(SplitX - XMin - 0.08f, 2.70f, 0.10f), paint);

            var door = EnsureChild(part.transform, "StaffDoor_GreenCurtain");
            MakeBox(door.transform, "DoorFrame_L", new Vector3(SplitX, 1.05f, StaffGapZ0), new Vector3(0.10f, 2.10f, 0.06f), alum);
            MakeBox(door.transform, "DoorFrame_R", new Vector3(SplitX, 1.05f, StaffGapZ1), new Vector3(0.10f, 2.10f, 0.06f), alum);
            MakeBox(door.transform, "DoorFrame_Top", new Vector3(SplitX, 2.12f, (StaffGapZ0 + StaffGapZ1) * 0.5f), new Vector3(0.10f, 0.06f, StaffGapZ1 - StaffGapZ0), alum);
            for (int i = 0; i < 9; i++)
            {
                float z = StaffGapZ0 + 0.08f + i * 0.095f;
                var strip = MakeBox(door.transform, "CurtainStrip_" + i, new Vector3(SplitX, 1.05f, z), new Vector3(0.01f, 1.95f, 0.07f), green);
                var stripCol = strip.GetComponent<Collider>();
                if (stripCol != null) stripCol.enabled = false;
            }
            MakeLabel(door.transform, "CurtainText", "米线大王", new Vector3(SplitX + 0.03f, 1.48f, (StaffGapZ0 + StaffGapZ1) * 0.5f), new Vector3(0f, -90f, 0f), 0.10f);
            MakeLabel(door.transform, "CurtainText_Kitchen", "米线大王", new Vector3(SplitX - 0.03f, 1.48f, (StaffGapZ0 + StaffGapZ1) * 0.5f), new Vector3(0f, 90f, 0f), 0.10f);

            log.AppendLine("FOH counter, glass, banquette and dining built");
        }

        static void BuildBanquetteRun(Transform dining, Material wood)
        {
            // Photo banquette is a continuous wood bench with a grooved back.
            // StoreBanquette_WoodModule is a 0.48 m low bench and is not used as a stretched substitute.
            const float seg = 0.68f;
            const float z0 = -8.05f;
            int count = 12;
            float seatX = XMax - 0.28f;
            for (int i = 0; i < count; i++)
            {
                float z = z0 + seg * 0.5f + i * seg;
                MakeBox(dining, "Banquette_Seat_" + i, new Vector3(seatX, 0.42f, z), new Vector3(0.48f, 0.06f, seg - 0.02f), wood);
                MakeBox(dining, "Banquette_Base_" + i, new Vector3(seatX + 0.02f, 0.21f, z), new Vector3(0.42f, 0.36f, seg - 0.03f), wood);
                MakeBox(dining, "Banquette_Back_" + i, new Vector3(XMax - 0.07f, 0.78f, z), new Vector3(0.05f, 0.58f, seg - 0.02f), wood);
                for (int r = 0; r < 3; r++)
                {
                    float y = 0.56f + r * 0.14f;
                    MakeBox(dining, "Banquette_Rail_" + i + "_" + r, new Vector3(XMax - 0.10f, y, z), new Vector3(0.03f, 0.035f, seg - 0.03f), wood);
                }
            }
        }

        static void PlaceDiningSet(Transform parent, GameObject tablePrefab, GameObject stoolPrefab, string tableName, string stoolName, Vector3 tablePos, Vector3 stoolPos)
        {
            var table = PlacePrefab(tablePrefab, parent, tableName, tablePos, Quaternion.identity);
            DressTable(table);
            AlignBottom(table, 0.05f);
            var stool = PlacePrefab(stoolPrefab, parent, stoolName, stoolPos, Quaternion.identity);
            DressStool(stool);
            AlignBottom(stool, 0.05f);
        }

        static void BuildBackOfHouse(StringBuilder log)
        {
            var root = EnsureRoot("StoreSpatial_V4");
            var boh = EnsureChild(root.transform, "BOH_V4");
            ClearChildren(boh.transform);

            // Employee faces +X. Behind (-X) is the left-wall auxiliary row.
            // Employee left (+Z) is wash, shelf and fridge.
            var fryer = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip_T47/StoreNoodleBoiler_VisualKit.prefab", boh.transform, "Fryer_VisualKit", new Vector3(-1.92f, 0f, -5.50f), Quaternion.Euler(0f, 90f, 0f));
            if (fryer != null)
            {
                foreach (Transform c in fryer.transform)
                {
                    if (c.name.StartsWith("NB_")) c.gameObject.SetActive(false);
                }
                AlignBottom(fryer, 0.05f);
            }

            var prep = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StorePrepTable_Stainless.prefab", boh.transform, "PrepTable", new Vector3(-1.92f, 0f, -7.25f), Quaternion.Euler(0f, 90f, 0f));
            AlignBottom(prep, 0.05f);
            PlacePrefabPath("Assets/Art/Models/Food/Props/CuttingBoard_PolyHaven.prefab", boh.transform, "CuttingBoard", new Vector3(-1.92f, 0.92f, -7.25f), Quaternion.identity);

            var workstation = FindActiveRoot("RiceNoodle_Workstation");
            if (workstation != null)
            {
                workstation.transform.SetPositionAndRotation(new Vector3(-1.78f, 0.05f, -4.55f), Quaternion.Euler(0f, 90f, 0f));
                AlignBottom(workstation, 0.05f);
                log.AppendLine("RiceNoodle_Workstation moved to the auxiliary wall behind the staff aisle");
            }

            var fridge = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip_T47/StoreReachInFridge.prefab", boh.transform, "Fridge_ReachIn", new Vector3(-1.88f, 0f, -0.35f), Quaternion.Euler(0f, 90f, 0f));
            AlignBottom(fridge, 0.05f);
            var sink = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreSink_Double.prefab", boh.transform, "Sink_Double", new Vector3(-1.55f, 0f, 1.55f), Quaternion.Euler(0f, 90f, 0f));
            AlignBottom(sink, 0.05f);
            PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreShelf_Steel.prefab", boh.transform, "Shelf_Steel", new Vector3(-1.92f, 0f, 2.55f), Quaternion.Euler(0f, 90f, 0f));
            PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreCrate_Blue.prefab", boh.transform, "Crate_Blue_0", new Vector3(-1.92f, 0.42f, 2.55f), Quaternion.identity);
            PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreCrate_Blue.prefab", boh.transform, "Crate_Blue_1", new Vector3(-1.92f, 0.78f, 2.55f), Quaternion.identity);

            var induction = PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip/StoreInductionRange_Cabinet.prefab", boh.transform, "InductionCabinet_Visual", new Vector3(LineX + 0.02f, 0f, -5.05f), Quaternion.Euler(0f, 90f, 0f));
            AlignBottom(induction, 0.05f);
            PlacePrefabPath("Assets/Art/Models/Store/KitchenEquip_T47/StoreExhaustHood_Commercial.prefab", boh.transform, "Hood", new Vector3(-0.20f, 0.05f, -5.50f), Quaternion.identity);
            KeepLineClearOfCounter(log);

            log.AppendLine("BOH auxiliary row behind employee; wash and fridge on employee left. Handwash and water heater models still missing.");
        }

        static void FitHoodInsideKitchen(StringBuilder log)
        {
            var hood = FindActiveRoot("Hood");
            if (hood == null) return;
            var b = ActiveBounds(hood);
            if (b.size.sqrMagnitude < 0.0001f) return;
            float maxAllowed = SplitX - 0.08f;
            if (b.max.x > maxAllowed)
            {
                hood.transform.position += new Vector3(maxAllowed - b.max.x, 0f, 0f);
                log.AppendLine("hood pulled back inside glass");
            }
            b = ActiveBounds(hood);
            if (b.min.x < XMin + 0.04f)
            {
                hood.transform.position += new Vector3((XMin + 0.04f) - b.min.x, 0f, 0f);
                log.AppendLine("hood pulled off left wall");
            }
        }

        static void PlacePlayerAndStand(StringBuilder log)
        {
            var player = GameObject.Find("Player");
            if (player != null)
                player.transform.SetPositionAndRotation(new Vector3(2.05f, 0.08f, -7.35f), Quaternion.identity);

            var stand = GameObject.Find("Employee_Main_Working_Reference");
            if (stand == null) stand = new GameObject("Employee_Main_Working_Reference");
            stand.transform.SetPositionAndRotation(new Vector3(StandX, 0.05f, -7.05f), Quaternion.Euler(0f, 90f, 0f));
            var storefront = FindActiveRoot("Ye3_Storefront");
            if (storefront != null)
            {
                var p = storefront.transform.position;
                storefront.transform.position = new Vector3(1.90f, p.y, ZMin);
                log.AppendLine("storefront recentered on the customer door");
            }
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

            var indoorBrand = GameObject.Find("BrandText");
            if (indoorBrand != null)
                indoorBrand.transform.rotation = Quaternion.identity;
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
            SnapFollow("Visual_SeasoningPack_Original_Sachet", "BrothPot_Station", new Vector3(-0.18f, 0.12f, 0.10f));
            SnapFollow("Visual_SeasoningPack_Tomato_Sachet", "BrothPot_Station", new Vector3(-0.18f, 0.12f, -0.08f));
            SnapFollow("Visual_SeasoningPack_Spicy_Sachet", "BrothPot_Station", new Vector3(-0.18f, 0.12f, 0.26f));
            SnapFollow("Visual_PotIngredients", "BrothPot_Station", new Vector3(-0.22f, 0.08f, 0.00f));
            SnapFollow("Visual_BowlVariants", "ServingCounter", new Vector3(-0.10f, 0.08f, 0.00f));
            SnapFollow("Visual_CookedChickenChunks", "ChickenBrothMachine", new Vector3(-0.20f, 0.70f, 0.00f));
            SnapFollow("Visual_AromaticBox_Hinged", "ChickenBrothMachine", new Vector3(-0.35f, 0.55f, 0.18f));
            SnapFollow("ChickenPrepVisualAnchor", "ChickenBrothMachine", new Vector3(-0.30f, 0.55f, -0.16f));

            foreach (var follow in Object.FindObjectsByType<RestaurantVirtualTraining.Training.ChickenStock.YeBrothFollowVisual>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(follow);
                var lockProp = so.FindProperty("lockWorldPose");
                if (lockProp != null && lockProp.boolValue)
                {
                    so.FindProperty("lockedWorldPosition").vector3Value = follow.transform.position;
                    so.FindProperty("lockedWorldEuler").vector3Value = follow.transform.eulerAngles;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            SnapStockWaterFallback(log);
            log.AppendLine("world-locked YeBroth visuals retargeted to current pose");
        }

        static void SnapFollow(string visualName, string hostName, Vector3 localOffset)
        {
            var visual = FindActiveRoot(visualName);
            var host = FindActiveRoot(hostName);
            if (visual == null || host == null) return;
            visual.transform.position = host.transform.TransformPoint(localOffset);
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
            foreach (var r in env.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
            foreach (var col in env.GetComponentsInChildren<Collider>(true))
                col.enabled = false;
        }

        static void DisableIfFound(string name)
        {
            var go = FindActiveRoot(name);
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
            t.gameObject.SetActive(true);
            t.position = pos;
            t.rotation = Quaternion.identity;
            t.localScale = scale;
            if (string.IsNullOrEmpty(matPath)) return;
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
                if (light.transform.position.x < SplitX) continue;
                light.intensity = 4.2f;
                light.range = Mathf.Max(light.range, 8.0f);
                light.color = new Color(1f, 0.97f, 0.92f);
            }
        }

        static GameObject MakeBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos, Quaternion.identity);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        static void MakeLabel(Transform parent, string name, string text, Vector3 pos, Vector3 euler, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            var tmp = go.AddComponent<TextMeshPro>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP_MSYH_Dynamic.asset");
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size * 10f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(3.4f, 0.42f);
        }

        static GameObject PlacePrefab(GameObject prefab, Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            if (prefab == null) return null;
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

        static void DressKitchenSurfaces(Transform shell)
        {
            var wall = EnsureKitchenWallMat();
            var left = shell.Find("Wall_Left");
            var leftR = left != null ? left.GetComponent<Renderer>() : null;
            if (leftR != null && wall != null) leftR.sharedMaterial = wall;

            var floor = shell.Find("Floor_Kitchen_Side_V4b");
            GameObject go;
            if (floor != null) go = floor.gameObject;
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Floor_Kitchen_Side_V4b";
                go.transform.SetParent(shell, true);
            }
            float z0 = -7.90f;
            float cx = (XMin + SplitX) * 0.5f;
            float cz = (z0 + ZMax) * 0.5f;
            go.SetActive(true);
            go.transform.SetPositionAndRotation(new Vector3(cx, 0.056f, cz), Quaternion.identity);
            go.transform.localScale = new Vector3(SplitX - XMin, 0.012f, ZMax - z0);
            var mat = EnsureKitchenFloorMat();
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            var backTile = shell.Find("Wall_Back_KitchenTiles_V4b");
            GameObject backGo;
            if (backTile != null) backGo = backTile.gameObject;
            else
            {
                backGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                backGo.name = "Wall_Back_KitchenTiles_V4b";
                backGo.transform.SetParent(shell, true);
            }
            backGo.SetActive(true);
            backGo.transform.SetPositionAndRotation(new Vector3((XMin + SplitX) * 0.5f, 1.50f, ZMax - 0.02f), Quaternion.identity);
            backGo.transform.localScale = new Vector3(SplitX - XMin, 3.00f, 0.04f);
            var br = backGo.GetComponent<Renderer>();
            if (br != null && wall != null) br.sharedMaterial = wall;
        }

        static void LiftFloorStandingEquipment(StringBuilder log)
        {
            string[] names =
            {
                "NoodleBoiler_AxisCorrected_TEST", "ChickenBrothMachine", "RiceNoodle_Workstation",
                "Fridge_ReachIn", "Sink_Double", "Shelf_Steel", "PrepTable", "Fryer_VisualKit", "RiceNoodle_Workstation",
                "InductionCabinet_Visual", "Hood"
            };
            foreach (var n in names)
            {
                var go = FindActiveRoot(n);
                if (go == null) continue;
                var b = ActiveBounds(go);
                if (b.size.sqrMagnitude < 0.0001f) continue;
                if (b.min.y < 0.045f)
                {
                    float dy = 0.05f - b.min.y;
                    go.transform.position += new Vector3(0f, dy, 0f);
                    log.AppendLine("lifted " + n + " onto raised floor");
                }
            }

            var pot = FindActiveRoot("BrothPot_Station");
            var cabinet = FindActiveRoot("InductionCabinet_Visual");
            if (pot != null && cabinet != null)
            {
                var cb = ActiveBounds(cabinet);
                pot.transform.position = new Vector3(pot.transform.position.x, cb.max.y + 0.02f, pot.transform.position.z);
                // Accessories keep the pre-move offsets from the pot pivot. Re-seat them so a later
                // pot lift cannot leave seasoning, ladle, toppings or meat under the floor.
                SeatBrothAccessory("SeasoningPacks", pot.transform.position, new Vector3(-0.335262f, -0.910001f, -0.284719f));
                SeatBrothAccessory("BrothLadle_Station", pot.transform.position, new Vector3(-0.235262f, -1.010001f, -1.284719f));
                SeatBrothAccessory("SharedToppingsStation", pot.transform.position, new Vector3(-0.385262f, -1.010001f, -0.634719f));
                SeatBrothAccessory("MeatChoices", pot.transform.position, new Vector3(-0.385262f, -1.010001f, -0.984719f));
                log.AppendLine("broth accessories reseated on pot " + pot.transform.position.ToString("F3"));
            }

            var prep = FindActiveRoot("PrepTable");
            var board = FindActiveRoot("CuttingBoard");
            if (prep != null && board != null)
            {
                var b = ActiveBounds(prep);
                var bp = board.transform.position;
                board.transform.position = new Vector3(bp.x, b.max.y + 0.01f, bp.z);
            }
        }

        static void SeatBrothAccessory(string name, Vector3 potPos, Vector3 offset)
        {
            var go = FindActiveRoot(name);
            if (go == null) return;
            go.transform.position = potPos + offset;
        }

        static Bounds ActiveBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(false);
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in rs)
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r.bounds.size.sqrMagnitude < 0.000001f) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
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
            mat.SetTexture("_BaseMap", null);
            mat.SetColor("_BaseColor", new Color(0.86f, 0.72f, 0.48f, 1f));
            mat.SetFloat("_Smoothness", 0.28f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureGlassMat()
        {
            const string path = "Assets/Art/Materials/Store/Environment/M_Store_Glass_V4c.mat";
            var mat = LoadMat(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) return LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_PartitionGlass_Clear_R2.mat");
                mat = new Material(shader);
                mat.name = "M_Store_Glass_V4c";
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", new Color(0.62f, 0.74f, 0.80f, 0.32f));
            mat.SetFloat("_Smoothness", 0.92f);
            mat.SetFloat("_Metallic", 0.05f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureFloorMat()
        {
            const string path = "Assets/Art/Materials/Store/Environment/M_Store_Floor_LightTiles_V4.mat";
            var mat = LoadMat(path);
            if (mat == null)
            {
                var source = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat");
                if (source == null) return null;
                mat = new Material(source);
                mat.name = "M_Store_Floor_LightTiles_V4";
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/Textures/Store/Environment/Floor_Tiles08/floor_tiles_08_Diffuse_2k.jpg");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(1.15f, 1.16f, 1.14f, 1f));
            mat.SetTextureScale("_BaseMap", new Vector2(4.6f, 9.4f));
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
            mat.SetColor("_BaseColor", new Color(0.38f, 0.40f, 0.42f, 1f));
            mat.SetTextureScale("_BaseMap", new Vector2(5.2f, 11.0f));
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
            mat.SetColor("_BaseColor", new Color(1.05f, 1.05f, 1.02f, 1f));
            mat.SetTextureScale("_BaseMap", new Vector2(8.0f, 4.0f));
            mat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void AlignBottom(GameObject go, float y)
        {
            if (go == null) return;
            var b = ActiveBounds(go);
            if (b.size.sqrMagnitude < 0.0001f) return;
            go.transform.position += new Vector3(0f, y - b.min.y, 0f);
        }

        static Material LoadMat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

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
