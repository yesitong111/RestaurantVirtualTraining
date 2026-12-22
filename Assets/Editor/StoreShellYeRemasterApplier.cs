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
    /// Ye-approved: remesh/rematerial store SHELL only. Locked equipment fingerprint must stay ALL_UNCHANGED_OK.
    /// Reuses M_Store_* / Mat_DoorFrame / Mat_CounterSteelTone / Mat_DoorGlass — no pointless mat clones.
    /// </summary>
    public static class StoreShellYeRemasterApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";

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

        [MenuItem("RestaurantVirtualTraining/Store/Shell Ye Remaster (mesh+mat only)")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("ShellYeRemaster");
            var before = CaptureProtected();

            report.AppendLine(EnsureConflictShellsHidden());
            report.AppendLine(RebuildRightWallSegmentedPlanks());
            report.AppendLine(RebuildCounterCarcass());
            report.AppendLine(FixGlassRealTransparent());
            report.AppendLine(HollowEntranceDoorFrame());
            report.AppendLine(FixCeilingIndoorNoPhoto());
            report.AppendLine(RebuildOutdoorReadable());
            report.AppendLine(RemeshFohBanquetteAndTables());
            report.AppendLine(DimCeilingBlowoutLights());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string EnsureConflictShellsHidden()
        {
            string[] hide =
            {
                "Z_FOH_Dining", "Z_BOH_Equip", "Z_Lighting", "Z_BOH_T47", "Z_FOH_Counter",
                "OutdoorShell_T51", "MenuLightboxes", "ScaleReference_Human",
                "EntranceDoors", "WarmStripLights"
            };
            int n = 0;
            foreach (var name in hide)
            {
                var go = FindByName(name);
                if (go != null && go.activeSelf) { go.SetActive(false); n++; }
            }
            var ke = FindByName("KitchenEnvironment");
            if (ke != null)
            {
                foreach (var r in ke.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled) continue;
                    var nm = r.name;
                    if (nm.IndexOf("Ceiling", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        nm.IndexOf("KitchenCeiling", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        nm.IndexOf("Fixture_Ceiling", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        nm.IndexOf("Wall_", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        nm.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    { r.enabled = false; n++; }
                }
            }
            return "conflict shells/KE visual off x" + n;
        }

        static string RebuildRightWallSegmentedPlanks()
        {
            var wall = FindUnderV03("Wall_Right");
            if (wall == null) return "wall: missing";

            // Remove R3 dual-tone plank strips (read as giant color bands)
            var old = wall.transform.Find("PlankStrips_R3");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var old2 = wall.transform.Find("PlankSegments_Shell");
            if (old2 != null) Object.DestroyImmediate(old2.gameObject);

            var wood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            var wr = wall.GetComponent<Renderer>();
            if (wr != null) wr.enabled = false; // replaced by segments

            var root = new GameObject("PlankSegments_Shell");
            root.transform.SetParent(wall.transform, false);

            // Unit-cube parent: local Y/Z ∈ [-0.5,0.5]. Segment into ~12cm world planks.
            // World height 3m → local full=1 → plank local height ≈ 0.12/3 = 0.04
            const int rows = 20;
            const int cols = 6; // break depth so UV doesn't stretch into one mega-plank
            int n = 0;
            for (int iy = 0; iy < rows; iy++)
            {
                for (int iz = 0; iz < cols; iz++)
                {
                    float y = -0.5f + (iy + 0.5f) / rows;
                    float z = -0.5f + (iz + 0.5f) / cols;
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "Plank_" + iy + "_" + iz;
                    go.transform.SetParent(root.transform, false);
                    go.transform.localPosition = new Vector3(-0.52f, y, z);
                    // Slight overlap kills ceiling-light zebra leaks between segments
                    go.transform.localScale = new Vector3(0.12f, 1.05f / rows, 1.02f / cols);
                    Object.DestroyImmediate(go.GetComponent<Collider>());
                    var r = go.GetComponent<Renderer>();
                    if (r != null && wood != null) r.sharedMaterial = wood;
                    n++;
                }
            }
            return "wall: segmented planks x" + n + " (M_Store_Wall_WoodPlank)";
        }

        static string RebuildCounterCarcass()
        {
            var part = FindUnderV03("OpenKitchen_Partition");
            if (part == null) return "counter: missing";

            var kill = new List<GameObject>();
            foreach (Transform c in part.transform)
            {
                var n = c.name;
                if (n.StartsWith("Counter_", System.StringComparison.Ordinal) ||
                    n.StartsWith("KickRail_", System.StringComparison.Ordinal))
                    kill.Add(c.gameObject);
            }
            foreach (var go in kill) Object.DestroyImmediate(go);

            var wood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            var metal = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");
            var steel = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterSteelTone.mat") ?? metal;
            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat") ?? metal;

            float z = -1.70f;
            // Carcass with real depth (FOH faces -Z)
            CreateBox(part.transform, "Counter_Body_L", new Vector3(-0.70f, 0.50f, z), new Vector3(2.20f, 1.00f, 0.58f), wood, true);
            CreateBox(part.transform, "Counter_Top_L", new Vector3(-0.70f, 1.04f, z - 0.02f), new Vector3(2.30f, 0.08f, 0.64f), steel, false);
            // Front face frame rails so front view shows divisions (not one brown slab)
            CreateBox(part.transform, "Counter_FaceRail", new Vector3(-0.70f, 0.50f, z - 0.30f), new Vector3(2.18f, 0.98f, 0.03f), frame, false);
            // Three recessed doors (darker metal insets behind face openings)
            CreateBox(part.transform, "Counter_Door_1", new Vector3(-1.35f, 0.52f, z - 0.305f), new Vector3(0.62f, 0.72f, 0.02f), metal, false);
            CreateBox(part.transform, "Counter_Door_2", new Vector3(-0.55f, 0.52f, z - 0.305f), new Vector3(0.62f, 0.72f, 0.02f), metal, false);
            CreateBox(part.transform, "Counter_Door_3", new Vector3(0.22f, 0.52f, z - 0.305f), new Vector3(0.55f, 0.72f, 0.02f), metal, false);
            // Vertical stile beads (front)
            CreateBox(part.transform, "Counter_Stile_1", new Vector3(-0.95f, 0.52f, z - 0.32f), new Vector3(0.04f, 0.88f, 0.04f), wood, false);
            CreateBox(part.transform, "Counter_Stile_2", new Vector3(-0.15f, 0.52f, z - 0.32f), new Vector3(0.04f, 0.88f, 0.04f), wood, false);
            CreateBox(part.transform, "Counter_Toe_L", new Vector3(-0.70f, 0.06f, z - 0.22f), new Vector3(2.16f, 0.12f, 0.12f), metal, false);

            CreateBox(part.transform, "Counter_Body_StubR", new Vector3(1.40f, 0.50f, z), new Vector3(0.40f, 1.00f, 0.58f), wood, true);
            CreateBox(part.transform, "Counter_Top_StubR", new Vector3(1.40f, 1.04f, z - 0.02f), new Vector3(0.46f, 0.08f, 0.64f), steel, false);
            CreateBox(part.transform, "Counter_Door_StubR", new Vector3(1.40f, 0.52f, z - 0.305f), new Vector3(0.30f, 0.72f, 0.02f), metal, false);
            CreateBox(part.transform, "KickRail_R", new Vector3(2.70f, 0.08f, z), new Vector3(2.90f, 0.16f, 0.12f), metal, false);

            return "counter: carcass+doors+top (wood/metal plate)";
        }

        static string FixGlassRealTransparent()
        {
            // Re-enable glass; use existing DoorGlass tuned for clear see-through (not foggy slab).
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");
            if (glass != null)
            {
                glass.SetFloat("_Surface", 1f);
                glass.SetFloat("_Blend", 0f);
                if (glass.HasProperty("_BlendModePreserveSpecular")) glass.SetFloat("_BlendModePreserveSpecular", 0f);
                glass.SetOverrideTag("RenderType", "Transparent");
                glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                if (glass.HasProperty("_SrcBlendAlpha")) glass.SetInt("_SrcBlendAlpha", (int)BlendMode.SrcAlpha);
                if (glass.HasProperty("_DstBlendAlpha")) glass.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
                glass.SetInt("_ZWrite", 0);
                glass.SetInt("_Cull", (int)CullMode.Off);
                glass.renderQueue = (int)RenderQueue.Transparent;
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                glass.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                // Clear, slight tint — not milky high-RGB
                glass.SetColor("_BaseColor", new Color(0.85f, 0.90f, 0.93f, 0.04f));
                glass.SetFloat("_Metallic", 0f);
                glass.SetFloat("_Smoothness", 0.10f);
                if (glass.HasProperty("_EnvironmentReflections")) glass.SetFloat("_EnvironmentReflections", 0f);
                if (glass.HasProperty("_SpecularHighlights")) glass.SetFloat("_SpecularHighlights", 0.15f);
                if (glass.HasProperty("_BaseMap")) glass.SetTexture("_BaseMap", null);
                glass.SetShaderPassEnabled("ShadowCaster", false);
                EditorUtility.SetDirty(glass);
            }

            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat");
            int g = 0;
            foreach (var name in new[] { "Glass_Upper_L", "Glass_Upper_R", "DoorLeaf_L", "DoorLeaf_R" })
            {
                var go = FindUnderV03(name);
                if (go == null) continue;
                var r = go.GetComponent<Renderer>();
                if (r == null) continue;
                r.enabled = true;
                if (glass != null) r.sharedMaterial = glass;
                // Give glass real thickness (was paper-thin / invisible when off)
                var s = go.transform.localScale;
                if (name.StartsWith("Glass"))
                    go.transform.localScale = new Vector3(s.x, s.y, Mathf.Max(s.z, 0.045f));
                else
                    go.transform.localScale = new Vector3(s.x, s.y, Mathf.Max(s.z, 0.04f));
                g++;
            }

            // Ensure frames visible and slightly substantial
            foreach (var name in new[]
                     {
                         "GlassFrame_L_Outer", "GlassFrame_Pass_L", "GlassFrame_Pass_R", "GlassFrame_R_Outer",
                         "GlassFrame_Header", "GlassMullion_R", "DoorFrame"
                     })
            {
                var go = FindUnderV03(name);
                if (go == null) continue;
                var r = go.GetComponent<Renderer>();
                if (r != null)
                {
                    r.enabled = true;
                    if (frame != null && !name.Contains("Mullion")) r.sharedMaterial = frame;
                    if (name.Contains("Mullion"))
                    {
                        var metal = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");
                        if (metal != null) r.sharedMaterial = metal;
                    }
                }
            }
            return "glass: enabled+clear DoorGlass x" + g + " (bidirectional, not renderer-off)";
        }

        static string HollowEntranceDoorFrame()
        {
            var env = FindUnderV03("Envelope");
            if (env == null) return "door: no envelope";
            // Solid DoorFrame cube blocked the entire opening → outdoor black/void.
            foreach (var n in new[] { "DoorFrame", "DoorFrame_Hollow" })
            {
                var o = FindUnderV03(n);
                if (o != null) Object.DestroyImmediate(o);
            }
            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat");
            var root = new GameObject("DoorFrame_Hollow");
            root.transform.SetParent(env.transform, false);
            CreateBox(root.transform, "DoorPost_L", new Vector3(0.58f, 1.10f, -5.21f), new Vector3(0.06f, 2.20f, 0.08f), frame, false);
            CreateBox(root.transform, "DoorPost_R", new Vector3(1.82f, 1.10f, -5.21f), new Vector3(0.06f, 2.20f, 0.08f), frame, false);
            CreateBox(root.transform, "DoorHeader", new Vector3(1.20f, 2.22f, -5.21f), new Vector3(1.30f, 0.08f, 0.10f), frame, false);
            CreateBox(root.transform, "DoorThreshold", new Vector3(1.20f, 0.03f, -5.21f), new Vector3(1.24f, 0.06f, 0.12f), frame, false);
            // Entrance leaves: open (parked aside) so 06 shows outdoor; partition glass stays enabled
            foreach (var n in new[] { "DoorLeaf_L", "DoorLeaf_R" })
            {
                var leaf = FindUnderV03(n);
                if (leaf != null) leaf.SetActive(false);
            }
            return "door: hollow frame; entrance leaves open";
        }

        static string FixCeilingIndoorNoPhoto()
        {
            var ceil = FindUnderV03("Ceiling_Unique");
            if (ceil == null) return "ceiling: missing";
            // Flat indoor — NEVER ceiling_interior photo map
            var flat = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_Ceiling_Flat_Indoor_R2.mat");
            if (flat != null)
            {
                flat.SetTexture("_BaseMap", null);
                flat.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.80f, 1f));
                flat.SetFloat("_Smoothness", 0.2f);
                EditorUtility.SetDirty(flat);
            }
            var r = ceil.GetComponent<Renderer>();
            if (r != null)
            {
                r.enabled = true;
                if (flat != null) r.sharedMaterial = flat;
            }

            // Simple ceiling beams (indoor structure cue) — reuse metal plate
            var env = FindUnderV03("Envelope");
            if (env != null)
            {
                var old = env.transform.Find("CeilingBeams_Shell");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var root = new GameObject("CeilingBeams_Shell");
                root.transform.SetParent(env.transform, false);
                var metal = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");
                float[] zs = { -4.2f, -2.6f, -1.0f, 0.4f };
                foreach (var z in zs)
                    CreateBox(root.transform, "Beam_Z_" + z.ToString("F1"), new Vector3(1.2f, 3.02f, z), new Vector3(5.6f, 0.06f, 0.12f), metal, false);
            }
            return "ceiling: flat indoor + beams (no photo map)";
        }

        static string RebuildOutdoorReadable()
        {
            var v03 = FindByName("StoreShell_Unique_V03");
            if (v03 == null) return "outdoor: no V03";
            var old = v03.transform.Find("Outdoor_Simple_R2");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var old3 = v03.transform.Find("Outdoor_Shell_Ye");
            if (old3 != null) Object.DestroyImmediate(old3.gameObject);

            var root = new GameObject("Outdoor_Shell_Ye");
            root.transform.SetParent(v03.transform, false);

            // Reuse existing outdoor unlit mats already in project (R3) — no new clones
            var sky = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_OutdoorSky_Flat_R3.mat");
            var ground = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat");
            var facade = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");
            var wood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            if (sky != null)
            {
                var unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit != null) sky.shader = unlit;
                sky.SetColor("_BaseColor", new Color(0.55f, 0.72f, 0.90f));
                sky.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(sky);
            }

            CreateBox(root.transform, "OutdoorGround", new Vector3(1.2f, -0.02f, -7.0f), new Vector3(12f, 0.06f, 5.0f), ground, true);
            CreateBox(root.transform, "OutdoorSidewalk", new Vector3(1.2f, 0.01f, -5.8f), new Vector3(4.0f, 0.04f, 1.2f), facade, false);
            CreateBox(root.transform, "OutdoorSky", new Vector3(1.2f, 3.0f, -9.0f), new Vector3(16f, 7f, 0.1f), sky, false);
            CreateBox(root.transform, "OutdoorSideL", new Vector3(-2.9f, 1.7f, -6.7f), new Vector3(0.15f, 3.5f, 3.4f), facade, false);
            CreateBox(root.transform, "OutdoorSideR", new Vector3(5.3f, 1.7f, -6.7f), new Vector3(0.15f, 3.5f, 3.4f), facade, false);
            CreateBox(root.transform, "OutdoorCanopy", new Vector3(1.2f, 2.48f, -5.50f), new Vector3(2.6f, 0.08f, 1.2f), wood, false);
            CreateBox(root.transform, "OutdoorCanopyPostL", new Vector3(0.15f, 1.2f, -5.55f), new Vector3(0.08f, 2.4f, 0.08f), facade, false);
            CreateBox(root.transform, "OutdoorCanopyPostR", new Vector3(2.25f, 1.2f, -5.55f), new Vector3(0.08f, 2.4f, 0.08f), facade, false);
            CreateBox(root.transform, "OutdoorFarShop", new Vector3(1.2f, 1.6f, -8.1f), new Vector3(5.5f, 3.0f, 0.5f), facade, false);
            CreateBox(root.transform, "OutdoorFarDoor", new Vector3(1.2f, 1.05f, -7.82f), new Vector3(1.1f, 2.0f, 0.08f), wood, false);

            var lightGo = new GameObject("OutdoorFill_Shell");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.position = new Vector3(1.2f, 3.2f, -6.2f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.98f, 0.94f);
            light.intensity = 2.4f;
            light.range = 12f;
            light.shadows = LightShadows.None;

            return "outdoor: doorway canopy + ground/sky/far shop (readable)";
        }

        static string RemeshFohBanquetteAndTables()
        {
            var foh = FindUnderV03("FOH_Dining");
            if (foh == null) return "foh: missing";
            var wood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            var metal = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");

            // Rebuild banquette as seat + cushion + back + base (not one mute board)
            foreach (var n in new[] { "Banquette_Seat", "Banquette_Back", "Banquette_Shell" })
            {
                var old = FindUnderV03(n);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            var ban = new GameObject("Banquette_Shell");
            ban.transform.SetParent(foh.transform, false);
            // Along right wall: x≈3.85, z from -4.2..-1.7
            CreateBox(ban.transform, "Banq_Base", new Vector3(3.85f, 0.18f, -3.0f), new Vector3(0.50f, 0.36f, 2.50f), wood, true);
            CreateBox(ban.transform, "Banq_Seat", new Vector3(3.82f, 0.44f, -3.0f), new Vector3(0.48f, 0.10f, 2.48f), wood, false);
            // Soft cushion read: slightly raised darker wood strip (no fabric mat in registry)
            CreateBox(ban.transform, "Banq_Cushion", new Vector3(3.82f, 0.52f, -3.0f), new Vector3(0.44f, 0.08f, 2.40f), wood, false);
            CreateBox(ban.transform, "Banq_Back", new Vector3(4.02f, 0.95f, -3.0f), new Vector3(0.10f, 0.85f, 2.48f), wood, false);
            CreateBox(ban.transform, "Banq_BackTop", new Vector3(4.00f, 1.40f, -3.0f), new Vector3(0.14f, 0.06f, 2.50f), wood, false);

            // Tables: top + apron + leg (wood), keep aisle gap (x=2.95)
            float tableX = 2.95f;
            float stoolX = 2.35f;
            float[] zs = { -4.10f, -3.35f, -2.60f, -1.85f };
            for (int i = 1; i <= 4; i++)
            {
                foreach (var n in new[] { "Table_" + i, "TableLeg_" + i, "Stool_" + i, "TableShell_" + i })
                {
                    var o = FindUnderV03(n);
                    if (o != null) Object.DestroyImmediate(o.gameObject);
                }
                bool dual = i % 2 == 1;
                float tw = dual ? 0.80f : 0.62f;
                var shell = new GameObject("TableShell_" + i);
                shell.transform.SetParent(foh.transform, false);
                CreateBox(shell.transform, "Top", new Vector3(tableX, 0.76f, zs[i - 1]), new Vector3(tw, 0.05f, 0.62f), wood, false);
                CreateBox(shell.transform, "Apron", new Vector3(tableX, 0.70f, zs[i - 1]), new Vector3(tw - 0.06f, 0.08f, 0.56f), wood, false);
                CreateBox(shell.transform, "Leg", new Vector3(tableX, 0.36f, zs[i - 1]), new Vector3(0.09f, 0.68f, 0.09f), metal, true);
                CreateBox(shell.transform, "Stool", new Vector3(stoolX, 0.23f, zs[i - 1]), new Vector3(0.34f, 0.46f, 0.34f), wood, true);
            }
            return "foh: banquette+tables remeshed (wood/metal)";
        }

        static string DimCeilingBlowoutLights()
        {
            int n = 0;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (IsUnderProtected(l.transform)) continue;
                if (l.name.StartsWith("Light_Ceiling") && l.intensity > 1.1f)
                {
                    l.intensity = 1.05f;
                    n++;
                }
            }
            return "ceiling lights dimmed x" + n;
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
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostShellYe_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
