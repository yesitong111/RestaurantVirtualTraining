#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// 见青 ye5：上层墙/窗/檐口（有厚度）；厚街（人行道+路牙+车行道）；对面至少三家不同门面。
    /// 店内不重铺。设备 Transform/Collider/父子/FSM 不动。
    /// </summary>
    public static class StoreYe5BuildingStreetApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string FbxPath = "Assets/Art/Models/Store/Ye5_Building/Ye5_Building_Street.fbx";
        const string TexPave = "Assets/Art/Textures/Store/Ye4/Tex_SidewalkTiles.png";
        const string TexAsphalt = "Assets/Art/Textures/Store/Ye4/Tex_Asphalt.png";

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

        [MenuItem("RestaurantVirtualTraining/Store/Ye5 Building Street Apply")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("Ye5BuildingStreet");
            var before = CaptureProtected();

            report.AppendLine(StripYe4FlatStreet());
            report.AppendLine(FixSky());
            report.AppendLine(PlaceBlenderOwnBuilding());
            report.AppendLine(BuildThickStreet());
            report.AppendLine(AssignMats());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string StripYe4FlatStreet()
        {
            int n = 0;
            var kill = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                var name = t.name;
                if (name == "Ye4_StreetContext" || name == "Ye4_Outdoor" || name == "Ye5_Building"
                    || name == "Ye5_StreetContext" || name == "Ye3_StreetContext")
                    kill.Add(t.gameObject);
                else if (name.StartsWith("Opp_") && t.parent != null
                         && (t.parent.name == "Ye4_StreetContext" || t.parent.name.StartsWith("Opp_")))
                    kill.Add(t.gameObject);
                else if (name.StartsWith("OppBay_") || name == "Horizon_Wall" || name == "Horizon_Wall2"
                         || name == "Ground_Cover" || name == "Ground_Cover2")
                    kill.Add(t.gameObject);
            }
            foreach (var g in kill)
            {
                if (g != null) { Object.DestroyImmediate(g); n++; }
            }
            return "strip ye4 flat street x" + n;
        }

        static string FixSky()
        {
            var sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty("_GroundColor"))
                sky.SetColor("_GroundColor", new Color(0.28f, 0.29f, 0.30f));
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.70f, 0.74f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.54f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.31f, 0.32f);
            return "sky: grey ground";
        }

        static string PlaceBlenderOwnBuilding()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "own: no V04";

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (prefab == null) return "own: MISS fbx " + FbxPath;

            var root = new GameObject("Ye5_Building");
            root.transform.SetParent(v04.transform, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(root.transform, false);
            inst.name = "Ye5_Building_Street";

            float doorCx = 1.20f;
            float wallZ = -6.80f;
            // Blender -Y street → rotate 180 so outdoor = -Z
            root.transform.position = new Vector3(doorCx, 0f, wallZ);
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            root.transform.localScale = Vector3.one;

            foreach (var col in root.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            // Hide FBX street (axis unreliable); keep OwnBuilding upper mass
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var n = t.name;
                if (n == "Ye5_Street" || n.StartsWith("Street_") || n.StartsWith("Opp_")
                    || n.StartsWith("Far_") || n.StartsWith("Near_Neighbor")
                    || n.StartsWith("Street_Center"))
                    t.gameObject.SetActive(false);
            }

            // Also build Unity-axis upper mass as guarantee (thick) if FBX own hidden wrongly
            reportOwnFallback(root, doorCx, wallZ);

            return "own: Blender Ye5 upper + Unity fallback mass";
        }

        static void reportOwnFallback(GameObject fbxRoot, float doorCx, float wallZ)
        {
            // Ensure visible thick upper facade in Unity -Z / +Y world
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return;
            var old = FindByName("Ye5_OwnUpper_Unity");
            if (old != null) Object.DestroyImmediate(old);

            var conc = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Concrete.mat",
                new Color(0.62f, 0.63f, 0.64f), 0.05f, 0.55f);
            var panel = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_PanelGrey.mat",
                new Color(0.52f, 0.54f, 0.55f), 0.15f, 0.4f);
            var alum = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Aluminum.mat",
                new Color(0.74f, 0.76f, 0.78f), 0.85f, 0.32f);
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");
            var soffit = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Soffit.mat",
                new Color(0.58f, 0.59f, 0.60f), 0.12f, 0.42f);
            var white = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_White.mat",
                new Color(0.90f, 0.91f, 0.92f), 0.05f, 0.4f);

            var host = new GameObject("Ye5_OwnUpper_Unity");
            host.transform.SetParent(v04.transform, false);

            float fasciaTop = 3.05f;
            float upperH = 3.2f;
            float upperZ0 = fasciaTop + 0.22f;

            // Thick fascia backing (behind existing sign plate)
            Box(host.transform, "Own_FasciaMass", new Vector3(doorCx, 2.68f, wallZ + 0.15f),
                new Vector3(7.6f, 0.82f, 0.35f), panel);
            // Arcade soffit overhang toward outdoor (-Z)
            Box(host.transform, "Own_ArcadeSoffit", new Vector3(doorCx, fasciaTop + 0.12f, wallZ - 1.2f),
                new Vector3(8.2f, 0.22f, 2.4f), soffit);
            Box(host.transform, "Own_ArcadeEdge", new Vector3(doorCx, fasciaTop + 0.02f, wallZ - 2.35f),
                new Vector3(8.2f, 0.18f, 0.12f), alum);
            Box(host.transform, "Own_LedStrip", new Vector3(doorCx, fasciaTop - 0.02f, wallZ - 0.08f),
                new Vector3(7.4f, 0.03f, 0.04f), white);

            // Upper wall with thickness
            Box(host.transform, "Own_UpperWall", new Vector3(doorCx, upperZ0 + upperH * 0.5f, wallZ + 0.18f),
                new Vector3(8.6f, upperH, 0.45f), conc);
            if (glass != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = doorCx + (i - 1) * 2.1f;
                    Box(host.transform, "Own_UpperWinFrame_" + i,
                        new Vector3(x, upperZ0 + 1.35f, wallZ - 0.05f),
                        new Vector3(1.5f, 1.7f, 0.08f), alum);
                    Box(host.transform, "Own_UpperWinGlass_" + i,
                        new Vector3(x, upperZ0 + 1.35f, wallZ - 0.1f),
                        new Vector3(1.35f, 1.55f, 0.04f), glass);
                    Box(host.transform, "Own_UpperSill_" + i,
                        new Vector3(x, upperZ0 + 0.48f, wallZ - 0.12f),
                        new Vector3(1.55f, 0.08f, 0.18f), conc);
                }
            }

            // Cornice + parapet thickness
            Box(host.transform, "Own_Cornice", new Vector3(doorCx, upperZ0 + upperH + 0.12f, wallZ - 0.15f),
                new Vector3(9.0f, 0.28f, 0.55f), panel);
            Box(host.transform, "Own_Parapet", new Vector3(doorCx, upperZ0 + upperH + 0.45f, wallZ + 0.1f),
                new Vector3(8.8f, 0.55f, 0.4f), conc);

            // Side wings (building continues)
            Box(host.transform, "Own_Wing_L", new Vector3(doorCx - 5.5f, upperZ0 + upperH * 0.4f, wallZ + 1.0f),
                new Vector3(3.5f, upperH + 1.5f, 3.5f), conc);
            Box(host.transform, "Own_Wing_R", new Vector3(doorCx + 5.5f, upperZ0 + upperH * 0.4f, wallZ + 1.0f),
                new Vector3(3.5f, upperH + 1.5f, 3.5f), conc);
        }

        static string BuildThickStreet()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "street: no V04";

            var pave = Textured("Assets/Art/Materials/Store/YeVeto/M_Ye5_Pave.mat", TexPave,
                new Color(0.70f, 0.70f, 0.68f), 0f, 0.55f);
            var asphalt = Textured("Assets/Art/Materials/Store/YeVeto/M_Ye5_Asphalt.mat", TexAsphalt,
                new Color(0.18f, 0.19f, 0.20f), 0f, 0.72f);
            var curb = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Curb.mat",
                new Color(0.55f, 0.55f, 0.53f), 0f, 0.5f);
            var line = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_RoadLine.mat",
                new Color(0.85f, 0.82f, 0.55f), 0f, 0.45f);
            var white = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_White.mat",
                new Color(0.88f, 0.89f, 0.90f), 0.05f, 0.4f);
            var blue = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Blue.mat",
                new Color(0.12f, 0.38f, 0.72f), 0.1f, 0.35f);
            var brick = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Brick.mat",
                new Color(0.58f, 0.40f, 0.34f), 0f, 0.55f);
            var cream = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Cream.mat",
                new Color(0.82f, 0.78f, 0.70f), 0.05f, 0.45f);
            var wood = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Wood.mat",
                new Color(0.42f, 0.28f, 0.18f), 0f, 0.5f);
            var dark = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Dark.mat",
                new Color(0.22f, 0.23f, 0.25f), 0.2f, 0.4f);
            var green = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Green.mat",
                new Color(0.10f, 0.55f, 0.28f), 0.05f, 0.35f);
            var alum = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Aluminum.mat",
                new Color(0.74f, 0.76f, 0.78f), 0.85f, 0.32f);
            var conc = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Concrete.mat",
                new Color(0.62f, 0.63f, 0.64f), 0.05f, 0.55f);
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");

            float doorCx = 1.20f;
            float doorZ = -5.35f;
            var ctx = new GameObject("Ye5_StreetContext");
            ctx.transform.SetParent(v04.transform, false);

            // Thick sidewalk + curb + road + far sidewalk
            Box(ctx.transform, "Sidewalk_Near", new Vector3(doorCx, 0.07f, doorZ - 1.5f),
                new Vector3(22f, 0.14f, 3.4f), pave);
            Box(ctx.transform, "Curb_Near", new Vector3(doorCx, 0.12f, doorZ - 3.25f),
                new Vector3(22f, 0.18f, 0.22f), curb);
            Box(ctx.transform, "Road", new Vector3(doorCx, 0.0f, doorZ - 7.5f),
                new Vector3(18f, 0.16f, 8f), asphalt);
            for (int i = 0; i < 4; i++)
                Box(ctx.transform, "CenterLine_" + i,
                    new Vector3(doorCx, 0.09f, doorZ - 5.0f - i * 1.5f),
                    new Vector3(0.15f, 0.02f, 1.0f), line);
            Box(ctx.transform, "Curb_Far", new Vector3(doorCx, 0.12f, doorZ - 11.7f),
                new Vector3(24f, 0.18f, 0.22f), curb);
            Box(ctx.transform, "Sidewalk_Far", new Vector3(doorCx, 0.07f, doorZ - 13.2f),
                new Vector3(26f, 0.14f, 2.8f), pave);
            Box(ctx.transform, "GroundFill", new Vector3(doorCx, -0.08f, doorZ - 20f),
                new Vector3(90f, 0.2f, 50f), asphalt);

            float oppZ = doorZ - 14.5f;
            // Shop A: cafe — double glass door, wide window, awning, disc sign
            PlaceCafe(ctx.transform, "Opp_Cafe", doorCx - 5.5f, oppZ, white, blue, alum, glass, dark);
            // Shop B: bookstore — recessed wood door, grid windows, box sign, taller brick
            PlaceBookstore(ctx.transform, "Opp_Bookstore", doorCx + 0.2f, oppZ - 0.3f, brick, cream, wood, alum, glass, dark);
            // Shop C: clinic — single door, triple windows, bar sign, cream body
            PlaceClinic(ctx.transform, "Opp_Clinic", doorCx + 5.2f, oppZ + 0.2f, cream, dark, green, alum, glass);

            // Neighbors our side
            Box(ctx.transform, "Near_L_Mass", new Vector3(doorCx - 6.5f, 1.8f, doorZ + 0.3f),
                new Vector3(3.2f, 3.6f, 5.0f), white);
            Box(ctx.transform, "Near_L_Fascia", new Vector3(doorCx - 6.5f, 3.0f, doorZ - 2.0f),
                new Vector3(3.0f, 0.6f, 0.2f), blue);
            if (glass != null)
                Box(ctx.transform, "Near_L_Glass", new Vector3(doorCx - 6.5f, 1.35f, doorZ - 2.15f),
                    new Vector3(2.6f, 2.3f, 0.06f), glass);
            Box(ctx.transform, "Near_R_Mass", new Vector3(doorCx + 6.5f, 1.8f, doorZ + 0.3f),
                new Vector3(3.2f, 3.6f, 5.0f), cream);
            Box(ctx.transform, "Near_R_Fascia", new Vector3(doorCx + 6.5f, 3.0f, doorZ - 2.0f),
                new Vector3(3.0f, 0.6f, 0.2f), wood);

            // Far towers (varied)
            Box(ctx.transform, "Far_Tower_A", new Vector3(doorCx - 12f, 7f, doorZ - 22f),
                new Vector3(5f, 14f, 5f), dark);
            Box(ctx.transform, "Far_Tower_B", new Vector3(doorCx + 10f, 5.5f, doorZ - 24f),
                new Vector3(6f, 11f, 4f), white);
            Box(ctx.transform, "Far_Block_C", new Vector3(doorCx, 4f, doorZ - 26f),
                new Vector3(14f, 8f, 3f), conc);

            return "street: thick pave+curb+road + 3 distinct opp shops";
        }

        static void PlaceCafe(Transform parent, string name, float x, float z,
            Material body, Material blue, Material alum, Material glass, Material dark)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            float w = 4.2f, h = 3.8f, d = 2.2f;
            Box(root.transform, name + "_Body", new Vector3(x, h * 0.5f, z), new Vector3(w, h, d), body);
            Box(root.transform, name + "_SideL", new Vector3(x - w * 0.5f, h * 0.5f, z), new Vector3(0.12f, h, d), body);
            Box(root.transform, name + "_SideR", new Vector3(x + w * 0.5f, h * 0.5f, z), new Vector3(0.12f, h, d), body);
            Box(root.transform, name + "_Roof", new Vector3(x, h + 0.08f, z), new Vector3(w + 0.2f, 0.16f, d + 0.15f), dark);
            Box(root.transform, name + "_Fascia", new Vector3(x, h - 0.35f, z + d * 0.5f + 0.08f), new Vector3(w - 0.15f, 0.55f, 0.18f), blue);
            // disc sign
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = name + "_SignDisc";
            disc.transform.SetParent(root.transform, false);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.transform.position = new Vector3(x - w * 0.28f, h - 0.35f, z + d * 0.5f + 0.22f);
            disc.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(0.44f, 0.08f, 0.44f);
            disc.GetComponent<Renderer>().sharedMaterial = blue;
            Box(root.transform, name + "_SignText", new Vector3(x + 0.15f, h - 0.35f, z + d * 0.5f + 0.18f),
                new Vector3(w * 0.4f, 0.2f, 0.05f), EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_White.mat", Color.white, 0.05f, 0.4f));
            // double glass door
            Box(root.transform, name + "_DoorFrame", new Vector3(x, 1.15f, z + d * 0.5f + 0.08f), new Vector3(1.7f, 2.3f, 0.1f), alum);
            if (glass != null)
            {
                Box(root.transform, name + "_Door_L", new Vector3(x - 0.42f, 1.15f, z + d * 0.5f + 0.12f), new Vector3(0.72f, 2.2f, 0.06f), glass);
                Box(root.transform, name + "_Door_R", new Vector3(x + 0.42f, 1.15f, z + d * 0.5f + 0.12f), new Vector3(0.72f, 2.2f, 0.06f), glass);
                Box(root.transform, name + "_WinWide", new Vector3(x + w * 0.15f, 1.5f, z + d * 0.5f + 0.12f), new Vector3(w * 0.55f, 1.6f, 0.04f), glass);
            }
            Box(root.transform, name + "_WinMullion", new Vector3(x + w * 0.15f, 1.5f, z + d * 0.5f + 0.14f), new Vector3(0.05f, 1.55f, 0.05f), alum);
            // awning
            Box(root.transform, name + "_Awning", new Vector3(x, h - 0.85f, z + d * 0.5f + 0.7f), new Vector3(w * 0.85f, 0.08f, 1.1f), blue);
            Box(root.transform, name + "_AwningBrace_L", new Vector3(x - w * 0.35f, h - 1.0f, z + d * 0.5f + 0.35f), new Vector3(0.05f, 0.05f, 0.7f), alum);
            Box(root.transform, name + "_AwningBrace_R", new Vector3(x + w * 0.35f, h - 1.0f, z + d * 0.5f + 0.35f), new Vector3(0.05f, 0.05f, 0.7f), alum);
        }

        static void PlaceBookstore(Transform parent, string name, float x, float z,
            Material brick, Material cream, Material wood, Material alum, Material glass, Material dark)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            float w = 3.6f, h = 4.4f, d = 2.8f;
            Box(root.transform, name + "_Body", new Vector3(x, h * 0.5f, z), new Vector3(w, h, d), brick);
            Box(root.transform, name + "_SideL", new Vector3(x - w * 0.5f, h * 0.5f, z), new Vector3(0.14f, h, d), brick);
            Box(root.transform, name + "_SideR", new Vector3(x + w * 0.5f, h * 0.5f, z), new Vector3(0.14f, h, d), brick);
            Box(root.transform, name + "_Roof", new Vector3(x, h + 0.1f, z), new Vector3(w + 0.25f, 0.2f, d + 0.2f), dark);
            Box(root.transform, name + "_Fascia", new Vector3(x, h - 0.4f, z + d * 0.5f + 0.1f), new Vector3(w - 0.2f, 0.6f, 0.22f), cream);
            // box sign (protruding)
            Box(root.transform, name + "_SignBox", new Vector3(x - w * 0.15f, h - 0.3f, z + d * 0.5f + 0.28f),
                new Vector3(w * 0.4f, 0.4f, 0.25f), wood);
            // recessed door
            Box(root.transform, name + "_Recess", new Vector3(x + w * 0.2f, 1.1f, z + d * 0.25f),
                new Vector3(1.1f, 2.15f, d * 0.4f), dark);
            Box(root.transform, name + "_DoorLeaf", new Vector3(x + w * 0.2f, 1.1f, z + 0.15f),
                new Vector3(0.9f, 2.0f, 0.06f), wood);
            Box(root.transform, name + "_DoorHandle", new Vector3(x + w * 0.2f + 0.3f, 1.05f, z + 0.22f),
                new Vector3(0.04f, 0.35f, 0.04f), alum);
            // grid windows 2x2
            if (glass != null)
            {
                for (int c = 0; c < 2; c++)
                for (int r = 0; r < 2; r++)
                {
                    float wx = x + (c == 0 ? -0.35f : 0.35f) * w * 0.35f;
                    float wy = 0.9f + r * 1.0f;
                    Box(root.transform, name + "_Win_" + c + "_" + r,
                        new Vector3(wx, wy, z + d * 0.5f + 0.12f), new Vector3(w * 0.28f, 0.75f, 0.04f), glass);
                    Box(root.transform, name + "_WinFrame_" + c + "_" + r,
                        new Vector3(wx, wy, z + d * 0.5f + 0.1f), new Vector3(w * 0.3f, 0.82f, 0.06f), alum);
                }
            }
        }

        static void PlaceClinic(Transform parent, string name, float x, float z,
            Material cream, Material dark, Material green, Material alum, Material glass)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            float w = 3.9f, h = 3.4f, d = 1.9f;
            Box(root.transform, name + "_Body", new Vector3(x, h * 0.5f, z), new Vector3(w, h, d), cream);
            Box(root.transform, name + "_SideL", new Vector3(x - w * 0.5f, h * 0.5f, z), new Vector3(0.12f, h, d), cream);
            Box(root.transform, name + "_SideR", new Vector3(x + w * 0.5f, h * 0.5f, z), new Vector3(0.12f, h, d), cream);
            Box(root.transform, name + "_Roof", new Vector3(x, h + 0.08f, z), new Vector3(w + 0.2f, 0.14f, d + 0.12f), dark);
            Box(root.transform, name + "_Fascia", new Vector3(x, h - 0.32f, z + d * 0.5f + 0.08f), new Vector3(w - 0.12f, 0.5f, 0.16f), dark);
            // bar sign
            Box(root.transform, name + "_SignBar", new Vector3(x, h - 0.32f, z + d * 0.5f + 0.18f),
                new Vector3(w * 0.55f, 0.22f, 0.06f), green);
            // single door with frame
            float dx = x - w * 0.25f;
            Box(root.transform, name + "_DoorFrame", new Vector3(dx, 1.1f, z + d * 0.5f + 0.1f), new Vector3(0.95f, 2.15f, 0.1f), alum);
            Box(root.transform, name + "_DoorLeaf", new Vector3(dx, 1.1f, z + d * 0.5f + 0.14f), new Vector3(0.8f, 2.0f, 0.05f), dark);
            Box(root.transform, name + "_DoorHandle", new Vector3(dx + 0.28f, 1.05f, z + d * 0.5f + 0.2f), new Vector3(0.04f, 0.35f, 0.04f), alum);
            // triple windows
            if (glass != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    float ox = (i - 1) * w * 0.28f;
                    if (Mathf.Abs(ox + w * 0.25f) < 0.55f) continue; // skip over door
                    Box(root.transform, name + "_Win_" + i,
                        new Vector3(x + ox, 1.4f, z + d * 0.5f + 0.12f), new Vector3(w * 0.2f, 1.3f, 0.04f), glass);
                    Box(root.transform, name + "_WinFrame_" + i,
                        new Vector3(x + ox, 1.4f, z + d * 0.5f + 0.1f), new Vector3(w * 0.22f, 1.4f, 0.06f), alum);
                }
            }
            // small awning
            Box(root.transform, name + "_Awning", new Vector3(x, h - 0.8f, z + d * 0.5f + 0.55f),
                new Vector3(w * 0.7f, 0.06f, 0.85f), green);
        }

        static string AssignMats()
        {
            var root = FindByName("Ye5_Building");
            if (root == null) return "mats: no fbx root";
            var conc = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Concrete.mat",
                new Color(0.62f, 0.63f, 0.64f), 0.05f, 0.55f);
            var panel = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_PanelGrey.mat",
                new Color(0.52f, 0.54f, 0.55f), 0.15f, 0.4f);
            var alum = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Aluminum.mat",
                new Color(0.74f, 0.76f, 0.78f), 0.85f, 0.32f);
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");
            var soffit = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye5_Soffit.mat",
                new Color(0.58f, 0.59f, 0.60f), 0.12f, 0.42f);
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                var name = r.gameObject.name.ToLowerInvariant();
                Material m = null;
                if (name.Contains("glass") || name.Contains("win")) m = glass;
                else if (name.Contains("alum") || name.Contains("frame") || name.Contains("edge") || name.Contains("mullion")) m = alum;
                else if (name.Contains("soffit") || name.Contains("arcade")) m = soffit;
                else if (name.Contains("fascia") || name.Contains("cornice") || name.Contains("panel")) m = panel;
                else if (name.Contains("wall") || name.Contains("parapet") || name.Contains("wing") || name.Contains("sill") || name.Contains("conc")) m = conc;
                if (m != null) { r.sharedMaterial = m; n++; }
            }
            return "mats: fbx assigned x" + n;
        }

        static void Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static Material EnsureMat(string path, Color col, float metallic, float smooth)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Textured(string path, string texPath, Color fallback, float metallic, float smooth)
        {
            var m = EnsureMat(path, fallback, metallic, smooth);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material LoadMat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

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
                "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostYe5_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
