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
    /// 见青 ye4：修正招牌汉字「蒙自源」贴图；按视频重做门外街景（人行道+不同门面）；禁复制灰盒/草地马路。
    /// 设备 Transform/Collider/父子/FSM 不动；指纹须 ALL_UNCHANGED_OK。
    /// </summary>
    public static class StoreYe4OutdoorApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
        const string StreetFbx = "Assets/Art/Models/Store/Ye4_Outdoor/Ye4_Outdoor_Street.fbx";
        const string TexSign = "Assets/Art/Textures/Store/Ye4/Sign_Mengziyuan_White.png";
        const string TexLogo = "Assets/Art/Textures/Store/Ye4/Sign_LogoGreen.png";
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

        [MenuItem("RestaurantVirtualTraining/Store/Ye4 Outdoor Apply")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            AssetDatabase.Refresh();
            ConfigureTextureImport(TexSign, true);
            ConfigureTextureImport(TexLogo, true);
            ConfigureTextureImport(TexPave, false);
            ConfigureTextureImport(TexAsphalt, false);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var report = new StringBuilder();
            report.AppendLine("Ye4Outdoor");
            var before = CaptureProtected();

            report.AppendLine(StripYe3StreetAndBadSign());
            report.AppendLine(FixSkyNoGrass());
            report.AppendLine(FixSignTextures());
            report.AppendLine(PlaceBlenderStreet());
            report.AppendLine(BuildFallbackStreetIfNeeded());
            report.AppendLine(AssignStreetMaterials());

            var after = CaptureProtected();
            report.AppendLine(CompareProtected(before, after));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved");
            return report.ToString();
        }

        static void ConfigureTextureImport(string path, bool alpha)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = alpha;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.SaveAndReimport();
        }

        static string StripYe3StreetAndBadSign()
        {
            int n = 0;
            // Destroy by scan — FindByName alone missed Ye3_StreetContext in ye3 residual
            var killRoots = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                var name = t.name;
                if (name == "Ye3_StreetContext" || name == "Ye4_Outdoor" || name == "Ye4_StreetContext"
                    || name == "Ye4_SignFix")
                    killRoots.Add(t.gameObject);
                else if (name.StartsWith("OppBay_") || name.StartsWith("OppGlass_")
                         || name.StartsWith("OppMullion_") || name.StartsWith("OppHeader_")
                         || name == "OppArcade")
                    killRoots.Add(t.gameObject);
            }
            foreach (var g in killRoots)
            {
                if (g != null) { Object.DestroyImmediate(g); n++; }
            }

            var facade = FindByName("Ye3_Storefront");
            if (facade != null)
            {
                var kill = new List<GameObject>();
                foreach (var t in facade.GetComponentsInChildren<Transform>(true))
                {
                    var ln = t.name.ToLowerInvariant();
                    if (ln.Contains("sign_text") || ln.Contains("mengziyuan")
                        || ln == "sign_logodisk" || ln == "sign_logoicon" || ln == "sign_subbar"
                        || ln.Contains("sign_logoplane") || ln.Contains("sign_textplane")
                        || ln.Contains("sign_fasciaplate") || ln == "ye4_signfix")
                        kill.Add(t.gameObject);
                    // hide ye3 solid fascia — replaced by 蒙自源 plate
                    if (t.name == "Fascia_Panel" || t.name.StartsWith("Fascia_Seam"))
                        t.gameObject.SetActive(false);
                }
                foreach (var g in kill)
                {
                    if (g != null) { Object.DestroyImmediate(g); n++; }
                }
            }
            return "strip ye3 street/bad sign x" + n;
        }

        static string FixSkyNoGrass()
        {
            // HDRI horizon grass → force grey ground / procedural fallback
            var sky = RenderSettings.skybox;
            if (sky != null)
            {
                if (sky.HasProperty("_GroundColor"))
                    sky.SetColor("_GroundColor", new Color(0.28f, 0.29f, 0.30f));
                if (sky.HasProperty("_Tint"))
                    sky.SetColor("_Tint", new Color(0.78f, 0.80f, 0.84f));
                EditorUtility.SetDirty(sky);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.76f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.56f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.33f, 0.34f);
            return "sky: ground grey (no grass horizon)";
        }

        static string FixSignTextures()
        {
            var facade = FindByName("Ye3_Storefront");
            if (facade == null) return "sign: no Ye3_Storefront";

            var signRoot = new GameObject("Ye4_SignFix");
            signRoot.transform.SetParent(facade.transform, false);

            // Opaque fascia plate「蒙自源」+ green logo (STORE-IMG-051/052). Dual face for in/out.
            const string PlateTex = "Assets/Art/Textures/Store/Ye4/Sign_FasciaPlate.png";
            ConfigureTextureImport(PlateTex, true);
            var plateMat = MakeUnlitTexMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_FasciaPlate.mat", PlateTex);

            void Face(string name, Vector3 pos, Vector3 euler, Vector3 scale)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = name;
                box.transform.SetParent(signRoot.transform, false);
                Object.DestroyImmediate(box.GetComponent<Collider>());
                box.transform.position = pos;
                box.transform.rotation = Quaternion.Euler(euler);
                box.transform.localScale = scale;
                box.GetComponent<Renderer>().sharedMaterial = plateMat;
            }

            Face("Sign_FasciaPlate_Outdoor", new Vector3(1.20f, 2.70f, -6.90f),
                new Vector3(0f, 0f, 180f), new Vector3(6.8f, 0.72f, 0.04f));
            Face("Sign_FasciaPlate_Indoor", new Vector3(1.20f, 2.70f, -6.78f),
                new Vector3(0f, 180f, 180f), new Vector3(6.8f, 0.72f, 0.04f));

            return "sign: dual-face 蒙自源 fascia plate";
        }

        static Material MakeUnlitTexMat(string matPath, string texPath)
        {
            EnsureFolder(Path.GetDirectoryName(matPath).Replace('\\', '/'));
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, matPath);
            }
            else m.shader = shader;
            m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return m;
        }

        static string PlaceBlenderStreet()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "street-fbx: no V04";

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StreetFbx);
            if (prefab == null) return "street-fbx: MISS " + StreetFbx;

            var root = new GameObject("Ye4_Outdoor");
            root.transform.SetParent(v04.transform, false);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(root.transform, false);
            inst.name = "Ye4_Outdoor_Street";

            float doorCx = 1.20f;
            float wallZ = -6.80f;
            // Blender -Y street → FBX often lands +Z; rotate 180 so street faces outdoor -Z
            root.transform.position = new Vector3(doorCx, 0f, wallZ);
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            root.transform.localScale = Vector3.one;

            foreach (var col in root.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            // Own facade duplicate from FBX would stack; keep only Street children if present
            // Hide Ye4_Facade under FBX (sign already fixed on Ye3); keep Ye4_Street + ground
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Ye4_Facade" || t.name.StartsWith("Glass_Fixed") || t.name.StartsWith("Frame_")
                    || t.name == "Fascia_Panel" || t.name.StartsWith("Fascia_Seam")
                    || t.name.StartsWith("Arcade_") || t.name == "AFrame_Face"
                    || t.name == "Sign_LogoPlane" || t.name == "Sign_TextPlane")
                {
                    // Keep textured sign planes from FBX disabled — Unity SignFix is authoritative
                    if (t.name == "Sign_LogoPlane" || t.name == "Sign_TextPlane" || t.name == "Ye4_Facade"
                        || t.name == "Fascia_Panel" || t.name.StartsWith("Fascia_Seam")
                        || t.name.StartsWith("Glass_") || t.name.StartsWith("Frame_")
                        || t.name.StartsWith("Arcade_") || t.name == "AFrame_Face")
                        t.gameObject.SetActive(false);
                }
            }

            return "street-fbx: placed rotated 180 at door wall";
        }

        static string BuildFallbackStreetIfNeeded()
        {
            var v04 = FindByName("StoreShell_Unique_V04");
            if (v04 == null) return "street-unity: no V04";

            // Blender FBX is imported for provenance; axis is unreliable for street, so
            // hide FBX street meshes and place axis-correct Unity street matching Blender design.
            var fbx = FindByName("Ye4_Outdoor");
            if (fbx != null)
            {
                foreach (var t in fbx.GetComponentsInChildren<Transform>(true))
                {
                    var n = t.name;
                    if (n.StartsWith("Opp_") || n.StartsWith("Sidewalk_") || n.StartsWith("Road_")
                        || n == "Ground_Cover" || n.StartsWith("Neighbor_") || n.StartsWith("Skyline_")
                        || n == "Ye4_Street" || n == "Ye4_Outdoor_Root")
                        t.gameObject.SetActive(false);
                }
            }

            var pave = TexturedMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_Sidewalk.mat", TexPave,
                new Color(0.72f, 0.72f, 0.70f), 0f, 0.55f);
            var asphalt = TexturedMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_Asphalt.mat", TexAsphalt,
                new Color(0.22f, 0.23f, 0.24f), 0f, 0.75f);
            var white = EnsureColorMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_White.mat",
                new Color(0.90f, 0.91f, 0.92f), 0.05f, 0.4f);
            var blue = EnsureColorMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_LuckinBlue.mat",
                new Color(0.12f, 0.35f, 0.72f), 0.1f, 0.35f);
            var brick = EnsureColorMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_Brick.mat",
                new Color(0.55f, 0.38f, 0.32f), 0f, 0.55f);
            var cream = EnsureColorMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_Cream.mat",
                new Color(0.82f, 0.78f, 0.70f), 0.05f, 0.45f);
            var dark = EnsureColorMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_DarkShop.mat",
                new Color(0.28f, 0.30f, 0.32f), 0.15f, 0.4f);
            var wood = EnsureColorMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_Wood.mat",
                new Color(0.45f, 0.32f, 0.22f), 0f, 0.5f);
            var green = EnsureColorMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_SignGreen.mat",
                new Color(0.10f, 0.55f, 0.28f), 0.05f, 0.3f);
            var glass = LoadMat("Assets/Art/Materials/StoreShell_T48/Mat_DoorGlass.mat");
            if (glass != null)
            {
                glass.SetColor("_BaseColor", new Color(0.75f, 0.85f, 0.90f, 0.22f));
                EditorUtility.SetDirty(glass);
            }

            var old = FindByName("Ye4_StreetContext");
            if (old != null) Object.DestroyImmediate(old);

            float doorCx = 1.20f;
            float doorZ = -5.35f;
            var ctx = new GameObject("Ye4_StreetContext");
            ctx.transform.SetParent(v04.transform, false);

            // Always: sidewalk + asphalt + huge cover (kill HDRI grass) in Unity -Z
            CreateBox(ctx.transform, "Sidewalk_Near", new Vector3(doorCx, 0.01f, doorZ - 1.4f),
                new Vector3(16f, 0.06f, 3.2f), pave, false);
            CreateBox(ctx.transform, "Road", new Vector3(doorCx, -0.02f, doorZ - 7.5f),
                new Vector3(18f, 0.08f, 9f), asphalt, false);
            CreateBox(ctx.transform, "Sidewalk_Far", new Vector3(doorCx, 0.01f, doorZ - 13.5f),
                new Vector3(26f, 0.06f, 3.0f), pave, false);
            CreateBox(ctx.transform, "Ground_Cover", new Vector3(doorCx, -0.08f, doorZ - 20f),
                new Vector3(90f, 0.12f, 55f), asphalt, false);

            // Distinct opposite shops — Blender design, Unity -Z placement (no identical clones)
            float oppZ = doorZ - 14.5f;
            PlaceShop(ctx.transform, "Opp_CafeBlue", doorCx - 9.0f, oppZ, 3.6f, 3.6f, 1.4f, white, blue, glass, true, 3, 1);
            PlaceShop(ctx.transform, "Opp_RetailBrick", doorCx - 5.0f, oppZ, 3.2f, 3.2f, 1.6f, brick, cream, glass, false, 2, 2);
            PlaceShop(ctx.transform, "Opp_ClinicWhite", doorCx - 1.4f, oppZ, 3.8f, 4.0f, 1.3f, white, dark, glass, true, 4, 1);
            PlaceShop(ctx.transform, "Opp_BoutiqueWood", doorCx + 2.6f, oppZ, 2.8f, 3.0f, 1.5f, wood, cream, glass, false, 1, 1);
            PlaceShop(ctx.transform, "Opp_PharmacyGrey", doorCx + 6.2f, oppZ, 3.5f, 3.5f, 1.7f, dark, green, glass, true, 2, 1);
            PlaceShop(ctx.transform, "Opp_BakeryCream", doorCx + 10.0f, oppZ, 3.0f, 2.9f, 1.4f, cream, brick, glass, false, 3, 1);

            CreateBox(ctx.transform, "Neighbor_L_Body", new Vector3(doorCx - 6.6f, 1.7f, doorZ - 0.4f),
                new Vector3(3.0f, 3.4f, 4.2f), white, false);
            CreateBox(ctx.transform, "Neighbor_L_Fascia", new Vector3(doorCx - 6.6f, 2.95f, doorZ - 2.45f),
                new Vector3(2.9f, 0.5f, 0.1f), blue, false);
            if (glass != null)
                CreateBox(ctx.transform, "Neighbor_L_Glass", new Vector3(doorCx - 6.6f, 1.3f, doorZ - 2.5f),
                    new Vector3(2.5f, 2.2f, 0.05f), glass, false);
            CreateBox(ctx.transform, "Neighbor_R_Body", new Vector3(doorCx + 6.6f, 1.7f, doorZ - 0.4f),
                new Vector3(3.0f, 3.4f, 4.2f), cream, false);
            CreateBox(ctx.transform, "Neighbor_R_Fascia", new Vector3(doorCx + 6.6f, 2.95f, doorZ - 2.45f),
                new Vector3(2.9f, 0.5f, 0.1f), wood, false);
            if (glass != null)
                CreateBox(ctx.transform, "Neighbor_R_Glass", new Vector3(doorCx + 6.6f, 1.3f, doorZ - 2.5f),
                    new Vector3(2.5f, 2.2f, 0.05f), glass, false);
            CreateBox(ctx.transform, "Skyline_A", new Vector3(doorCx - 18f, 6f, doorZ - 28f),
                new Vector3(8f, 12f, 6f), dark, false);
            CreateBox(ctx.transform, "Skyline_B", new Vector3(doorCx - 4f, 8f, doorZ - 30f),
                new Vector3(10f, 16f, 7f), white, false);
            CreateBox(ctx.transform, "Skyline_C", new Vector3(doorCx + 14f, 5f, doorZ - 29f),
                new Vector3(9f, 10f, 5f), cream, false);
            // Continuous far wall — block HDRI grass gaps
            CreateBox(ctx.transform, "Horizon_Wall", new Vector3(doorCx, 5f, doorZ - 22.5f),
                new Vector3(70f, 12f, 2f), dark, false);
            CreateBox(ctx.transform, "Horizon_Wall2", new Vector3(doorCx, 8f, doorZ - 26.5f),
                new Vector3(90f, 18f, 4f), white, false);
            CreateBox(ctx.transform, "Ground_Cover2", new Vector3(doorCx, -0.05f, doorZ - 24.5f),
                new Vector3(120f, 0.2f, 80f), asphalt, false);

            return "street-unity: sidewalk+road+6 distinct opp shops+neighbors+horizon cover";
        }

        static void PlaceShop(Transform parent, string name, float x, float z, float width, float height, float depth,
            Material body, Material fascia, Material glass, bool awning, int cols, int rows)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            CreateBox(root.transform, name + "_Body", new Vector3(x, height * 0.5f, z),
                new Vector3(width, height, depth), body, false);
            CreateBox(root.transform, name + "_Fascia", new Vector3(x, height - 0.28f, z + depth * 0.5f + 0.02f),
                new Vector3(width - 0.1f, 0.5f, 0.08f), fascia, false);

            float ww = (width - 0.35f) / Mathf.Max(cols, 1);
            float wh = (height - 1.0f) / Mathf.Max(rows, 1);
            for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
            {
                float wx = x - width * 0.5f + 0.25f + ww * (c + 0.5f);
                float wy = 0.55f + wh * (r + 0.5f);
                if (glass != null)
                    CreateBox(root.transform, name + "_Win_" + c + "_" + r,
                        new Vector3(wx, wy, z + depth * 0.5f + 0.03f),
                        new Vector3(ww * 0.78f, wh * 0.72f, 0.04f), glass, false);
            }

            if (awning)
                CreateBox(root.transform, name + "_Awning",
                    new Vector3(x, height - 0.75f, z + depth * 0.5f + 0.55f),
                    new Vector3(width * 0.9f, 0.06f, 0.9f), fascia, false);

            CreateBox(root.transform, name + "_Door",
                new Vector3(x + width * 0.18f, 1.05f, z + depth * 0.5f + 0.04f),
                new Vector3(0.85f, 2.05f, 0.05f), fascia, false);
        }

        static string AssignStreetMaterials()
        {
            var root = FindByName("Ye4_Outdoor");
            if (root == null) return "mats: no Ye4_Outdoor fbx root";

            var pave = TexturedMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_Sidewalk.mat", TexPave,
                new Color(0.72f, 0.72f, 0.70f), 0f, 0.55f);
            var asphalt = TexturedMat("Assets/Art/Materials/Store/YeVeto/M_Ye4_Asphalt.mat", TexAsphalt,
                new Color(0.22f, 0.23f, 0.24f), 0f, 0.75f);
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var name = r.gameObject.name.ToLowerInvariant();
                if (name.Contains("sidewalk") || name.Contains("pave")) { r.sharedMaterial = pave; n++; }
                else if (name.Contains("road") || name.Contains("asphalt") || name.Contains("ground_cover"))
                { r.sharedMaterial = asphalt; n++; }
            }
            return "mats: street tex x" + n;
        }

        static Material TexturedMat(string path, string texPath, Color fallback, float metallic, float smooth)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", fallback);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material EnsureColorMat(string path, Color col, float metallic, float smooth)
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
                "../ProjectManagement/Git/SceneSnapshots/ProtectedEquipment_PostYe4_Verify.txt"));
            File.WriteAllText(path, sb + "\n", new UTF8Encoding(false));
            return sb.ToString();
        }
    }
}
#endif
