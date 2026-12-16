#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// Stage B: rebuild unique indoor shell (V03) around locked training equipment.
    /// Does NOT move protected roots. Does NOT run P4 polish. Expands the building only.
    /// </summary>
    public static class StoreSpatialRemasterV03Applier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string UniqueV03 = "StoreShell_Unique_V03";
        const string UniqueV02 = "StoreShell_Unique_V02";
        const string MatFolder = "Assets/Art/Materials/StoreShell_T48";
        const string SnapshotPath = "ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PreSpatialRemaster_20261214.json";

        // EST indoor envelope from Store_Layout_Remaster_Plan.md
        const float XMin = -1.80f, XMax = 4.20f;
        const float ZMin = -5.20f, ZMax = 2.00f;
        const float YFloor = 0f, YCeil = 3.05f;
        const float WallT = 0.12f;
        // Keep partition forward of locked equipment (union zMin≈-0.99)
        const float PartitionZ = -1.70f;
        const float CounterTopY = 1.05f;
        const float GlassTopY = 2.35f;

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

        [MenuItem("RestaurantVirtualTraining/Store/Spatial Remaster V03 (Expand Shell Only)")]
        public static void ApplyFromMenu()
        {
            var msg = Apply();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("Spatial V03", msg, "OK");
        }

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("Spatial Remaster V03");

            var before = CaptureProtected();
            report.AppendLine("protected count=" + before.Count);

            var storeRoot = GameObject.Find("StoreRestore_Root") ?? new GameObject("StoreRestore_Root");
            var shellT48 = GameObject.Find("StoreShell_T48");
            if (shellT48 == null)
            {
                shellT48 = new GameObject("StoreShell_T48");
                shellT48.transform.SetParent(storeRoot.transform, false);
            }

            // Hide old unique shell (do not delete — safer for undo/diff)
            var v02 = FindByName(UniqueV02);
            if (v02 != null)
            {
                v02.SetActive(false);
                report.AppendLine("V02 hidden");
            }

            var oldV03 = shellT48.transform.Find(UniqueV03);
            if (oldV03 != null) Object.DestroyImmediate(oldV03.gameObject);

            var unique = new GameObject(UniqueV03);
            unique.transform.SetParent(shellT48.transform, false);

            var floorMat = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat");
            var ceilingMat = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Ceiling_Interior.mat");
            var wallWhite = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WhiteTiles.mat");
            var wallWood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            var metal = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");
            var counterWood = LoadMat($"{MatFolder}/Mat_CounterWoodFace.mat") ?? wallWood;
            var counterSteel = LoadMat($"{MatFolder}/Mat_CounterSteelTone.mat") ?? metal;
            var glass = LoadMat($"{MatFolder}/Mat_DoorGlass.mat");
            var frameMat = LoadMat($"{MatFolder}/Mat_DoorFrame.mat") ?? metal;

            float width = XMax - XMin;
            float depth = ZMax - ZMin;
            float cx = (XMin + XMax) * 0.5f;
            float cz = (ZMin + ZMax) * 0.5f;
            report.AppendLine($"envelope X[{XMin},{XMax}] Z[{ZMin},{ZMax}] W={width:F2} D={depth:F2} (D>W={depth > width})");

            var envelope = new GameObject("Envelope");
            envelope.transform.SetParent(unique.transform, false);

            CreateBox(envelope.transform, "Floor_Unique", new Vector3(cx, YFloor - 0.05f, cz),
                new Vector3(width, 0.10f, depth), floorMat, true);
            CreateBox(envelope.transform, "Ceiling_Unique", new Vector3(cx, YCeil + 0.05f, cz),
                new Vector3(width, 0.10f, depth), ceilingMat, false);

            CreateBox(envelope.transform, "Wall_Left", new Vector3(XMin, 1.50f, cz),
                new Vector3(WallT, 3.00f, depth), wallWhite, true);
            CreateBox(envelope.transform, "Wall_Right", new Vector3(XMax, 1.50f, cz),
                new Vector3(WallT, 3.00f, depth), wallWood, true);
            CreateBox(envelope.transform, "Wall_Back", new Vector3(cx, 1.50f, ZMax),
                new Vector3(width, 3.00f, WallT), wallWhite, true);

            // Front wall with door opening (center)
            float doorW = 1.20f;
            float doorX0 = cx - doorW * 0.5f;
            float doorX1 = cx + doorW * 0.5f;
            float leftSpan = doorX0 - XMin;
            float rightSpan = XMax - doorX1;
            if (leftSpan > 0.2f)
                CreateBox(envelope.transform, "Wall_Front_L",
                    new Vector3(XMin + leftSpan * 0.5f, 1.50f, ZMin),
                    new Vector3(leftSpan, 3.00f, WallT), wallWhite, true);
            if (rightSpan > 0.2f)
                CreateBox(envelope.transform, "Wall_Front_R",
                    new Vector3(doorX1 + rightSpan * 0.5f, 1.50f, ZMin),
                    new Vector3(rightSpan, 3.00f, WallT), wallWhite, true);
            // lintel above door
            CreateBox(envelope.transform, "Wall_Front_Lintel",
                new Vector3(cx, 2.55f, ZMin),
                new Vector3(doorW, 1.00f, WallT), wallWhite, true);

            // Door leaves (visual, thin)
            CreateBox(envelope.transform, "DoorLeaf_L",
                new Vector3(cx - doorW * 0.25f, 1.05f, ZMin - 0.02f),
                new Vector3(doorW * 0.48f, 2.10f, 0.04f), glass ?? wallWhite, false);
            CreateBox(envelope.transform, "DoorLeaf_R",
                new Vector3(cx + doorW * 0.25f, 1.05f, ZMin - 0.02f),
                new Vector3(doorW * 0.48f, 2.10f, 0.04f), glass ?? wallWhite, false);
            CreateBox(envelope.transform, "DoorFrame",
                new Vector3(cx, 1.10f, ZMin - 0.01f),
                new Vector3(doorW + 0.16f, 2.30f, 0.06f), frameMat, false);

            report.AppendLine(BuildOpenKitchenPartition(unique.transform, counterWood, counterSteel, glass, frameMat, metal));
            report.AppendLine(BuildFOHBanquetteAndTables(unique.transform, wallWood, counterWood));
            report.AppendLine(DisableKitchenEnvironmentColliders());
            report.AppendLine(RelocateUnlockedInductionIfOutside());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved; protected equipment untouched by design");
            return report.ToString();
        }

        static string BuildOpenKitchenPartition(Transform parent, Material wood, Material steel, Material glass, Material frame, Material metal)
        {
            var part = new GameObject("OpenKitchen_Partition");
            part.transform.SetParent(parent, false);

            // Passage opening ~ x 0.40..1.20 — solid lower counter ONLY on left (service).
            // Right side: glass+frame only so we do NOT carve through locked BOH equipment.
            float passX0 = 0.40f, passX1 = 1.20f;
            float leftW = passX0 - XMin;
            float counterDepth = 0.42f;
            CreateBox(part.transform, "Counter_Solid_L",
                new Vector3(XMin + leftW * 0.5f, CounterTopY * 0.5f, PartitionZ),
                new Vector3(leftW, CounterTopY, counterDepth), wood, true);
            CreateBox(part.transform, "Counter_Top_L",
                new Vector3(XMin + leftW * 0.5f, CounterTopY + 0.02f, PartitionZ),
                new Vector3(leftW, 0.04f, counterDepth + 0.04f), steel, false);

            // Short stub counter just right of passage (stops before BrothPot ~x1.27)
            float stubX1 = 1.55f;
            float stubW = stubX1 - passX1;
            if (stubW > 0.15f)
            {
                CreateBox(part.transform, "Counter_Solid_StubR",
                    new Vector3(passX1 + stubW * 0.5f, CounterTopY * 0.5f, PartitionZ),
                    new Vector3(stubW, CounterTopY, counterDepth), wood, true);
                CreateBox(part.transform, "Counter_Top_StubR",
                    new Vector3(passX1 + stubW * 0.5f, CounterTopY + 0.02f, PartitionZ),
                    new Vector3(stubW, 0.04f, counterDepth + 0.04f), steel, false);
            }

            float glassH = GlassTopY - CounterTopY;
            float glassT = 0.025f;
            CreateBox(part.transform, "Glass_Upper_L",
                new Vector3(XMin + leftW * 0.5f, CounterTopY + glassH * 0.5f, PartitionZ),
                new Vector3(Mathf.Max(0.1f, leftW - 0.08f), glassH - 0.06f, glassT), glass ?? steel, false);

            // Continuous upper glass looking into BOH equipment (no lower solid through machines)
            float glassRightW = XMax - passX1;
            CreateBox(part.transform, "Glass_Upper_R",
                new Vector3(passX1 + glassRightW * 0.5f, CounterTopY + glassH * 0.5f, PartitionZ),
                new Vector3(Mathf.Max(0.1f, glassRightW - 0.08f), glassH - 0.06f, glassT), glass ?? steel, false);

            CreateBox(part.transform, "GlassFrame_L_Outer",
                new Vector3(XMin + 0.04f, CounterTopY + glassH * 0.5f, PartitionZ),
                new Vector3(0.05f, glassH, 0.05f), frame, false);
            CreateBox(part.transform, "GlassFrame_Pass_L",
                new Vector3(passX0 - 0.03f, CounterTopY + glassH * 0.5f, PartitionZ),
                new Vector3(0.05f, glassH, 0.05f), frame, false);
            CreateBox(part.transform, "GlassFrame_Pass_R",
                new Vector3(passX1 + 0.03f, CounterTopY + glassH * 0.5f, PartitionZ),
                new Vector3(0.05f, glassH, 0.05f), frame, false);
            CreateBox(part.transform, "GlassFrame_R_Outer",
                new Vector3(XMax - 0.04f, CounterTopY + glassH * 0.5f, PartitionZ),
                new Vector3(0.05f, glassH, 0.05f), frame, false);
            CreateBox(part.transform, "GlassFrame_Header",
                new Vector3((XMin + XMax) * 0.5f, GlassTopY, PartitionZ),
                new Vector3(XMax - XMin, 0.08f, 0.06f), frame, false);
            CreateBox(part.transform, "GlassMullion_R",
                new Vector3(passX1 + glassRightW * 0.33f, CounterTopY + glassH * 0.5f, PartitionZ),
                new Vector3(0.04f, glassH - 0.08f, 0.04f), metal, false);
            // Low kick rail only (no full counter) under right glass — keeps open-kitchen look
            CreateBox(part.transform, "KickRail_R",
                new Vector3(passX1 + glassRightW * 0.5f, 0.08f, PartitionZ),
                new Vector3(glassRightW - 0.1f, 0.16f, 0.08f), metal, false);

            return "partition: L-solid+stub / R-glass-only @ z=" + PartitionZ;
        }

        static string BuildFOHBanquetteAndTables(Transform parent, Material wood, Material top)
        {
            var foh = new GameObject("FOH_Dining");
            foh.transform.SetParent(parent, false);

            // Continuous banquette along right wall (inside)
            float banX = XMax - 0.35f;
            float banZ0 = -4.40f;
            float banZ1 = -1.95f; // stop short of partition at PartitionZ
            float banLen = banZ1 - banZ0;
            CreateBox(foh.transform, "Banquette_Seat",
                new Vector3(banX, 0.22f, (banZ0 + banZ1) * 0.5f),
                new Vector3(0.48f, 0.44f, banLen), wood, true);
            CreateBox(foh.transform, "Banquette_Back",
                new Vector3(XMax - 0.14f, 0.70f, (banZ0 + banZ1) * 0.5f),
                new Vector3(0.10f, 0.90f, banLen), wood, false);

            // Tables in a line (not centered pile): 2 dual + 2 single along aisle side of banquette
            float tableX = banX - 0.70f;
            float[] tableZs = { -4.10f, -3.35f, -2.60f, -1.85f };
            for (int i = 0; i < tableZs.Length; i++)
            {
                bool dual = i % 2 == 0;
                float tw = dual ? 0.85f : 0.65f;
                CreateBox(foh.transform, $"Table_{i + 1}",
                    new Vector3(tableX, 0.75f, tableZs[i]),
                    new Vector3(tw, 0.05f, 0.65f), top, true);
                CreateBox(foh.transform, $"TableLeg_{i + 1}",
                    new Vector3(tableX, 0.37f, tableZs[i]),
                    new Vector3(0.08f, 0.74f, 0.08f), wood, false);
                // stool opposite banquette (aisle side)
                CreateBox(foh.transform, $"Stool_{i + 1}",
                    new Vector3(tableX - 0.55f, 0.23f, tableZs[i]),
                    new Vector3(0.36f, 0.46f, 0.36f), wood, true);
            }

            return "FOH: banquette + 4 tables along right wall";
        }

        static string DisableKitchenEnvironmentColliders()
        {
            var ke = FindByName("KitchenEnvironment");
            if (ke == null) return "KE: missing";
            int n = 0;
            foreach (var c in ke.GetComponentsInChildren<Collider>(true))
            {
                if (c.enabled)
                {
                    c.enabled = false;
                    n++;
                }
            }
            // Keep renderers off (P0 contract visual hide)
            foreach (var r in ke.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
            return "KE: colliders disabled x" + n + " (unique shell is sole indoor)";
        }

        static string RelocateUnlockedInductionIfOutside()
        {
            // Not in protected list — may sit outside new left wall
            var go = FindByName("BOH_S2_InductionCabinet");
            if (go == null) return "induction: none";
            var t = go.transform;
            // If center is left of indoor, park against back-right storage (unlocked furniture)
            if (t.position.x < XMin + 0.3f)
            {
                t.position = new Vector3(3.55f, 0f, 1.35f);
                t.rotation = Quaternion.Euler(0f, -90f, 0f);
                return "induction: relocated to back-right storage (unlocked)";
            }
            return "induction: already inside";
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
                if (kv.Value != a)
                {
                    fail++;
                    sb.Append(kv.Key).Append(" CHANGED; ");
                }
            }
            if (fail == 0) sb.Append("ALL_UNCHANGED_OK");
            else sb.Append("FAIL_COUNT=").Append(fail);
            // Also write verification sidecar
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostV03_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }

        static GameObject FindByName(string n)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == n) return t.gameObject;
            return null;
        }

        static Material LoadMat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

        static void CreateBox(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool withCollider)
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
        }
    }
}
#endif
