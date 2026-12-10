#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// Unlock BLOCKED visual items: 1k lightbox derivatives, outdoor+reflection, white-block mask.
    /// Derivatives only — never import WeChat originals.
    /// </summary>
    public static class StoreVisualUnlockBlockedApplier
    {
        const string MatFolder = "Assets/Art/Materials/StoreShell_T48";
        const string LightboxFolder = "Assets/Art/Textures/StoreShell_T48/Lightbox1k";
        const string OutdoorFolder = "Assets/Art/Textures/StoreShell_T48/Outdoor1k";
        static readonly string[] Titles = { "番茄肥牛", "三鲜米线", "老坛酸菜", "麻辣肥牛" };

        [MenuItem("RestaurantVirtualTraining/Store/Unlock BLOCKED Visuals (1k lightbox + outdoor)")]
        public static void ApplyFromMenu()
        {
            var msg = Apply();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("Unlock BLOCKED", msg, "OK");
        }

        public static string Apply()
        {
            ImportDerivativeTextures();
            int nLb = ApplyLightbox1k();
            int nOut = BuildOutdoorAndReflection();
            int nMask = MaskMoreWhiteBlocks();
            int nUi = TouchUiBackdrop();

            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"OK unlock: lightbox={nLb} outdoor={nOut} mask={nMask} ui={nUi}";
        }

        static void ImportDerivativeTextures()
        {
            if (Directory.Exists(LightboxFolder))
            {
                foreach (var f in Directory.GetFiles(LightboxFolder, "*.png"))
                {
                    var rel = f.Replace("\\", "/");
                    if (rel.Contains("Assets/")) rel = rel.Substring(rel.IndexOf("Assets/"));
                    AssetDatabase.ImportAsset(rel);
                    var ti = AssetImporter.GetAtPath(rel) as TextureImporter;
                    if (ti == null) continue;
                    ti.sRGBTexture = true;
                    ti.mipmapEnabled = true;
                    ti.maxTextureSize = 2048;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                }
            }
            if (Directory.Exists(OutdoorFolder))
            {
                foreach (var f in Directory.GetFiles(OutdoorFolder, "*.jpg"))
                {
                    var rel = f.Replace("\\", "/");
                    if (rel.Contains("Assets/")) rel = rel.Substring(rel.IndexOf("Assets/"));
                    AssetDatabase.ImportAsset(rel);
                    var ti = AssetImporter.GetAtPath(rel) as TextureImporter;
                    if (ti == null) continue;
                    ti.sRGBTexture = true;
                    ti.mipmapEnabled = true;
                    ti.maxTextureSize = 2048;
                    ti.SaveAndReimport();
                }
            }
            AssetDatabase.Refresh();
        }

        static int ApplyLightbox1k()
        {
            var root = GameObject.Find("MenuLightboxes");
            if (root == null)
            {
                var shell = GameObject.Find("StoreShell_T48");
                root = shell ? shell.transform.Find("MenuLightboxes")?.gameObject : null;
            }
            if (root == null) return 0;

            int n = 0;
            for (int i = 0; i < 4; i++)
            {
                Transform box = null;
                foreach (Transform c in root.transform)
                {
                    if (c.name.StartsWith($"Lightbox_{i}_")) { box = c; break; }
                }
                if (box == null) continue;
                var panel = box.Find("Panel");
                if (panel == null) continue;

                var texName = $"LightboxDish_{i}_{Titles[i]}.png";
                var texPath = $"{LightboxFolder}/{texName}";
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (tex == null)
                {
                    // fallback any LightboxDish_i_*.png
                    var matches = Directory.GetFiles(LightboxFolder, $"LightboxDish_{i}_*.png");
                    if (matches.Length > 0)
                    {
                        var rel = matches[0].Replace("\\", "/");
                        rel = rel.Substring(rel.IndexOf("Assets/"));
                        tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rel);
                    }
                }
                if (tex == null) continue;

                var matPath = $"{MatFolder}/Mat_MenuCard_{i}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                if (mat == null)
                {
                    mat = new Material(lit);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.shader = lit;
                mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 0.2f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.45f, 0.38f, 0.28f));
                mat.SetTexture("_EmissionMap", tex);
                EditorUtility.SetDirty(mat);

                // Ensure thin cube panel aisle-side of frame
                var frame = box.Find("Frame");
                panel.localRotation = Quaternion.identity;
                panel.localScale = new Vector3(0.58f, 0.76f, 0.025f);
                if (frame != null)
                    panel.position = new Vector3(frame.position.x + 0.06f, box.position.y + 0.02f, box.position.z);
                panel.GetComponent<Renderer>().sharedMaterial = mat;

                var title = box.Find("Title")?.GetComponent<TMP_Text>();
                if (title != null)
                {
                    title.text = Titles[i];
                    title.color = Hex("F4F0E8");
                    var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP_MSYH_Dynamic.asset");
                    if (font != null) title.font = font;
                }
                n++;
            }
            return n;
        }

        static int BuildOutdoorAndReflection()
        {
            var shell = GameObject.Find("StoreShell_T48");
            if (shell == null)
            {
                shell = new GameObject("StoreShell_T48");
                var parent = GameObject.Find("StoreRestore_Root");
                if (parent) shell.transform.SetParent(parent.transform, true);
            }

            var existing = shell.transform.Find("OutdoorShell_T51");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var outdoor = new GameObject("OutdoorShell_T51");
            outdoor.transform.SetParent(shell.transform, false);

            var streetTex = LoadOutdoorTex("Outdoor_Street_F001.jpg");
            var entranceTex = LoadOutdoorTex("Outdoor_Entrance_F005.jpg");
            var diningTex = LoadOutdoorTex("Outdoor_Dining_F003.jpg");

            // Backdrop beyond front door (door at z≈-3.06). Quad normals face -Z by default;
            // rotate 180 so they face the store and are visible when looking out (-Z).
            CreateOutdoorQuad(outdoor.transform, "Outdoor_Backdrop",
                new Vector3(0.2f, 1.6f, -5.2f), Quaternion.Euler(0f, 180f, 0f),
                new Vector3(9f, 3.6f, 1f), streetTex ?? entranceTex, Hex("A8B8C4"));

            CreateOutdoorQuad(outdoor.transform, "Outdoor_SideL",
                new Vector3(-3.2f, 1.5f, -4.8f), Quaternion.Euler(0f, 215f, 0f),
                new Vector3(4.5f, 3.0f, 1f), diningTex ?? streetTex, Hex("9AA8B0"));
            CreateOutdoorQuad(outdoor.transform, "Outdoor_SideR",
                new Vector3(3.6f, 1.5f, -4.8f), Quaternion.Euler(0f, 145f, 0f),
                new Vector3(4.5f, 3.0f, 1f), entranceTex ?? streetTex, Hex("9AA8B0"));

            // Ground plane outside
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Outdoor_Ground";
            ground.transform.SetParent(outdoor.transform, false);
            ground.transform.position = new Vector3(0.5f, -0.01f, -5.5f);
            ground.transform.localScale = new Vector3(1.6f, 1f, 1.0f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.GetComponent<Renderer>().sharedMaterial = EnsureLit("Mat_OutdoorGround", Hex("5A5E62"), 0f, 0.35f);

            // Soft sun-ish directional for outdoor bounce into glass
            var sunGo = new GameObject("Outdoor_FillLight");
            sunGo.transform.SetParent(outdoor.transform, false);
            sunGo.transform.position = new Vector3(0.2f, 3.2f, -4.5f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Point;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 2.4f;
            sun.range = 8f;
            sun.shadows = LightShadows.Soft;

            // Reflection probe at entrance looking outward/inward blend
            var probeGo = new GameObject("ReflectionProbe_Entrance");
            probeGo.transform.SetParent(outdoor.transform, false);
            probeGo.transform.position = new Vector3(0.2f, 1.55f, -3.2f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.size = new Vector3(6f, 3.2f, 5f);
            probe.center = new Vector3(0f, 0f, -0.4f);
            probe.intensity = 0.85f;
            probe.boxProjection = true;
            probe.RenderProbe();

            // Improve door glass: transparent Lit + higher smoothness for reflections
            ImproveGlassForReflection();
            return 5;
        }

        static void ImproveGlassForReflection()
        {
            var path = $"{MatFolder}/Mat_DoorGlass.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) return;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null) mat.shader = lit;
            mat.SetFloat("_Surface", 1f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", new Color(0.7f, 0.82f, 0.9f, 0.2f));
            mat.SetFloat("_Metallic", 0.05f);
            mat.SetFloat("_Smoothness", 0.95f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 1f);
            EditorUtility.SetDirty(mat);

            foreach (var name in new[] { "DoorLeaf_L", "DoorLeaf_R" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                var r = go.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mat;
            }
        }

        static void CreateOutdoorQuad(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Texture2D tex, Color fallback)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var mat = EnsureUnlitTex($"Mat_{name}", tex, fallback);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static Texture2D LoadOutdoorTex(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{OutdoorFolder}/{fileName}");
        }

        static int MaskMoreWhiteBlocks()
        {
            int n = 0;
            // Keep fridge double off
            var fridge = GameObject.Find("BOH_I_FridgeDouble");
            if (fridge != null && fridge.activeSelf) { fridge.SetActive(false); n++; }

            var scale = GameObject.Find("ScaleReference_Human");
            if (scale != null)
            {
                foreach (var r in scale.GetComponentsInChildren<Renderer>())
                {
                    if (r.enabled) { r.enabled = false; n++; }
                }
            }

            // Tone down overbright untextured large renderers in store restore
            var cream = EnsureLit("Mat_CounterCreamTone", Hex("D2C8B8"), 0f, 0.28f);
            var steel = EnsureLit("Mat_CounterSteelTone", Hex("7E868C"), 0.45f, 0.55f);
            var wood = EnsureLit("Mat_CounterWoodFace", Hex("4E382C"), 0f, 0.32f);

            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || r.sharedMaterial == null) continue;
                if (r.transform.root.name != "StoreRestore_Root" && r.transform.root.name != "KitchenEnvironment")
                    continue;
                var m = r.sharedMaterial;
                bool noTex = !m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap") == null;
                if (!noTex) continue;
                var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                float vol = r.bounds.size.x * r.bounds.size.y * r.bounds.size.z;
                if (lum < 0.82f || vol < 0.15f) continue;
                // skip lights / glass / outdoor
                if (r.name.Contains("Outdoor") || r.name.Contains("DoorLeaf") || r.name.Contains("Lightbox"))
                    continue;
                if (m.name.Contains("carcass") || lum > 0.92f)
                {
                    r.sharedMaterial = cream; n++;
                }
                else if (m.name.Contains("dark") || m.name.ToLower().Contains("wood"))
                {
                    r.sharedMaterial = wood; n++;
                }
                else
                {
                    r.sharedMaterial = steel; n++;
                }
            }

            // Soften door header brightness
            var header = GameObject.Find("Wall_Front_DoorHeader");
            if (header != null)
            {
                var r = header.GetComponent<Renderer>();
                if (r != null)
                {
                    var mat = new Material(r.sharedMaterial);
                    if (mat.HasProperty("_BaseColor"))
                        mat.SetColor("_BaseColor", new Color(0.78f, 0.74f, 0.68f, 1f));
                    r.sharedMaterial = mat;
                    n++;
                }
            }
            return n;
        }

        static int TouchUiBackdrop()
        {
            // Prefer outdoor/dining derivative as main menu backdrop if present
            var dining = AssetDatabase.LoadAssetAtPath<Texture2D>($"{OutdoorFolder}/Outdoor_Dining_F003.jpg");
            if (dining == null) return 0;
            var path = "Assets/Art/UI/Backgrounds/UI_StoreDiningBackdrop.jpg";
            // Don't overwrite with binary here; just assign sprite if already imported
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var canvas = GameObject.Find("TrainingUI_Canvas");
            if (canvas == null) return 0;
            var bd = canvas.transform.Find("Panel_MainMenu/KitchenBackdrop");
            if (bd == null) return 0;
            var img = bd.GetComponent<Image>();
            if (img == null) return 0;
            if (sprite != null) { img.sprite = sprite; img.color = Color.white; return 1; }
            return 0;
        }

        static Material EnsureUnlitTex(string name, Texture2D tex, Color fallback)
        {
            Directory.CreateDirectory(MatFolder);
            var path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(unlit != null ? unlit : Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (unlit != null) mat.shader = unlit;
            if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tex != null ? Color.white : fallback);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureLit(string name, Color color, float metallic, float smooth)
        {
            Directory.CreateDirectory(MatFolder);
            var path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }
}
#endif
