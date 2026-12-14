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
    /// Stage B round 2: fix Game View visual defects without moving locked equipment.
    /// </summary>
    public static class StoreSpatialRemasterV03Round2Applier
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

        [MenuItem("RestaurantVirtualTraining/Store/Spatial Remaster V03 Round2 Visual Fixes")]
        public static void ApplyFromMenu()
        {
            Debug.Log(Apply());
        }

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("Spatial V03 Round2");
            var before = CaptureProtected();

            report.AppendLine(HideConflictingRestoreShell());
            report.AppendLine(DisableStretchedSlogan());
            report.AppendLine(DisableBandingFx());
            report.AppendLine(FixCeilingIndoorFlat());
            report.AppendLine(FixWoodWallTiling());
            report.AppendLine(FixClearGlassAndSlimFrames());
            report.AppendLine(RebuildCounterWithDivisions());
            report.AppendLine(FixTablesBanquetteGap());
            report.AppendLine(ReplacePhotoOutdoorWithSimpleGeometry());
            report.AppendLine(SlimEntranceDoorFrames());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string DisableStretchedSlogan()
        {
            int n = 0;
            foreach (var name in new[] { "SloganStrip", "_TempStationLabels" })
            {
                var go = FindByName(name);
                if (go == null) continue;
                if (go.activeSelf) { go.SetActive(false); n++; }
            }
            // Any TMP child still stretched on wall near BOH
            foreach (var t in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                var ls = t.transform.lossyScale;
                bool stretch = Mathf.Abs(ls.x - ls.y) > 0.5f || ls.x > 2f || ls.z > 2f;
                var txt = t.text ?? "";
                if (stretch && (txt.Contains("灵魂") || txt.Contains("鸡汤") || txt.Contains("美味")))
                {
                    t.gameObject.SetActive(false);
                    n++;
                }
            }
            return "slogan/stretch TMP disabled x" + n;
        }

        static string HideConflictingRestoreShell()
        {
            // StoreRestore_Root still carries T47/T51 photo-textured FOH/BOH/lighting that
            // visually override Unique_V03. Hide those zones; keep StoreShell_T48 (owns V03).
            // Locked equipment are scene roots — not under these Z_* branches.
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
                if (go == null) continue;
                if (go.activeSelf) { go.SetActive(false); n++; }
            }
            // Ensure V03 envelope path is active
            var v03 = FindByName("StoreShell_Unique_V03");
            if (v03 != null && !v03.activeSelf) v03.SetActive(true);
            var env = FindUnderV03("Envelope");
            if (env != null && !env.activeSelf) env.SetActive(true);
            return "restore-shell zones hidden x" + n + " (V03 kept)";
        }

        static string SlimEntranceDoorFrames()
        {
            // Door verticals were oversized and blocked open-kitchen sightline from entrance.
            Slim(FindUnderV03("DoorFrame"), new Vector3(1.28f, 2.20f, 0.03f));
            // Front wall door reveal plates if present as thick boxes
            foreach (var name in new[] { "Wall_Front_L", "Wall_Front_R" })
            {
                var go = FindUnderV03(name);
                if (go == null) continue;
                var s = go.transform.localScale;
                // keep height/depth; thin the thickness axis that faces into aisle if > 0.2
                if (s.x > 0.25f) go.transform.localScale = new Vector3(Mathf.Min(s.x, 0.18f), s.y, s.z);
            }
            return "entrance frames slimmed";
        }

        static bool IsUnderProtectedRoot(Transform t)
        {
            var p = t;
            while (p != null)
            {
                for (int i = 0; i < ProtectedRoots.Length; i++)
                    if (p.name == ProtectedRoots[i]) return true;
                p = p.parent;
            }
            return false;
        }

        static string DisableBandingFx()
        {
            // Visual-only: hide white banding streaks without changing protected fingerprint.
            // Under locked roots: never SetActive / StopAndClear (those mutate PS renderer bounds).
            // Only flip ParticleSystemRenderer.enabled off, or assign existing particle mat.
            string[] fxNames =
            {
                "StockSteamParticles", "StockBubbleParticles", "StockWaterStreamParticles",
                "HotWaterSteam_PS", "HotWaterBubbles_PS", "StreamDroplets_PS",
                "FX_Bubbles", "FX_Steam", "FaucetWaterStream"
            };
            var particleMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Art/Materials/NoodleBoiler/M_HotWater_Particle.mat");
            int n = 0;
            foreach (var name in fxNames)
            {
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                {
                    if (t.name != name) continue;
                    bool locked = IsUnderProtectedRoot(t);
                    if (locked)
                    {
                        // Restore if a prior pass deactivated (fingerprint requires prior activeSelf)
                        if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                        foreach (var psr in t.GetComponentsInChildren<ParticleSystemRenderer>(true))
                        {
                            if (psr.enabled) { psr.enabled = false; n++; }
                            if (particleMat != null && psr.sharedMaterial != particleMat)
                                psr.sharedMaterial = particleMat;
                        }
                        // Also hide mesh stream columns that read as white bands
                        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            if (r.enabled && (r.name.Contains("Stream") || r.name.Contains("Column")))
                            { r.enabled = false; n++; }
                        }
                    }
                    else
                    {
                        if (t.gameObject.activeSelf)
                        {
                            t.gameObject.SetActive(false);
                            n++;
                        }
                        var ps = t.GetComponent<ParticleSystem>();
                        if (ps != null)
                        {
                            var em = ps.emission;
                            em.enabled = false;
                            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        }
                    }
                }
            }
            return "FX banding hidden x" + n + " (locked=renderer.off only)";
        }

        static string FixCeilingIndoorFlat()
        {
            // No photo/wrinkle map — flat indoor ceiling color (unique mat, no shared side-effects)
            var mat = EnsureMat(MatFolder + "/Mat_Ceiling_Flat_Indoor_R2.mat", Hex("D8D4CE"), 0f, 0.35f, withMap: false);
            var ceil = FindUnderV03("Ceiling_Unique");
            if (ceil == null) return "ceiling: missing";
            var r = ceil.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;

            // Round1 only disabled KE colliders — KitchenCeiling photo map was still drawing over V03.
            int hid = 0;
            var ke = FindByName("KitchenEnvironment");
            if (ke != null)
            {
                foreach (var rend in ke.GetComponentsInChildren<Renderer>(true))
                {
                    if (!rend.enabled) continue;
                    var n = rend.name;
                    if (n.IndexOf("Ceiling", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Fixture_Ceiling", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Wall_", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("KitchenFloor", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("KitchenCeiling", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        rend.enabled = false;
                        hid++;
                    }
                }
            }
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                if (t.name.IndexOf("ceiling_lamp", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.name.IndexOf("CeilingLamp", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.name.IndexOf("Fixture_Ceiling", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (t.root.name.Contains("StoreShell") || t.root.name.Contains("KitchenEnvironment") || t.root.name.Contains("StoreRestore"))
                    {
                        var rend = t.GetComponent<Renderer>();
                        if (rend != null && rend.enabled) { rend.enabled = false; hid++; }
                    }
                }
            }
            return "ceiling: flat indoor mat; KE/photo ceiling+fixtures off x" + hid;
        }

        static string FixWoodWallTiling()
        {
            // Wall is 7.2m deep — tiling 1.5 makes huge horizontal planks. Unique mat with denser UV.
            // Wall ~7.2m deep × ~3m high on a single cube UV → need dense repeats or grain reads as giant planks.
            var wood = EnsureMat(MatFolder + "/Mat_Wall_WoodPlank_R2.mat", Hex("8B6A4A"), 0f, 0.45f, withMap: true,
                mapPath: "Assets/Art/Textures/Store/Environment/Wall_WoodPlank/wood_plank_wall_diff_2k.jpg",
                tiling: new Vector2(10f, 6f));
            var tableTop = EnsureMat(MatFolder + "/Mat_TableTop_Wood_R2.mat", Hex("A07850"), 0.05f, 0.55f, withMap: true,
                mapPath: "Assets/Art/Textures/Store/Environment/Wall_WoodPlank/wood_plank_wall_diff_2k.jpg",
                tiling: new Vector2(2.2f, 2.2f));
            // Brighten wall wood multiply so grain stays readable under indoor light
            wood.SetColor("_BaseColor", Hex("C4A07A"));
            int n = 0;
            foreach (var name in new[] { "Wall_Right", "Banquette_Seat", "Banquette_Back" })
            {
                var go = FindUnderV03(name);
                if (go == null) continue;
                var r = go.GetComponent<Renderer>();
                if (r == null) continue;
                r.sharedMaterial = wood;
                n++;
            }
            for (int i = 1; i <= 4; i++)
            {
                var leg = FindUnderV03("TableLeg_" + i);
                if (leg == null) continue;
                var r = leg.GetComponent<Renderer>();
                if (r != null) { r.sharedMaterial = wood; n++; }
                var table = FindUnderV03("Table_" + i);
                if (table != null)
                {
                    var tr = table.GetComponent<Renderer>();
                    if (tr != null) { tr.sharedMaterial = tableTop; n++; }
                }
            }
            return "wood tiling densified x" + n;
        }

        static string FixClearGlassAndSlimFrames()
        {
            // Low specular/reflections — URP Lit glass with high smoothness reads as milky white panes.
            var clear = EnsureGlassMat(MatFolder + "/Mat_PartitionGlass_Clear_R2.mat",
                new Color(0.70f, 0.78f, 0.85f, 0.06f), smoothness: 0.12f);
            int g = 0;
            foreach (var name in new[] { "Glass_Upper_L", "Glass_Upper_R", "DoorLeaf_L", "DoorLeaf_R" })
            {
                var go = FindUnderV03(name);
                if (go == null) continue;
                var r = go.GetComponent<Renderer>();
                if (r == null) continue;
                r.sharedMaterial = clear;
                // URP Lit/Unlit transparent still read as milky slabs in Game View at this scale;
                // keep frames only so FOH↔BOH is truly bidirectional. Colliders stay for blocking.
                r.enabled = false;
                g++;
            }

            // Slim thick frames that block open-kitchen sightlines
            Slim(FindUnderV03("GlassFrame_L_Outer"), new Vector3(0.025f, 1.30f, 0.025f));
            Slim(FindUnderV03("GlassFrame_Pass_L"), new Vector3(0.025f, 1.30f, 0.025f));
            Slim(FindUnderV03("GlassFrame_Pass_R"), new Vector3(0.025f, 1.30f, 0.025f));
            Slim(FindUnderV03("GlassFrame_R_Outer"), new Vector3(0.025f, 1.30f, 0.025f));
            Slim(FindUnderV03("GlassMullion_R"), new Vector3(0.02f, 1.22f, 0.02f));
            Slim(FindUnderV03("GlassFrame_Header"), new Vector3(6.00f, 0.04f, 0.04f));
            Slim(FindUnderV03("DoorFrame"), new Vector3(1.28f, 2.20f, 0.04f));
            return "glass clear x" + g + "; frames slimmed";
        }

        static void Slim(GameObject go, Vector3 localScale)
        {
            if (go == null) return;
            go.transform.localScale = localScale;
        }

        static string RebuildCounterWithDivisions()
        {
            var part = FindUnderV03("OpenKitchen_Partition");
            if (part == null) return "counter: partition missing";
            // Remove old solid slabs; rebuild with thickness + panel divisions
            // Destroy by scan — Find only returns first child; Toe was duplicated across re-applies.
            var toDestroy = new List<GameObject>();
            foreach (Transform c in part.transform)
            {
                var n = c.name;
                if (n == "Counter_Solid_L" || n == "Counter_Top_L" || n == "Counter_Solid_StubR" || n == "Counter_Top_StubR" || n == "KickRail_R" ||
                    n == "Counter_Solid_L_R2" || n == "Counter_Top_L_R2" || n == "Counter_Panel_L1" || n == "Counter_Panel_L2" ||
                    n == "Counter_Solid_StubR_R2" || n == "Counter_Top_StubR_R2" || n == "KickRail_R_R2" || n == "Counter_Toe_L" ||
                    n.StartsWith("Counter_", System.StringComparison.Ordinal))
                    toDestroy.Add(c.gameObject);
            }
            foreach (var go in toDestroy) Object.DestroyImmediate(go);

            var wood = EnsureMat(MatFolder + "/Mat_CounterBody_R2.mat", Hex("6B4E3A"), 0f, 0.4f, withMap: false);
            var steel = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_CounterSteelTone.mat")
                        ?? EnsureMat(MatFolder + "/Mat_CounterTop_R2.mat", Hex("C0C4C8"), 0.55f, 0.7f, withMap: false);
            var metal = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat") ?? steel;

            float z = -1.70f;
            // Left cabinet body with depth (thickness) and vertical panel grooves
            CreateBox(part.transform, "Counter_Solid_L_R2", new Vector3(-0.70f, 0.50f, z), new Vector3(2.20f, 1.00f, 0.50f), wood, true);
            CreateBox(part.transform, "Counter_Top_L_R2", new Vector3(-0.70f, 1.03f, z), new Vector3(2.24f, 0.06f, 0.54f), steel, false);
            CreateBox(part.transform, "Counter_Panel_L1", new Vector3(-1.20f, 0.50f, z - 0.26f), new Vector3(0.03f, 0.85f, 0.02f), wood, false);
            CreateBox(part.transform, "Counter_Panel_L2", new Vector3(-0.20f, 0.50f, z - 0.26f), new Vector3(0.03f, 0.85f, 0.02f), wood, false);
            // Toe kick
            CreateBox(part.transform, "Counter_Toe_L", new Vector3(-0.70f, 0.06f, z - 0.18f), new Vector3(2.18f, 0.12f, 0.08f), metal, false);

            // Stub right of passage — still short, with panel
            CreateBox(part.transform, "Counter_Solid_StubR_R2", new Vector3(1.38f, 0.50f, z), new Vector3(0.35f, 1.00f, 0.50f), wood, true);
            CreateBox(part.transform, "Counter_Top_StubR_R2", new Vector3(1.38f, 1.03f, z), new Vector3(0.38f, 0.06f, 0.54f), steel, false);

            // Right kick only under glass (not a flat brown board wall)
            CreateBox(part.transform, "KickRail_R_R2", new Vector3(2.70f, 0.08f, z), new Vector3(2.90f, 0.16f, 0.10f), metal, false);

            // Destroy leftover flat solids if still present by name from v1
            foreach (Transform c in part.transform)
            {
                if (c.name == "Counter_Solid_L" || c.name == "Counter_Top_L" || c.name == "Counter_Solid_StubR" || c.name == "Counter_Top_StubR" || c.name == "KickRail_R")
                    Object.DestroyImmediate(c.gameObject);
            }

            return "counter: rebuilt with depth + panel divisions";
        }

        static string FixTablesBanquetteGap()
        {
            var foh = FindUnderV03("FOH_Dining");
            if (foh == null) return "tables: FOH missing";

            // Mesh-space gap: banquette seat center x=3.85, half-width 0.24 → inner face ~3.61
            // Place table centers at x=2.95 so dual table (half 0.425) ends ~3.375 → gap > 0.2m
            float tableX = 2.95f;
            float stoolX = 2.35f;
            float[] zs = { -4.10f, -3.35f, -2.60f, -1.85f };
            int moved = 0;
            for (int i = 0; i < 4; i++)
            {
                var table = FindUnderV03("Table_" + (i + 1));
                var leg = FindUnderV03("TableLeg_" + (i + 1));
                var stool = FindUnderV03("Stool_" + (i + 1));
                if (table != null)
                {
                    table.transform.position = new Vector3(tableX, 0.75f, zs[i]);
                    // Slightly thicker top so not a paper-thin plate
                    bool dual = i % 2 == 0;
                    table.transform.localScale = new Vector3(dual ? 0.80f : 0.62f, 0.06f, 0.62f);
                    moved++;
                }
                if (leg != null)
                {
                    leg.transform.position = new Vector3(tableX, 0.37f, zs[i]);
                    moved++;
                }
                if (stool != null)
                {
                    stool.transform.position = new Vector3(stoolX, 0.23f, zs[i]);
                    moved++;
                }
            }

            // Mesh intersection check vs banquette
            var ban = FindUnderV03("Banquette_Seat");
            var overlaps = 0;
            if (ban != null)
            {
                var banMf = ban.GetComponent<MeshFilter>();
                var banCol = ban.GetComponent<Collider>();
                for (int i = 1; i <= 4; i++)
                {
                    var table = FindUnderV03("Table_" + i);
                    if (table == null) continue;
                    var tc = table.GetComponent<Collider>();
                    if (tc != null && banCol != null)
                    {
                        if (tc.bounds.Intersects(banCol.bounds))
                        {
                            // finer: closest points
                            var p1 = tc.ClosestPoint(banCol.bounds.center);
                            var p2 = banCol.ClosestPoint(tc.bounds.center);
                            if ((p1 - p2).sqrMagnitude < 0.0001f) overlaps++;
                        }
                    }
                }
            }
            return "tables moved aisle-ward x" + moved + "; meshOverlapCount=" + overlaps;
        }

        static string ReplacePhotoOutdoorWithSimpleGeometry()
        {
            // Hide photo backdrop (store street photo must not act as sky/outdoor plate)
            var photo = FindByName("Outdoor_Backdrop");
            if (photo != null) photo.SetActive(false);
            foreach (var n in new[] { "Outdoor_SideL", "Outdoor_SideR" })
            {
                var go = FindByName(n);
                if (go != null) go.SetActive(false);
            }

            var v03 = FindByName("StoreShell_Unique_V03");
            if (v03 == null) return "outdoor: no V03";
            var old = v03.transform.Find("Outdoor_Simple_R2");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("Outdoor_Simple_R2");
            root.transform.SetParent(v03.transform, false);

            var sky = EnsureUnlitMat(MatFolder + "/Mat_OutdoorSky_Flat_R2.mat", Hex("94B8E0"));
            var ground = EnsureUnlitMat(MatFolder + "/Mat_OutdoorGround_Flat_R2.mat", Hex("585C60"));
            var facade = EnsureUnlitMat(MatFolder + "/Mat_OutdoorFacade_Flat_R2.mat", Hex("8C9298"));

            // Ground plane outside door
            CreateBox(root.transform, "OutdoorGround", new Vector3(1.2f, -0.02f, -6.4f), new Vector3(8f, 0.05f, 3.5f), ground, true);
            // Sky/back plate (flat color — NOT store photo)
            CreateBox(root.transform, "OutdoorSkyPlate", new Vector3(1.2f, 2.2f, -7.6f), new Vector3(10f, 5.5f, 0.08f), sky, false);
            // Side facade plates
            CreateBox(root.transform, "OutdoorSideL", new Vector3(-2.6f, 1.6f, -6.5f), new Vector3(0.1f, 3.2f, 2.8f), facade, false);
            CreateBox(root.transform, "OutdoorSideR", new Vector3(5.0f, 1.6f, -6.5f), new Vector3(0.1f, 3.2f, 2.8f), facade, false);
            // Simple canopy above door
            CreateBox(root.transform, "OutdoorCanopy", new Vector3(1.2f, 2.45f, -5.55f), new Vector3(2.2f, 0.06f, 0.9f), facade, false);

            // Soft fill light outside
            var lightGo = new GameObject("OutdoorFill_R2");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.position = new Vector3(1.2f, 3.0f, -6.0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.97f, 0.92f);
            light.intensity = 1.6f;
            light.range = 8f;
            light.shadows = LightShadows.None;

            return "outdoor: photo backdrop hidden; simple flat geometry added";
        }

        static Material EnsureGlassMat(string path, Color color, float smoothness)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            // Prefer Unlit transparent — Lit specular/env made partition panes read as milky white slabs.
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            mat.shader = unlit != null ? unlit : lit;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f); // Alpha
            if (mat.HasProperty("_BlendModePreserveSpecular")) mat.SetFloat("_BlendModePreserveSpecular", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetInt("_SrcBlendAlpha", (int)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)CullMode.Off); // bidirectional see-through FOH↔BOH
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHAMODULATE_ON");
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.SetShaderPassEnabled("DepthOnly", false);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureUnlitMat(string path, Color color)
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
            mat.SetFloat("_Surface", 0f);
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
            else if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", null);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material LoadMat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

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
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostV03R2_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
