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
    /// Ye: replace cube FOH furniture with accepted StoreTable / Banquette / Stool prefabs.
    /// Shell only — locked equipment fingerprint must stay ALL_UNCHANGED_OK.
    /// </summary>
    public static class StoreShellPrefabFurnitureApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string TablePrefab = "Assets/Art/Models/Store/Furniture/StoreTable_SquarePedestal.prefab";
        const string StoolPrefab = "Assets/Art/Models/Store/Furniture/StoreStool_WoodCushion.prefab";
        const string BanquettePrefab = "Assets/Art/Models/Store/Furniture/StoreBanquette_WoodModule.prefab";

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

        [MenuItem("RestaurantVirtualTraining/Store/Shell Prefab Furniture Replace")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("ShellPrefabFurniture");
            var before = CaptureProtected();

            report.AppendLine(ReplaceFohWithPrefabs());
            report.AppendLine(FixGlassKeepBohReadable());
            report.AppendLine(FixOutdoorSimpleGeometry());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string ReplaceFohWithPrefabs()
        {
            var foh = FindUnderV03("FOH_Dining");
            if (foh == null) return "foh: missing FOH_Dining";

            // Destroy cube furniture shells — no more Cube tables/banquettes/stools
            var toDestroy = new List<GameObject>();
            foreach (Transform c in foh.transform)
            {
                var n = c.name;
                if (n == "Banquette_Shell" || n.StartsWith("TableShell_") ||
                    n.StartsWith("Table_") || n.StartsWith("Stool_") ||
                    n.StartsWith("FOH_Table_") || n.StartsWith("FOH_Stool_") ||
                    n.StartsWith("FOH_Banquette_"))
                    toDestroy.Add(c.gameObject);
            }
            // Also clear orphan cube parts under V03 with those names
            foreach (var n in new[] { "Banquette_Seat", "Banquette_Back", "Banquette_Shell" })
            {
                var o = FindUnderV03(n);
                if (o != null) toDestroy.Add(o);
            }
            foreach (var go in toDestroy)
            {
                if (go != null) Object.DestroyImmediate(go);
            }

            var banPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BanquettePrefab);
            var tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TablePrefab);
            var stoolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StoolPrefab);
            if (banPrefab == null || tablePrefab == null || stoolPrefab == null)
                return "foh: MISS_PREFAB table/banquette/stool";

            // Right wall at x≈4.20; keep clear of ChickenBrothMachine (z≈0)
            float wallX = 4.20f;
            float banquetteX = wallX - 0.22f; // module depth ~0.35 toward aisle after yaw
            float[] banZ = { -4.05f, -3.42f, -2.79f, -2.16f };
            int bCount = 0;
            for (int i = 0; i < banZ.Length; i++)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(banPrefab, foh.transform);
                inst.name = "FOH_Banquette_" + (i + 1);
                inst.transform.position = new Vector3(banquetteX, 0f, banZ[i]);
                // Face aisle (-X)
                inst.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                bCount++;
            }

            float tableX = banquetteX - 0.88f;
            float[] tableZ = { -3.75f, -3.10f, -2.45f };
            int tCount = 0;
            int sCount = 0;
            for (int i = 0; i < tableZ.Length; i++)
            {
                var table = (GameObject)PrefabUtility.InstantiatePrefab(tablePrefab, foh.transform);
                table.name = "FOH_Table_" + (i + 1);
                table.transform.position = new Vector3(tableX, 0f, tableZ[i]);
                table.transform.rotation = Quaternion.identity;
                tCount++;

                // One stool on aisle side per table (along wall, not piled center)
                var stool = (GameObject)PrefabUtility.InstantiatePrefab(stoolPrefab, foh.transform);
                stool.name = "FOH_Stool_" + (i + 1);
                stool.transform.position = new Vector3(tableX - 0.48f, 0f, tableZ[i]);
                stool.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                sCount++;
            }

            return $"foh: prefabs banquette={bCount} table={tCount} stool={sCount} (no cubes)";
        }

        static string FixGlassKeepBohReadable()
        {
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");
            if (glass != null)
            {
                glass.SetFloat("_Surface", 1f);
                glass.SetFloat("_Blend", 0f);
                if (glass.HasProperty("_BlendModePreserveSpecular")) glass.SetFloat("_BlendModePreserveSpecular", 0f);
                glass.SetOverrideTag("RenderType", "Transparent");
                glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                glass.SetInt("_ZWrite", 0);
                glass.SetInt("_Cull", (int)CullMode.Off);
                glass.renderQueue = (int)RenderQueue.Transparent;
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                glass.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                // Neutral clear sheet — not foggy blue block; still readable as glass
                glass.SetColor("_BaseColor", new Color(0.88f, 0.90f, 0.92f, 0.16f));
                glass.SetFloat("_Metallic", 0f);
                glass.SetFloat("_Smoothness", 0.55f);
                if (glass.HasProperty("_EnvironmentReflections")) glass.SetFloat("_EnvironmentReflections", 0.35f);
                if (glass.HasProperty("_SpecularHighlights")) glass.SetFloat("_SpecularHighlights", 0.5f);
                if (glass.HasProperty("_BaseMap")) glass.SetTexture("_BaseMap", null);
                glass.SetShaderPassEnabled("ShadowCaster", false);
                EditorUtility.SetDirty(glass);
            }

            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat");
            int panes = 0;
            foreach (var name in new[] { "Glass_Upper_L", "Glass_Upper_R" })
            {
                var go = FindUnderV03(name);
                if (go == null) continue;
                go.SetActive(true);
                var r = go.GetComponent<Renderer>();
                if (r != null)
                {
                    r.enabled = true;
                    if (glass != null) r.sharedMaterial = glass;
                }
                panes++;
            }

            void Frame(string n, Vector3 scale)
            {
                var go = FindUnderV03(n);
                if (go == null) return;
                go.SetActive(true);
                go.transform.localScale = scale;
                var r = go.GetComponent<Renderer>();
                if (r != null)
                {
                    r.enabled = true;
                    if (frame != null) r.sharedMaterial = frame;
                }
            }
            Frame("GlassFrame_L_Outer", new Vector3(0.045f, 1.32f, 0.07f));
            Frame("GlassFrame_Pass_L", new Vector3(0.045f, 1.32f, 0.07f));
            Frame("GlassFrame_Pass_R", new Vector3(0.045f, 1.32f, 0.07f));
            Frame("GlassFrame_R_Outer", new Vector3(0.045f, 1.32f, 0.07f));
            Frame("GlassFrame_Header", new Vector3(6.00f, 0.07f, 0.07f));
            Frame("GlassMullion_R", new Vector3(0.04f, 1.22f, 0.06f));

            var part = FindUnderV03("OpenKitchen_Partition");
            if (part != null)
            {
                foreach (var n in new[] { "GlassMidRail_Shell2", "GlassMidRailL_Shell2", "GlassMidRail_Prefab" })
                {
                    var old = part.transform.Find(n);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                }
                CreateBox(part.transform, "GlassMidRail_Prefab", new Vector3(2.70f, 1.55f, -1.70f), new Vector3(2.90f, 0.04f, 0.055f), frame, false);
                CreateBox(part.transform, "GlassMidRailL_Prefab", new Vector3(-0.70f, 1.55f, -1.70f), new Vector3(2.10f, 0.04f, 0.055f), frame, false);
            }

            foreach (var n in new[] { "DoorLeaf_L", "DoorLeaf_R" })
            {
                var leaf = FindUnderV03(n);
                if (leaf != null) leaf.SetActive(false);
            }

            return "glass: clear panes a=0.16 + frames (no fog blue) x" + panes;
        }

        static string FixOutdoorSimpleGeometry()
        {
            var v03 = FindByName("StoreShell_Unique_V03");
            if (v03 == null) return "outdoor: no V03";

            foreach (var n in new[] { "Outdoor_Shell_Ye", "Outdoor_Simple_R2", "Outdoor_PrefabShell" })
            {
                var o = v03.transform.Find(n);
                if (o != null) Object.DestroyImmediate(o.gameObject);
            }

            var root = new GameObject("Outdoor_PrefabShell");
            root.transform.SetParent(v03.transform, false);

            var sky = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_OutdoorSky_Flat_R3.mat");
            var asphalt = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_OutdoorGround_Flat_R3.mat");
            var cream = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterCreamTone.mat");
            var wood = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterWoodFace.mat");
            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat");
            var plaster = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_Ceiling_Flat_Indoor_R2.mat");

            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (sky != null)
            {
                if (unlit != null) sky.shader = unlit;
                sky.SetColor("_BaseColor", new Color(0.55f, 0.72f, 0.92f));
                sky.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(sky);
            }
            if (asphalt != null)
            {
                if (unlit != null) asphalt.shader = unlit;
                asphalt.SetColor("_BaseColor", new Color(0.32f, 0.33f, 0.35f));
                asphalt.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(asphalt);
            }
            if (cream != null)
            {
                cream.SetColor("_BaseColor", new Color(0.78f, 0.74f, 0.66f, 1f));
                if (cream.HasProperty("_BaseMap")) cream.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(cream);
            }
            if (plaster != null)
            {
                plaster.SetColor("_BaseColor", new Color(0.72f, 0.70f, 0.66f, 1f));
                if (plaster.HasProperty("_BaseMap")) plaster.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(plaster);
            }

            // Street + sidewalk: indoor checkerboard must stop at DoorThreshold z≈-5.21
            CreateBox(root.transform, "StreetAsphalt", new Vector3(1.2f, -0.04f, -7.4f), new Vector3(14f, 0.06f, 4.2f), asphalt, true);
            CreateBox(root.transform, "Sidewalk", new Vector3(1.2f, 0.01f, -5.85f), new Vector3(4.2f, 0.08f, 1.0f), cream, false);
            CreateBox(root.transform, "Curb", new Vector3(1.2f, -0.01f, -6.40f), new Vector3(4.2f, 0.10f, 0.12f), frame, false);

            // Big sky plane — visible blue, not blocked by a facade slab
            CreateBox(root.transform, "SkyPlane", new Vector3(1.2f, 4.5f, -11.5f), new Vector3(22f, 10f, 0.08f), sky, false);

            // Ordinary flanking walls (solid plaster), leaving a street gap so sky reads through
            CreateBox(root.transform, "OppBuilding_L", new Vector3(-3.2f, 2.0f, -9.0f), new Vector3(3.2f, 4.0f, 1.2f), plaster, false);
            CreateBox(root.transform, "OppBuilding_R", new Vector3(5.6f, 2.0f, -9.0f), new Vector3(3.2f, 4.0f, 1.2f), plaster, false);
            // Narrow far facade strip with door recess — not a full-screen tile plate
            CreateBox(root.transform, "OppFacadeStrip", new Vector3(1.2f, 1.6f, -9.4f), new Vector3(2.8f, 3.2f, 0.4f), plaster, false);
            CreateBox(root.transform, "OppDoorRecess", new Vector3(1.2f, 1.1f, -9.15f), new Vector3(1.1f, 2.2f, 0.15f), wood, false);
            CreateBox(root.transform, "OppWindowL", new Vector3(0.2f, 2.0f, -9.18f), new Vector3(0.55f, 0.7f, 0.08f), frame, false);
            CreateBox(root.transform, "OppWindowR", new Vector3(2.2f, 2.0f, -9.18f), new Vector3(0.55f, 0.7f, 0.08f), frame, false);

            // Entrance canopy at doorway (outside threshold)
            CreateBox(root.transform, "EntryCanopy", new Vector3(1.2f, 2.45f, -5.55f), new Vector3(2.4f, 0.06f, 1.0f), wood, false);
            CreateBox(root.transform, "EntryPostL", new Vector3(0.25f, 1.2f, -5.55f), new Vector3(0.08f, 2.4f, 0.08f), frame, false);
            CreateBox(root.transform, "EntryPostR", new Vector3(2.15f, 1.2f, -5.55f), new Vector3(0.08f, 2.4f, 0.08f), frame, false);

            var lightGo = new GameObject("OutdoorFill");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.position = new Vector3(1.2f, 3.6f, -6.8f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.98f, 0.94f);
            light.intensity = 1.6f;
            light.range = 12f;
            light.shadows = LightShadows.None;

            return "outdoor: street+sidewalk+sky gap+opp buildings (no tile plate street)";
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

        static GameObject FindUnderV03(string name)
        {
            var v03 = FindByName("StoreShell_Unique_V03");
            if (v03 == null) return null;
            foreach (var t in v03.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.gameObject;
            return null;
        }

        static bool IsUnderProtected(Transform t)
        {
            while (t != null)
            {
                for (int i = 0; i < ProtectedRoots.Length; i++)
                    if (t.name == ProtectedRoots[i]) return true;
                t = t.parent;
            }
            return false;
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
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostPrefab_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
