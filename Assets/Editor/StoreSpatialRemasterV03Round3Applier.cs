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
    /// Stage B round 3 (final): remaining Game View fails without moving locked equipment.
    /// </summary>
    public static class StoreSpatialRemasterV03Round3Applier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string MatFolder = "Assets/Art/Materials/StoreShell_T48";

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

        [MenuItem("RestaurantVirtualTraining/Store/Spatial Remaster V03 Round3 Final Visual Fixes")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("Spatial V03 Round3");
            var before = CaptureProtected();

            report.AppendLine(RebuildWoodAsPlankStrips());
            report.AppendLine(RebuildCounterWithRecessedPanels());
            report.AppendLine(ThickenTableTops());
            report.AppendLine(ImproveOutdoorReadable());
            report.AppendLine(EnsureGlassRenderersOff());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string RebuildWoodAsPlankStrips()
        {
            // Cube UV + photo wood still reads as giant bars. Replace Wall_Right visible face with
            // horizontal plank strips (unique solid mats) so Game View shows many thin boards.
            var wall = FindUnderV03("Wall_Right");
            if (wall == null) return "wood: Wall_Right missing";

            var old = wall.transform.Find("PlankStrips_R3");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // Keep structural wall but mute its map to a mid wood tone
            var mute = EnsureMat(MatFolder + "/Mat_Wall_WoodMute_R3.mat", Hex("7A5A40"), 0f, 0.35f, false);
            var wr = wall.GetComponent<Renderer>();
            if (wr != null) wr.sharedMaterial = mute;

            var root = new GameObject("PlankStrips_R3");
            root.transform.SetParent(wall.transform, false);

            var light = EnsureMat(MatFolder + "/Mat_PlankLight_R3.mat", Hex("A67C52"), 0f, 0.4f, false);
            var dark = EnsureMat(MatFolder + "/Mat_PlankDark_R3.mat", Hex("6B4A30"), 0f, 0.4f, false);

            // Wall inner face at x≈4.14 (center 4.20, half-thick 0.06). Strips along Z depth, stacked in Y.
            // Wall_Right uses unit-cube mesh * lossyScale — local Y/Z ∈ [-0.5,0.5].
            int n = 0;
            const int rows = 16;
            for (int i = 0; i < rows; i++)
            {
                float y = -0.5f + (i + 0.5f) / rows;
                var mat = (i % 2 == 0) ? light : dark;
                CreateLocalBox(root.transform, "Plank_" + i,
                    new Vector3(-0.52f, y, 0f),
                    new Vector3(0.15f, 0.9f / rows, 0.98f),
                    mat);
                n++;
            }

            // Banquette back also get strip cue (fewer)
            var back = FindUnderV03("Banquette_Back");
            if (back != null)
            {
                var br = back.GetComponent<Renderer>();
                if (br != null) br.sharedMaterial = dark;
            }
            return "wood: plank strips x" + n + " on Wall_Right";
        }

        static string RebuildCounterWithRecessedPanels()
        {
            var part = FindUnderV03("OpenKitchen_Partition");
            if (part == null) return "counter: missing";

            var kill = new List<GameObject>();
            foreach (Transform c in part.transform)
            {
                var n = c.name;
                if (n.StartsWith("Counter_", System.StringComparison.Ordinal) || n.StartsWith("KickRail_", System.StringComparison.Ordinal))
                    kill.Add(c.gameObject);
            }
            foreach (var go in kill) Object.DestroyImmediate(go);

            var body = EnsureMat(MatFolder + "/Mat_CounterBody_R3.mat", Hex("5C4030"), 0f, 0.35f, false);
            var inset = EnsureMat(MatFolder + "/Mat_CounterInset_R3.mat", Hex("3E2A20"), 0f, 0.3f, false);
            var steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/StoreShell_T48/Mat_CounterSteelTone.mat")
                        ?? EnsureMat(MatFolder + "/Mat_CounterTop_R3.mat", Hex("C0C4C8"), 0.5f, 0.65f, false);

            float z = -1.70f;
            // Main carcass with real depth
            CreateBox(part.transform, "Counter_Solid_L_R3", new Vector3(-0.70f, 0.52f, z), new Vector3(2.20f, 1.04f, 0.55f), body, true);
            CreateBox(part.transform, "Counter_Top_L_R3", new Vector3(-0.70f, 1.07f, z), new Vector3(2.28f, 0.07f, 0.60f), steel, false);
            // Recessed door panels (visibly inset toward FOH = -Z)
            CreateBox(part.transform, "Counter_Inset_L1", new Vector3(-1.35f, 0.55f, z - 0.29f), new Vector3(0.70f, 0.78f, 0.04f), inset, false);
            CreateBox(part.transform, "Counter_Inset_L2", new Vector3(-0.50f, 0.55f, z - 0.29f), new Vector3(0.70f, 0.78f, 0.04f), inset, false);
            CreateBox(part.transform, "Counter_Inset_L3", new Vector3(0.20f, 0.55f, z - 0.29f), new Vector3(0.55f, 0.78f, 0.04f), inset, false);
            // Divider beads
            CreateBox(part.transform, "Counter_Bead_1", new Vector3(-0.95f, 0.55f, z - 0.30f), new Vector3(0.03f, 0.82f, 0.05f), body, false);
            CreateBox(part.transform, "Counter_Bead_2", new Vector3(-0.10f, 0.55f, z - 0.30f), new Vector3(0.03f, 0.82f, 0.05f), body, false);
            CreateBox(part.transform, "Counter_Toe_L_R3", new Vector3(-0.70f, 0.06f, z - 0.20f), new Vector3(2.16f, 0.12f, 0.10f), steel, false);

            CreateBox(part.transform, "Counter_Solid_StubR_R3", new Vector3(1.38f, 0.52f, z), new Vector3(0.38f, 1.04f, 0.55f), body, true);
            CreateBox(part.transform, "Counter_Top_StubR_R3", new Vector3(1.38f, 1.07f, z), new Vector3(0.42f, 0.07f, 0.60f), steel, false);
            CreateBox(part.transform, "Counter_Inset_StubR", new Vector3(1.38f, 0.55f, z - 0.29f), new Vector3(0.28f, 0.78f, 0.04f), inset, false);
            CreateBox(part.transform, "KickRail_R_R3", new Vector3(2.70f, 0.08f, z), new Vector3(2.90f, 0.16f, 0.12f), steel, false);

            return "counter: recessed panels + depth R3";
        }

        static string ThickenTableTops()
        {
            var wood = EnsureMat(MatFolder + "/Mat_TableTop_Wood_R3.mat", Hex("B08960"), 0.04f, 0.5f, true,
                mapPath: "Assets/Art/Textures/Store/Environment/Wall_WoodPlank/wood_plank_wall_diff_2k.jpg",
                tiling: new Vector2(3f, 3f));
            int n = 0;
            for (int i = 1; i <= 4; i++)
            {
                var table = FindUnderV03("Table_" + i);
                if (table == null) continue;
                var s = table.transform.localScale;
                // Keep XY footprint; thicken Y so not a paper plate
                table.transform.localScale = new Vector3(s.x, Mathf.Max(s.y, 0.08f), s.z);
                var r = table.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = wood;
                n++;
            }
            return "tables thickened x" + n;
        }

        static string ImproveOutdoorReadable()
        {
            var v03 = FindByName("StoreShell_Unique_V03");
            if (v03 == null) return "outdoor: no V03";
            var old = v03.transform.Find("Outdoor_Simple_R2");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("Outdoor_Simple_R2");
            root.transform.SetParent(v03.transform, false);

            var sky = EnsureUnlit(MatFolder + "/Mat_OutdoorSky_Flat_R3.mat", Hex("7EB0E0"));
            var ground = EnsureUnlit(MatFolder + "/Mat_OutdoorGround_Flat_R3.mat", Hex("4A4E52"));
            var facade = EnsureUnlit(MatFolder + "/Mat_OutdoorFacade_Flat_R3.mat", Hex("9AA0A6"));
            var accent = EnsureUnlit(MatFolder + "/Mat_OutdoorAccent_R3.mat", Hex("C45A3A"));

            CreateBox(root.transform, "OutdoorGround", new Vector3(1.2f, -0.02f, -6.6f), new Vector3(9f, 0.06f, 4.0f), ground, true);
            CreateBox(root.transform, "OutdoorSkyPlate", new Vector3(1.2f, 2.6f, -8.0f), new Vector3(12f, 6.0f, 0.08f), sky, false);
            CreateBox(root.transform, "OutdoorSideL", new Vector3(-2.8f, 1.7f, -6.6f), new Vector3(0.12f, 3.4f, 3.2f), facade, false);
            CreateBox(root.transform, "OutdoorSideR", new Vector3(5.2f, 1.7f, -6.6f), new Vector3(0.12f, 3.4f, 3.2f), facade, false);
            CreateBox(root.transform, "OutdoorCanopy", new Vector3(1.2f, 2.50f, -5.55f), new Vector3(2.4f, 0.08f, 1.1f), facade, false);
            CreateBox(root.transform, "OutdoorCanopyTrim", new Vector3(1.2f, 2.42f, -5.55f), new Vector3(2.5f, 0.04f, 0.08f), accent, false);
            // Far simple building block so outdoor is not empty void
            CreateBox(root.transform, "OutdoorFarBlock", new Vector3(1.2f, 1.4f, -7.7f), new Vector3(3.5f, 2.6f, 0.4f), facade, false);

            return "outdoor: readable unlit volumes R3";
        }

        static string EnsureGlassRenderersOff()
        {
            int n = 0;
            foreach (var name in new[] { "Glass_Upper_L", "Glass_Upper_R", "DoorLeaf_L", "DoorLeaf_R" })
            {
                var go = FindUnderV03(name);
                if (go == null) continue;
                var r = go.GetComponent<Renderer>();
                if (r != null && r.enabled) { r.enabled = false; n++; }
            }
            return "glass renderers off x" + n;
        }

        static Material EnsureUnlit(string path, Color color)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(unlit != null ? unlit : Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (unlit != null) mat.shader = unlit;
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureMat(string path, Color color, float metallic, float smooth, bool withMap, string mapPath = null, Vector2? tiling = null)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(lit != null ? lit : Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (lit != null) mat.shader = lit;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smooth);
            if (withMap && !string.IsNullOrEmpty(mapPath))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(mapPath);
                if (tex != null && mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
                }
            }
            else if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out var c);
            return c;
        }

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

        static void CreateLocalBox(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        static GameObject FindByName(string n)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == n) return t.gameObject;
            return null;
        }

        static GameObject FindUnderV03(string name)
        {
            var v03 = FindByName("StoreShell_Unique_V03");
            if (v03 == null) return null;
            foreach (var t in v03.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.gameObject;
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
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostV03R3_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
