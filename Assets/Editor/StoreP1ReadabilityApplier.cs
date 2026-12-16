#if UNITY_EDITOR
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// P1 readability: slogan TMP, ceiling lamps flush, outdoor arcade blocks,
    /// service counter prefab, hood/shelf placement. Does not rewrite state machines.
    /// </summary>
    public static class StoreP1ReadabilityApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string MatFolder = "Assets/Art/Materials/StoreShell_T48";

        [MenuItem("RestaurantVirtualTraining/Store/P1 Apply Readability Pass")]
        public static void ApplyFromMenu()
        {
            var msg = Apply();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("P1 Readability", msg, "OK");
        }

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("P1 Readability");

            report.AppendLine(FixSloganTmp());
            report.AppendLine(FlushCeilingLamps());
            report.AppendLine(BuildOutdoorArcade());
            report.AppendLine(PlaceServiceCounterVisual());
            report.AppendLine(TuneHoodAndShelf());
            report.AppendLine(RetuneLightboxTitles());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string FixSloganTmp()
        {
            var strip = GameObject.Find("SloganStrip");
            if (strip == null) return "slogan: missing";

            // Non-uniform parent scale caused TMP smear; use thin dark slab (no emission bloom).
            strip.transform.localScale = new Vector3(0.04f, 0.22f, 3.2f);
            var ren = strip.GetComponent<Renderer>();
            if (ren != null)
            {
                var dark = LoadMat($"{MatFolder}/Mat_DoorFrame.mat");
                if (dark != null) ren.sharedMaterial = dark;
            }

            var tmp = strip.GetComponentInChildren<TextMeshPro>(true);
            if (tmp == null) return "slogan: strip ok, TMP missing";

            tmp.transform.SetParent(strip.transform, false);
            tmp.transform.localPosition = new Vector3(-0.035f, 0f, 0f);
            tmp.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            tmp.transform.localScale = Vector3.one;
            tmp.fontSize = 2.2f;
            tmp.enableAutoSizing = false;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = new Vector2(3.0f, 0.30f);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP_MSYH_Dynamic.asset");
            if (font != null) tmp.font = font;
            tmp.color = new Color(1f, 0.92f, 0.75f, 1f);
            return "slogan: TMP unstretched; emission muted";
        }

        static string FlushCeilingLamps()
        {
            var root = GameObject.Find("CeilingLamps_V02");
            if (root == null) return "lamps: missing CeilingLamps_V02";
            int n = 0;
            foreach (Transform c in root.transform)
            {
                var p = c.position;
                // Unique ceiling underside ≈ 3.05; hang fixtures just below
                c.position = new Vector3(p.x, 2.98f, p.z);
                n++;
            }
            // Dim excess point lights from WarmStrip if overlapping
            var warm = GameObject.Find("WarmStripLights");
            if (warm != null)
            {
                foreach (var light in warm.GetComponentsInChildren<Light>(true))
                {
                    if (light.type != LightType.Point) continue;
                    light.intensity = Mathf.Min(light.intensity, 1.4f);
                    light.range = Mathf.Min(light.range, 3.2f);
                    light.shadows = LightShadows.None;
                }
            }
            return $"lamps: flushed n={n} y=2.98; warm strips softened";
        }

        static string BuildOutdoorArcade()
        {
            var outdoor = GameObject.Find("OutdoorShell_T51");
            if (outdoor == null) return "outdoor: missing";

            var old = outdoor.transform.Find("ArcadeGeometry_P1");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var arcade = new GameObject("ArcadeGeometry_P1");
            arcade.transform.SetParent(outdoor.transform, false);

            var frame = LoadMat($"{MatFolder}/Mat_DoorFrame.mat")
                        ?? LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");
            var wood = LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
            var ground = LoadMat($"{MatFolder}/Mat_OutdoorGround.mat")
                         ?? LoadMat("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat");

            // Simple arcade: 4 columns + canopy slab + threshold porch (not photo wall)
            float zCol = -3.55f;
            float[] xs = { -1.35f, -0.55f, 0.95f, 1.75f };
            foreach (var x in xs)
            {
                CreateBox(arcade.transform, $"Col_{x:F2}", new Vector3(x, 1.35f, zCol),
                    new Vector3(0.18f, 2.70f, 0.18f), frame, true);
            }
            CreateBox(arcade.transform, "Canopy", new Vector3(0.20f, 2.75f, -3.70f),
                new Vector3(3.60f, 0.10f, 1.20f), wood, false);
            CreateBox(arcade.transform, "PorchSlab", new Vector3(0.20f, 0.02f, -3.55f),
                new Vector3(2.40f, 0.06f, 1.00f), ground, true);

            // Push backdrop further so columns read in front
            var backdrop = outdoor.transform.Find("Outdoor_Backdrop");
            if (backdrop != null)
            {
                backdrop.position = new Vector3(0.20f, 1.70f, -6.20f);
                backdrop.localScale = new Vector3(10f, 3.8f, 1f);
            }
            var sideL = outdoor.transform.Find("Outdoor_SideL");
            var sideR = outdoor.transform.Find("Outdoor_SideR");
            if (sideL != null) sideL.position = new Vector3(-3.40f, 1.55f, -5.40f);
            if (sideR != null) sideR.position = new Vector3(3.80f, 1.55f, -5.40f);

            return "outdoor: arcade columns+canopy+porch; backdrop pushed";
        }

        static string PlaceServiceCounterVisual()
        {
            var unique = GameObject.Find("StoreShell_Unique_V02");
            if (unique == null) return "counter: no Unique shell";

            var old = unique.transform.Find("ServiceCounterVisual_P1");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Art/Models/Store/KitchenEquip_T47/StoreServiceCounter_3DA.prefab");
            if (prefab == null)
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Art/Models/Store/KitchenEquip_T47/StoreBarCounterModule_3DA.prefab");
            }
            if (prefab == null) return "counter: prefab missing";

            var root = new GameObject("ServiceCounterVisual_P1");
            root.transform.SetParent(unique.transform, false);
            // Along open-kitchen partition, guest side (aisle)
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            inst.name = "StoreServiceCounter";
            inst.transform.position = new Vector3(-0.85f, 0f, -1.20f);
            inst.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var rends = inst.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.x > 2.5f || b.size.z > 3.5f)
                    inst.transform.localScale = Vector3.one * 0.55f;
                // Prefab pivot often below floor — lift to sit on ground
                b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                inst.transform.position += new Vector3(0f, -b.min.y + 0.02f, 0f);
            }

            // Ensure ServingCounter cube stays render-off
            var serving = GameObject.Find("ServingCounter");
            if (serving != null)
                foreach (var r in serving.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;

            return "counter: StoreServiceCounter visual on aisle side";
        }

        static string TuneHoodAndShelf()
        {
            var hood = GameObject.Find("BOH_Hood_Commercial");
            var shelf = GameObject.Find("BOH_S2_WallShelf");
            int n = 0;
            if (hood != null)
            {
                // Above induction / ramen line toward BOH left
                hood.transform.position = new Vector3(-1.80f, 2.35f, 0.90f);
                hood.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                hood.transform.localScale = Vector3.one * 0.85f;
                n++;
            }
            if (shelf != null)
            {
                shelf.transform.position = new Vector3(-2.35f, 1.55f, 0.75f);
                shelf.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                n++;
            }

            // Ensure banquette/table still active along right wall
            var foh = GameObject.Find("Z_FOH_Dining");
            int active = 0;
            if (foh != null)
            {
                foreach (Transform c in foh.transform)
                    if (c.gameObject.activeInHierarchy) active++;
            }
            return $"hood/shelf tuned={n}; FOH activeChildren={active}";
        }

        static string RetuneLightboxTitles()
        {
            var root = GameObject.Find("MenuLightboxes");
            if (root == null) return "lightbox: missing";
            int n = 0;
            foreach (Transform box in root.transform)
            {
                if (!box.name.StartsWith("Lightbox_")) continue;
                var title = box.Find("Title");
                if (title == null) continue;
                var tmp = title.GetComponent<TextMeshPro>();
                if (tmp == null) continue;
                title.localScale = Vector3.one;
                tmp.fontSize = 1.8f;
                tmp.enableAutoSizing = false;
                tmp.rectTransform.sizeDelta = new Vector2(0.55f, 0.18f);
                // Soften panel lights that cause glass glare
                var pl = box.Find("PanelLight");
                if (pl != null)
                {
                    var light = pl.GetComponent<Light>();
                    if (light != null)
                    {
                        light.intensity = Mathf.Min(light.intensity, 1.2f);
                        light.range = Mathf.Min(light.range, 2.0f);
                        light.shadows = LightShadows.None;
                    }
                }
                n++;
            }
            return $"lightbox titles retuned n={n}";
        }

        static GameObject CreateBox(Transform parent, string name, Vector3 worldPos, Vector3 scale, Material mat, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;
            if (!withCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            var ren = go.GetComponent<Renderer>();
            if (ren != null && mat != null) ren.sharedMaterial = mat;
            return go;
        }

        static Material LoadMat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);
    }
}
#endif
