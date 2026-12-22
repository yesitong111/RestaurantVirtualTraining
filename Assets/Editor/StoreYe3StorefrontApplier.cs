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
    /// 见青 ye3：按 STORE-IMG-051/052 接入 Blender 玻璃门头；门外街面；禁方盒色块门头。
    /// 锁定设备 Transform/Collider/父子/FSM 不动；指纹须 ALL_UNCHANGED_OK。
    /// </summary>
    public static class StoreYe3StorefrontApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string FacadeFbx = "Assets/Art/Models/Store/Ye3_Storefront/Ye3_Storefront_Facade.fbx";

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

        [MenuItem("RestaurantVirtualTraining/Store/Ye3 Storefront Apply")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("Ye3Storefront");
            var before = CaptureProtected();

            report.AppendLine(StripYe2BoxStorefront());
            report.AppendLine(ReplaceFrontWithGlassShell());
            report.AppendLine(PlaceBlenderFacade());
            report.AppendLine(BuildUrbanStreetContext());
            report.AppendLine(AssignFacadeMaterials());
            report.AppendLine(FurnitureClearance());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static string StripYe2BoxStorefront()
        {
            var n = 0;
            foreach (var name in new[]
                     {
                         "Ye2_Storefront", "Outdoor_Plaza", "Outdoor_Road", "Outdoor_Sidewalk",
                         "Fascia", "Soffit", "SoffitEdge", "GlassSide_L", "GlassSide_R",
                         "Mullion_L", "Mullion_R", "SignLogo", "SignTextBar", "SignSubBar"
                     })
            {
                var go = FindByName(name);
                if (go != null) { Object.DestroyImmediate(go); n++; }
            }
            // Crosswalk leftovers under V04
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 != null)
            {
                var kill = new List<GameObject>();
                foreach (Transform t in v04.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("Crosswalk_") || t.name.StartsWith("FasciaSeam_")
                        || t.name.StartsWith("FarShop") || t.name == "FarCurb"
                        || t.name.StartsWith("Opp") || t.name.StartsWith("Planter")
                        || t.name.StartsWith("LampPost") || t.name == "HorizonStrip"
                        || t.name.StartsWith("SideBlock") || t.name == "RoadLine")
                        kill.Add(t.gameObject);
                }
                foreach (var g in kill) { if (g != null) { Object.DestroyImmediate(g); n++; } }
            }
            return "strip ye2 boxes x" + n;
        }

        static string ReplaceFrontWithGlassShell()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "front: no V04";

            // Hide solid wood front walls — door view must not be wood-hole-to-grass
            foreach (var n in new[] { "Wall_Front_L", "Wall_Front_R", "Wall_Front_Header" })
            {
                var t = v04.transform.Find(n);
                if (t != null) t.gameObject.SetActive(false);
            }

            // Keep thin door frames; recolor as aluminum
            var alum = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_Aluminum.mat",
                new Color(0.74f, 0.76f, 0.78f, 1f), 0.88f, 0.32f);
            foreach (var n in new[] { "DoorFrame_L", "DoorFrame_R", "DoorFrame_Top", "DoorThreshold" })
            {
                var t = v04.transform.Find(n);
                if (t == null) continue;
                var r = t.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = alum;
            }

            return "front: wood front walls hidden; door frames aluminum";
        }

        static string PlaceBlenderFacade()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "facade: no V04";

            var old = FindByName("Ye3_Storefront");
            if (old != null) Object.DestroyImmediate(old);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FacadeFbx);
            if (prefab == null) return "facade: MISS fbx " + FacadeFbx;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            // FBX may import as root with children; wrap
            var root = new GameObject("Ye3_Storefront");
            root.transform.SetParent(v04.transform, false);
            inst.transform.SetParent(root.transform, false);
            inst.name = "Ye3_Storefront_Facade";

            // Align: Blender origin = door threshold center. Unity door center x=1.2, threshold z≈-5.35 / wall z=-6.8
            // Place facade at door wall plane so glass sits at front opening
            float doorCx = 1.20f;
            float wallZ = -6.80f;
            root.transform.position = new Vector3(doorCx, 0f, wallZ);
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            // Remove FBX colliders that could hit gear (none near gear, but strip mesh colliders on thin glass)
            foreach (var col in root.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            // FBX axis maps Blender -Y street into +Z; drop inverted ground meshes (Unity street built separately)
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Road_Asphalt" || t.name == "Sidewalk_Tiles")
                    Object.DestroyImmediate(t.gameObject);
            }

            return "facade: Blender Ye3 placed at door wall";
        }

        static string BuildUrbanStreetContext()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "street: no V04";

            var pave = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_Sidewalk.mat",
                new Color(0.70f, 0.70f, 0.68f, 1f), 0f, 0.5f);
            var asphalt = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_Asphalt.mat",
                new Color(0.20f, 0.21f, 0.22f, 1f), 0f, 0.72f);
            var grey = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_UrbanGrey.mat",
                new Color(0.48f, 0.50f, 0.52f, 1f), 0.2f, 0.45f);
            var alum = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_Aluminum.mat",
                new Color(0.74f, 0.76f, 0.78f, 1f), 0.88f, 0.32f);
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");
            if (glass != null)
            {
                glass.SetColor("_BaseColor", new Color(0.75f, 0.85f, 0.90f, 0.22f));
                glass.SetFloat("_Surface", 1f);
                glass.SetOverrideTag("RenderType", "Transparent");
                glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                glass.SetInt("_ZWrite", 0);
                glass.renderQueue = (int)RenderQueue.Transparent;
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                EditorUtility.SetDirty(glass);
            }

            float doorCx = 1.20f;
            float doorZ = -5.35f;

            var ctx = new GameObject("Ye3_StreetContext");
            ctx.transform.SetParent(v04.transform, false);

            // Large plaza covering HDRI grass — urban paving, not thin board
            CreateBox(ctx.transform, "Plaza", new Vector3(doorCx, -0.04f, doorZ - 9f),
                new Vector3(36f, 0.12f, 22f), pave, false);
            CreateBox(ctx.transform, "Road", new Vector3(doorCx, 0.0f, doorZ - 6.5f),
                new Vector3(7.5f, 0.08f, 16f), asphalt, false);

            // Opposite street: continuous glass shop row with mullions (not one slab)
            float oppZ = doorZ - 12.5f;
            for (int i = -3; i <= 3; i++)
            {
                float x = doorCx + i * 2.6f;
                CreateBox(ctx.transform, "OppBay_" + i, new Vector3(x, 1.7f, oppZ),
                    new Vector3(2.4f, 3.4f, 0.9f), grey, false);
                if (glass != null)
                    CreateBox(ctx.transform, "OppGlass_" + i, new Vector3(x, 1.35f, oppZ + 0.48f),
                        new Vector3(1.9f, 2.2f, 0.05f), glass, false);
                CreateBox(ctx.transform, "OppMullion_" + i, new Vector3(x, 1.35f, oppZ + 0.52f),
                    new Vector3(0.05f, 2.25f, 0.06f), alum, false);
                CreateBox(ctx.transform, "OppHeader_" + i, new Vector3(x, 2.85f, oppZ + 0.5f),
                    new Vector3(2.3f, 0.45f, 0.12f), grey, false);
            }
            // Arcade canopy over opposite
            CreateBox(ctx.transform, "OppArcade", new Vector3(doorCx, 2.55f, oppZ + 1.0f),
                new Vector3(18f, 0.1f, 1.4f), grey, false);

            // Side neighbor masses (Luckin-context left/right, recessed so door looks down street)
            CreateBox(ctx.transform, "Neighbor_L", new Vector3(doorCx - 6.5f, 1.8f, doorZ - 1.2f),
                new Vector3(3.5f, 3.5f, 4.0f), grey, false);
            CreateBox(ctx.transform, "Neighbor_R", new Vector3(doorCx + 6.5f, 1.8f, doorZ - 1.2f),
                new Vector3(3.5f, 3.5f, 4.0f), grey, false);

            return "street: plaza+road+opp glass bays+neighbors";
        }

        static string AssignFacadeMaterials()
        {
            var root = FindByName("Ye3_Storefront");
            if (root == null) return "mats: no facade";

            var fascia = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_FasciaGrey.mat",
                new Color(0.55f, 0.57f, 0.58f, 1f), 0.28f, 0.38f);
            var alum = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_Aluminum.mat",
                new Color(0.74f, 0.76f, 0.78f, 1f), 0.88f, 0.32f);
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");
            var signW = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_SignWhite.mat",
                new Color(0.96f, 0.97f, 0.98f, 1f), 0.05f, 0.25f);
            var signG = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_SignGreen.mat",
                new Color(0.10f, 0.55f, 0.28f, 1f), 0.05f, 0.32f);
            var pave = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_Sidewalk.mat",
                new Color(0.70f, 0.70f, 0.68f, 1f), 0f, 0.5f);
            var asphalt = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_Asphalt.mat",
                new Color(0.20f, 0.21f, 0.22f, 1f), 0f, 0.72f);
            var soffit = EnsureMat("Assets/Art/Materials/Store/YeVeto/M_Ye3_Soffit.mat",
                new Color(0.62f, 0.63f, 0.64f, 1f), 0.15f, 0.42f);

            if (glass != null)
            {
                glass.SetColor("_BaseColor", new Color(0.78f, 0.88f, 0.92f, 0.18f));
                glass.SetFloat("_Smoothness", 0.9f);
                EditorUtility.SetDirty(glass);
            }

            int n = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var name = r.gameObject.name.ToLowerInvariant();
                Material m = null;
                if (name.Contains("glass") || name.Contains("doorleaf")) m = glass;
                else if (name.Contains("logo") && name.Contains("disk")) m = signG;
                else if (name.Contains("sign_g") || name.Contains("aframe") || name.Contains("subbar") || name.Contains("signdisk")) m = signG;
                else if (name.Contains("sign") || name.Contains("text") || name.Contains("mengzi") || name.Contains("logoicon") || name.Contains("soffitlight")) m = signW;
                else if (name.Contains("fascia")) m = fascia;
                else if (name.Contains("frame") || name.Contains("mullion") || name.Contains("handle") || name.Contains("alum") || name.Contains("pole") || name.Contains("table")) m = alum;
                else if (name.Contains("sidewalk") || name.Contains("pave")) m = pave;
                else if (name.Contains("road") || name.Contains("asphalt")) m = asphalt;
                else if (name.Contains("soffit") || name.Contains("arcade")) m = soffit;
                else if (name.Contains("thresh")) m = alum;
                if (m != null) { r.sharedMaterial = m; n++; }
            }
            return "mats: assigned x" + n;
        }

        static string FurnitureClearance()
        {
            var foh = FindByName("FOH_Dining_YeVeto");
            if (foh == null) return "clearance: no FOH";
            var sb = new StringBuilder("furniture-clearance: ");
            int hits = 0;
            Bounds B(Transform t)
            {
                Bounds b = default;
                bool h = false;
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    if (!h) { b = r.bounds; h = true; }
                    else b.Encapsulate(r.bounds);
                }
                return b;
            }
            bool Overlap(Bounds a, Bounds b)
            {
                var o = Vector3.Min(a.max, b.max) - Vector3.Max(a.min, b.min);
                return o.x > 0.01f && o.y > 0.01f && o.z > 0.01f;
            }
            var items = new List<Transform>();
            foreach (Transform c in foh.transform) items.Add(c);
            for (int i = 0; i < items.Count; i++)
            for (int j = i + 1; j < items.Count; j++)
            {
                if (Overlap(B(items[i]), B(items[j])))
                {
                    hits++;
                    sb.Append(items[i].name).Append("~").Append(items[j].name).Append("; ");
                }
            }
            // facade vs protected gear
            var facade = FindByName("Ye3_Storefront");
            if (facade != null)
            {
                Bounds fb = default;
                bool fh = false;
                foreach (var r in facade.GetComponentsInChildren<Renderer>())
                {
                    if (!fh) { fb = r.bounds; fh = true; }
                    else fb.Encapsulate(r.bounds);
                }
                foreach (var pn in ProtectedRoots)
                {
                    var go = FindByName(pn);
                    if (go == null) continue;
                    Bounds pb = default;
                    bool ph = false;
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!ph) { pb = r.bounds; ph = true; }
                        else pb.Encapsulate(r.bounds);
                    }
                    if (ph && fh && Overlap(fb, pb))
                    {
                        hits++;
                        sb.Append("facade~").Append(pn).Append("; ");
                    }
                }
            }
            if (hits == 0) sb.Append("OK");
            else sb.Append("HIT=").Append(hits);
            return sb.ToString();
        }

        static Material EnsureMat(string path, Color col, float metallic, float smooth)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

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
                "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostYe3_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
