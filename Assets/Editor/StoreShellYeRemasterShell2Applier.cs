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
    /// Shell2: fix FOH wood-corrugation, outdoor metal street, ceiling bloom, unreadable glass.
    /// Shell only — locked equipment fingerprint must stay ALL_UNCHANGED_OK.
    /// </summary>
    public static class StoreShellYeRemasterShell2Applier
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

        [MenuItem("RestaurantVirtualTraining/Store/Shell Ye Remaster Shell2 Fixes")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("ShellYeRemasterShell2");
            var before = CaptureProtected();

            report.AppendLine(FixRightWallNotCorrugated());
            report.AppendLine(FixFohBanquetteAndTables());
            report.AppendLine(FixOutdoorNoMetalStreet());
            report.AppendLine(FixCeilingLampsNoBloom());
            report.AppendLine(FixReadableGlassPanes());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string FixRightWallNotCorrugated()
        {
            var wall = FindUnderV03("Wall_Right");
            if (wall == null) return "wall: missing";
            // Remove corrugated plank strips / segments
            foreach (var n in new[] { "PlankSegments_Shell", "PlankStrips_R3" })
            {
                var o = wall.transform.Find(n);
                if (o != null) Object.DestroyImmediate(o.gameObject);
            }
            // Restaurant side wall: long white tiles (not dark corrugated wood)
            var tiles = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_LongWhiteTiles.mat")
                        ?? LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WhiteTiles.mat");
            var r = wall.GetComponent<Renderer>();
            if (r != null)
            {
                r.enabled = true;
                if (tiles != null)
                {
                    // Dense tiling so it reads as tile, not one slab
                    tiles.SetTextureScale("_BaseMap", new Vector2(8f, 4f));
                    EditorUtility.SetDirty(tiles);
                    r.sharedMaterial = tiles;
                }
            }
            return "wall: LongWhiteTiles (no corrugated planks)";
        }

        static string FixFohBanquetteAndTables()
        {
            var foh = FindUnderV03("FOH_Dining");
            if (foh == null) return "foh: missing";

            // Soft upholstery: reuse cream + wood-face solids (no wood plank map = no corrugated shed look)
            var cushion = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterCreamTone.mat");
            var leather = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterWoodFace.mat");
            // Solid warm wood (no wall plank / cutting-board UV stretch = no corrugated shed)
            var tableWood = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterWoodFace.mat");
            var metal = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");
            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat");

            // Soften leather/cushion for fabric/leather read
            if (cushion != null)
            {
                cushion.SetColor("_BaseColor", new Color(0.78f, 0.72f, 0.62f, 1f));
                cushion.SetFloat("_Smoothness", 0.18f);
                cushion.SetFloat("_Metallic", 0f);
                if (cushion.HasProperty("_BaseMap")) cushion.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(cushion);
            }
            if (leather != null)
            {
                leather.SetColor("_BaseColor", new Color(0.28f, 0.16f, 0.12f, 1f)); // dark leather
                leather.SetFloat("_Smoothness", 0.35f);
                leather.SetFloat("_Metallic", 0f);
                if (leather.HasProperty("_BaseMap")) leather.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(leather);
            }
            if (tableWood != null)
            {
                tableWood.SetColor("_BaseColor", new Color(0.55f, 0.36f, 0.22f, 1f));
                tableWood.SetFloat("_Smoothness", 0.28f);
                tableWood.SetFloat("_Metallic", 0f);
                if (tableWood.HasProperty("_BaseMap")) tableWood.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(tableWood);
            }

            foreach (var n in new[] { "Banquette_Shell", "Banquette_Seat", "Banquette_Back" })
            {
                var o = FindUnderV03(n);
                if (o != null) Object.DestroyImmediate(o);
            }
            for (int i = 1; i <= 4; i++)
            {
                var o = FindUnderV03("TableShell_" + i);
                if (o != null) Object.DestroyImmediate(o);
                foreach (var n in new[] { "Table_" + i, "TableLeg_" + i, "Stool_" + i })
                {
                    var t = FindUnderV03(n);
                    if (t != null) Object.DestroyImmediate(t);
                }
            }

            var ban = new GameObject("Banquette_Shell");
            ban.transform.SetParent(foh.transform, false);
            // Base wood-tone solid (not plank map)
            CreateBox(ban.transform, "Banq_Base", new Vector3(3.85f, 0.16f, -3.0f), new Vector3(0.50f, 0.32f, 2.50f), frame, true);
            CreateBox(ban.transform, "Banq_Seat", new Vector3(3.80f, 0.42f, -3.0f), new Vector3(0.46f, 0.12f, 2.42f), cushion, false);
            CreateBox(ban.transform, "Banq_Cushion", new Vector3(3.80f, 0.52f, -3.0f), new Vector3(0.42f, 0.08f, 2.36f), leather, false);
            CreateBox(ban.transform, "Banq_Back", new Vector3(4.02f, 0.95f, -3.0f), new Vector3(0.10f, 0.80f, 2.42f), leather, false);
            CreateBox(ban.transform, "Banq_BackPad", new Vector3(3.96f, 0.95f, -3.0f), new Vector3(0.06f, 0.70f, 2.30f), cushion, false);

            float tableX = 2.95f;
            float stoolX = 2.35f;
            float[] zs = { -4.10f, -3.35f, -2.60f, -1.85f };
            for (int i = 0; i < 4; i++)
            {
                bool dual = i % 2 == 0;
                float tw = dual ? 0.78f : 0.60f;
                var shell = new GameObject("TableShell_" + (i + 1));
                shell.transform.SetParent(foh.transform, false);
                // Top: solid warm wood facing up (no plank UV). Thin + apron.
                CreateBox(shell.transform, "Top", new Vector3(tableX, 0.76f, zs[i]), new Vector3(tw, 0.045f, 0.60f), tableWood, false);
                CreateBox(shell.transform, "Apron", new Vector3(tableX, 0.70f, zs[i]), new Vector3(tw - 0.08f, 0.07f, 0.52f), frame, false);
                CreateBox(shell.transform, "Leg", new Vector3(tableX, 0.36f, zs[i]), new Vector3(0.08f, 0.68f, 0.08f), metal, true);
                // Stool: cushion top + dark base
                CreateBox(shell.transform, "StoolBase", new Vector3(stoolX, 0.20f, zs[i]), new Vector3(0.32f, 0.40f, 0.32f), frame, true);
                CreateBox(shell.transform, "StoolPad", new Vector3(stoolX, 0.42f, zs[i]), new Vector3(0.34f, 0.06f, 0.34f), cushion, false);
            }
            return "foh: leather/cream banquette + solid wood table tops";
        }

        static string FixOutdoorNoMetalStreet()
        {
            var v03 = FindByName("StoreShell_Unique_V03");
            if (v03 == null) return "outdoor: no V03";
            foreach (var n in new[] { "Outdoor_Shell_Ye", "Outdoor_Simple_R2" })
            {
                var o = v03.transform.Find(n);
                if (o != null) Object.DestroyImmediate(o.gameObject);
            }

            var root = new GameObject("Outdoor_Shell_Ye");
            root.transform.SetParent(v03.transform, false);

            var sky = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_OutdoorSky_Flat_R3.mat");
            var asphalt = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_OutdoorGround_Flat_R3.mat");
            var plaster = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterCreamTone.mat");
            var tiles = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WhiteTiles.mat");
            var wood = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterWoodFace.mat");
            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat");

            if (sky != null)
            {
                var unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit != null) sky.shader = unlit;
                sky.SetColor("_BaseColor", new Color(0.52f, 0.70f, 0.92f));
                sky.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(sky);
            }
            if (asphalt != null)
            {
                var unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit != null) asphalt.shader = unlit;
                asphalt.SetColor("_BaseColor", new Color(0.35f, 0.36f, 0.38f));
                asphalt.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(asphalt);
            }

            // Asphalt street / sidewalk — NOT indoor floor tiles, NOT diamond plate
            CreateBox(root.transform, "OutdoorGround", new Vector3(1.2f, -0.03f, -7.0f), new Vector3(12f, 0.05f, 5.0f), asphalt, true);
            CreateBox(root.transform, "OutdoorSidewalk", new Vector3(1.2f, 0.02f, -5.85f), new Vector3(3.6f, 0.06f, 1.1f), plaster, false);
            CreateBox(root.transform, "OutdoorSky", new Vector3(1.2f, 3.2f, -9.2f), new Vector3(18f, 7.5f, 0.1f), sky, false);
            // Ordinary plaster/tile facades — no metal_plate street
            CreateBox(root.transform, "OutdoorSideL", new Vector3(-2.8f, 1.7f, -6.8f), new Vector3(0.2f, 3.4f, 3.2f), plaster, false);
            CreateBox(root.transform, "OutdoorSideR", new Vector3(5.2f, 1.7f, -6.8f), new Vector3(0.2f, 3.4f, 3.2f), plaster, false);
            CreateBox(root.transform, "OutdoorFarWall", new Vector3(1.2f, 1.7f, -8.3f), new Vector3(6.5f, 3.4f, 0.25f), tiles, false);
            CreateBox(root.transform, "OutdoorFarDoor", new Vector3(1.2f, 1.05f, -8.15f), new Vector3(1.0f, 2.05f, 0.08f), wood, false);
            CreateBox(root.transform, "OutdoorFarWindowL", new Vector3(-0.6f, 1.6f, -8.16f), new Vector3(0.9f, 1.0f, 0.06f), frame, false);
            CreateBox(root.transform, "OutdoorFarWindowR", new Vector3(3.0f, 1.6f, -8.16f), new Vector3(0.9f, 1.0f, 0.06f), frame, false);
            CreateBox(root.transform, "OutdoorCanopy", new Vector3(1.2f, 2.48f, -5.50f), new Vector3(2.5f, 0.07f, 1.15f), wood, false);
            CreateBox(root.transform, "OutdoorCanopyPostL", new Vector3(0.20f, 1.2f, -5.55f), new Vector3(0.08f, 2.4f, 0.08f), frame, false);
            CreateBox(root.transform, "OutdoorCanopyPostR", new Vector3(2.20f, 1.2f, -5.55f), new Vector3(0.08f, 2.4f, 0.08f), frame, false);

            var lightGo = new GameObject("OutdoorFill_Shell");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.position = new Vector3(1.2f, 3.4f, -6.4f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.98f, 0.94f);
            light.intensity = 2.0f;
            light.range = 14f;
            light.shadows = LightShadows.None;

            return "outdoor: asphalt+plaster+tile facade (no metal street; tiles stop indoors)";
        }

        static string FixCeilingLampsNoBloom()
        {
            // Kill bare ceiling point lights that burn white spots into the plane
            int dim = 0;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (IsUnderProtected(l.transform)) continue;
                if (l.name.StartsWith("Light_Ceiling"))
                {
                    l.enabled = false;
                    dim++;
                }
            }

            var env = FindUnderV03("Envelope");
            if (env == null) return "ceiling: no envelope; lightsOff=" + dim;
            var old = env.transform.Find("CeilingLamps_Shell2");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var flat = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_Ceiling_Flat_Indoor_R2.mat");
            if (flat != null)
            {
                flat.SetTexture("_BaseMap", null);
                flat.SetColor("_BaseColor", new Color(0.82f, 0.80f, 0.76f));
                flat.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(flat);
            }
            var ceil = FindUnderV03("Ceiling_Unique");
            if (ceil != null)
            {
                var cr = ceil.GetComponent<Renderer>();
                if (cr != null && flat != null) cr.sharedMaterial = flat;
            }

            var metal = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");
            var emissive = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_LightboxEmission.mat")
                           ?? LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterCreamTone.mat");
            if (emissive != null && emissive.HasProperty("_EmissionColor"))
            {
                emissive.EnableKeyword("_EMISSION");
                emissive.SetColor("_EmissionColor", new Color(1.2f, 1.15f, 1.05f));
                emissive.SetColor("_BaseColor", new Color(0.95f, 0.93f, 0.88f));
                EditorUtility.SetDirty(emissive);
            }

            var root = new GameObject("CeilingLamps_Shell2");
            root.transform.SetParent(env.transform, false);
            Vector3[] positions =
            {
                new Vector3(0.5f, 2.95f, -3.8f),
                new Vector3(2.0f, 2.95f, -3.8f),
                new Vector3(0.5f, 2.95f, -1.6f),
                new Vector3(2.0f, 2.95f, -1.6f),
                new Vector3(1.2f, 2.95f, -0.2f)
            };
            int n = 0;
            foreach (var p in positions)
            {
                var lamp = new GameObject("Lamp_" + n);
                lamp.transform.SetParent(root.transform, false);
                lamp.transform.position = p;
                // Shade cylinder
                var shade = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shade.name = "Shade";
                shade.transform.SetParent(lamp.transform, false);
                shade.transform.localPosition = Vector3.zero;
                shade.transform.localScale = new Vector3(0.28f, 0.04f, 0.28f);
                Object.DestroyImmediate(shade.GetComponent<Collider>());
                shade.GetComponent<Renderer>().sharedMaterial = metal;
                // Glow disk
                var glow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                glow.name = "Glow";
                glow.transform.SetParent(lamp.transform, false);
                glow.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                glow.transform.localScale = new Vector3(0.22f, 0.015f, 0.22f);
                Object.DestroyImmediate(glow.GetComponent<Collider>());
                if (emissive != null) glow.GetComponent<Renderer>().sharedMaterial = emissive;
                // Soft light from fixture (not blasting the ceiling plane)
                var lg = new GameObject("Point");
                lg.transform.SetParent(lamp.transform, false);
                lg.transform.localPosition = new Vector3(0f, -0.12f, 0f);
                var light = lg.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.97f, 0.92f);
                light.intensity = 0.55f;
                light.range = 3.6f;
                light.shadows = LightShadows.None;
                n++;
            }
            return "ceiling: bare lights off x" + dim + "; fixture lamps x" + n;
        }

        static string FixReadableGlassPanes()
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
                // Visible sheet (~22% alpha) but still see BOH
                glass.SetColor("_BaseColor", new Color(0.72f, 0.82f, 0.88f, 0.22f));
                glass.SetFloat("_Metallic", 0f);
                glass.SetFloat("_Smoothness", 0.45f);
                if (glass.HasProperty("_EnvironmentReflections")) glass.SetFloat("_EnvironmentReflections", 0.2f);
                if (glass.HasProperty("_SpecularHighlights")) glass.SetFloat("_SpecularHighlights", 0.4f);
                if (glass.HasProperty("_BaseMap")) glass.SetTexture("_BaseMap", null);
                glass.SetShaderPassEnabled("ShadowCaster", false);
                EditorUtility.SetDirty(glass);
            }

            var frame = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorFrame.mat");
            int g = 0;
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
                var s = go.transform.localScale;
                go.transform.localScale = new Vector3(s.x, s.y, Mathf.Max(0.06f, s.z));
                g++;
            }

            // Ensure frames are chunky enough to read as glazing bars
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
            Frame("GlassFrame_L_Outer", new Vector3(0.04f, 1.32f, 0.06f));
            Frame("GlassFrame_Pass_L", new Vector3(0.04f, 1.32f, 0.06f));
            Frame("GlassFrame_Pass_R", new Vector3(0.04f, 1.32f, 0.06f));
            Frame("GlassFrame_R_Outer", new Vector3(0.04f, 1.32f, 0.06f));
            Frame("GlassFrame_Header", new Vector3(6.00f, 0.06f, 0.06f));
            Frame("GlassMullion_R", new Vector3(0.035f, 1.22f, 0.05f));

            // Mid rail so panes read as sheets, not empty air
            var part = FindUnderV03("OpenKitchen_Partition");
            if (part != null)
            {
                var old = part.transform.Find("GlassMidRail_Shell2");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                CreateBox(part.transform, "GlassMidRail_Shell2", new Vector3(2.70f, 1.55f, -1.70f), new Vector3(2.90f, 0.035f, 0.05f), frame, false);
                CreateBox(part.transform, "GlassMidRailL_Shell2", new Vector3(-0.70f, 1.55f, -1.70f), new Vector3(2.10f, 0.035f, 0.05f), frame, false);
            }

            // Keep entrance leaves open for outdoor shot
            foreach (var n in new[] { "DoorLeaf_L", "DoorLeaf_R" })
            {
                var leaf = FindUnderV03(n);
                if (leaf != null) leaf.SetActive(false);
            }

            return "glass: visible panes a=0.22 + mid rails x" + g;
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
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostShell2_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
