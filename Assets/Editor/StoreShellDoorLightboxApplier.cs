#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// T-48/T-49：入口玻璃门 + 柜台四联灯箱 + 暖色灯带（不改培训 FSM）。
    /// </summary>
    public static class StoreShellDoorLightboxApplier
    {
        const string RootName = "StoreShell_T48";
        const string MatFolder = "Assets/Art/Materials/StoreShell_T48";

        [MenuItem("RestaurantVirtualTraining/Store/Apply Door + Lightbox (T-48/49)")]
        public static void ApplyFromMenu()
        {
            var msg = Apply();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("T-48/49 Shell", msg, "OK");
        }

        public static string Apply()
        {
            EnsureFolders();
            var glass = EnsureMaterial("Mat_DoorGlass", new Color(0.78f, 0.88f, 0.92f, 0.28f), 0f, 0.95f, true);
            var frame = EnsureMaterial("Mat_DoorFrame", Hex("2A3236"), 0.15f, 0.45f, false);
            var brand = EnsureMaterial("Mat_DoorBrandBar", Hex("C75A3A"), 0f, 0.35f, false);
            var lightboxBase = EnsureMaterial("Mat_LightboxPanel", Hex("F4F0E8"), 0f, 0.55f, false);
            var trim = EnsureMaterial("Mat_LightboxTrim", Hex("3A3330"), 0.05f, 0.35f, false);
            var emissionWarm = EnsureEmissivePanel("Mat_LightboxEmission", Hex("FFF8EC"), new Color(3.5f, 2.8f, 1.8f));

            var existing = GameObject.Find(RootName);
            if (existing != null) Object.DestroyImmediate(existing);

            var root = new GameObject(RootName);
            var parent = GameObject.Find("StoreRestore_Root");
            if (parent != null) root.transform.SetParent(parent.transform, true);

            BuildEntranceDoors(root.transform, glass, frame, brand);
            BuildMenuLightboxes(root.transform, lightboxBase, trim, emissionWarm);
            BuildWarmStripLights(root.transform);
            SoftenEnvMaterials();
            BoostWarmLighting();

            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "OK: door + lightbox + strip lights applied";
        }

        static void BuildEntranceDoors(Transform root, Material glass, Material frame, Material brand)
        {
            // Opening: x -0.50..0.90 (w=1.40, center 0.20), z≈-3.06, height to ~2.20
            var doorRoot = new GameObject("EntranceDoors");
            doorRoot.transform.SetParent(root, false);
            doorRoot.transform.position = new Vector3(0.20f, 0f, -3.06f);

            float gapW = 1.36f;
            float doorH = 2.15f;
            float leafW = gapW * 0.5f - 0.02f;

            CreateBox(doorRoot.transform, "Frame_Left", new Vector3(-gapW * 0.5f - 0.03f, doorH * 0.5f, 0f),
                new Vector3(0.06f, doorH, 0.08f), frame);
            CreateBox(doorRoot.transform, "Frame_Right", new Vector3(gapW * 0.5f + 0.03f, doorH * 0.5f, 0f),
                new Vector3(0.06f, doorH, 0.08f), frame);
            CreateBox(doorRoot.transform, "Frame_Top", new Vector3(0f, doorH + 0.03f, 0f),
                new Vector3(gapW + 0.12f, 0.06f, 0.08f), frame);
            CreateBox(doorRoot.transform, "Threshold", new Vector3(0f, 0.02f, 0.02f),
                new Vector3(gapW + 0.08f, 0.04f, 0.12f), frame);

            // Left / right glass leaves (slightly ajar for readability)
            var left = CreateBox(doorRoot.transform, "DoorLeaf_L", new Vector3(-leafW * 0.5f - 0.01f, doorH * 0.5f, -0.01f),
                new Vector3(leafW, doorH - 0.08f, 0.03f), glass);
            left.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            var right = CreateBox(doorRoot.transform, "DoorLeaf_R", new Vector3(leafW * 0.5f + 0.01f, doorH * 0.5f, -0.01f),
                new Vector3(leafW, doorH - 0.08f, 0.03f), glass);
            right.transform.localRotation = Quaternion.Euler(0f, -10f, 0f);

            // Push bar + brand strip on left leaf
            CreateBox(left.transform, "PushBar", new Vector3(0f, -0.15f, -0.02f), new Vector3(leafW * 0.7f, 0.04f, 0.02f), frame);
            CreateBox(doorRoot.transform, "BrandBar", new Vector3(0f, 2.28f, -0.02f),
                new Vector3(1.2f, 0.22f, 0.04f), brand);

            // Simple world-space label via TMP if available
            TryAddWorldLabel(doorRoot.transform, "BrandLabel", "蒙自源", new Vector3(0f, 2.28f, -0.05f), 2.4f, Hex("F4F0E8"));
        }

        static void BuildMenuLightboxes(Transform root, Material panel, Material trim, Material emission)
        {
            var boxRoot = new GameObject("MenuLightboxes");
            boxRoot.transform.SetParent(root, false);

            // Place above FOH service counter facing aisle (counter at ~(-2.4,0.52,-0.9), rot Y=90)
            // Lightboxes hang on wall behind counter — use left wall region facing +X / aisle
            string[] titles = { "番茄肥牛", "三鲜米线", "老坛酸菜", "麻辣肥牛" };
            // Mount on Wall_Left (x≈-2.46), facing aisle (+X); span along counter Z
            float startZ = -1.85f;
            float spacing = 0.70f;
            float x = -2.20f; // clear of Wall_Left face (~-2.40) so panels read from aisle
            float y = 1.95f;

            for (int i = 0; i < 4; i++)
            {
                var box = new GameObject($"Lightbox_{i}_{titles[i]}");
                box.transform.SetParent(boxRoot.transform, false);
                box.transform.position = new Vector3(x, y, startZ + i * spacing);
                // Local +Z faces aisle after Y=90? Use Y=-90 so local +Z → world -X into wall;
                // prefer local -Z (panel offset) toward aisle: Y=90 → local -Z = +X.
                box.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

                var panelMat = CreateMenuPanelMaterial(titles[i], i);
                CreateBox(box.transform, "Frame", Vector3.zero, new Vector3(0.64f, 0.82f, 0.05f), trim);
                // Push emissive panel toward aisle (+X / local -Z)
                CreateBox(box.transform, "Panel", new Vector3(0f, 0f, -0.04f), new Vector3(0.56f, 0.74f, 0.025f), panelMat);
                CreateBox(box.transform, "Accent", new Vector3(0f, 0.34f, -0.055f), new Vector3(0.52f, 0.045f, 0.012f),
                    EnsureMaterial("Mat_LightboxAccent", Hex("C75A3A"), 0f, 0.3f, false));

                TryAddWorldLabel(box.transform, "Title", titles[i], new Vector3(0f, -0.02f, -0.06f), 2.2f, Hex("20282B"));

                var lightGo = new GameObject("PanelLight");
                lightGo.transform.SetParent(box.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0f, -0.2f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.9f, 0.72f);
                light.intensity = 2.2f;
                light.range = 2.8f;
                light.shadows = LightShadows.None;
            }

            var sloganMat = EnsureEmissivePanel("Mat_SloganEmission", Hex("C75A3A"), new Color(2.2f, 0.85f, 0.45f));
            var slogan = CreateBox(boxRoot.transform, "SloganStrip",
                new Vector3(x + 0.04f, 1.28f, startZ + 1.5f * spacing),
                new Vector3(0.04f, 0.2f, 2.65f), sloganMat);
            slogan.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            TryAddWorldLabel(slogan.transform, "Slogan", "现熬鸡汤是米线的灵魂", new Vector3(0f, 0f, -0.03f), 1.4f, Hex("F4F0E8"));
        }

        static void BuildWarmStripLights(Transform root)
        {
            var stripRoot = new GameObject("WarmStripLights");
            stripRoot.transform.SetParent(root, false);

            // Ceiling cove along front and counter
            PlaceStrip(stripRoot.transform, "Strip_Front", new Vector3(0.8f, 2.92f, -2.85f), new Color(1f, 0.9f, 0.72f), 2.0f, 4.5f);
            PlaceStrip(stripRoot.transform, "Strip_Counter", new Vector3(-2.6f, 2.55f, -0.9f), new Color(1f, 0.88f, 0.7f), 1.8f, 3.5f);
            PlaceStrip(stripRoot.transform, "Strip_Pass", new Vector3(-0.2f, 2.7f, 0.4f), new Color(1f, 0.93f, 0.8f), 1.6f, 3.8f);
        }

        static void PlaceStrip(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
        }

        static void SoftenEnvMaterials()
        {
            string[] wallNames = { "Wall_Front_Left", "Wall_Front_Right", "Wall_Front_DoorHeader", "Wall_Left", "Wall_Right", "Wall_Back" };
            foreach (var n in wallNames)
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                var ren = go.GetComponent<Renderer>();
                if (ren == null || ren.sharedMaterial == null) continue;
                var mat = ren.sharedMaterial;
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                if (mat.HasProperty("_Smoothness"))
                {
                    var s = mat.GetFloat("_Smoothness");
                    if (s > 0.45f) mat.SetFloat("_Smoothness", 0.32f);
                }
            }

            // Dim oversized white placeholder blocks if present
            foreach (var ren in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (ren == null || ren.sharedMaterial == null) continue;
                if (!ren.gameObject.name.Contains("Placeholder") && !ren.gameObject.name.Contains("WhiteBlock"))
                    continue;
                var c = ren.sharedMaterial.color;
                c = new Color(0.78f, 0.76f, 0.72f, c.a);
                if (ren.sharedMaterial.HasProperty("_BaseColor"))
                    ren.sharedMaterial.SetColor("_BaseColor", c);
            }
        }

        static void BoostWarmLighting()
        {
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light == null) continue;
                if (light.type == LightType.Directional)
                {
                    light.intensity = Mathf.Clamp(light.intensity, 0.45f, 0.7f);
                    light.color = Color.Lerp(light.color, new Color(1f, 0.97f, 0.92f), 0.5f);
                    continue;
                }
                if (light.name.StartsWith("Light_Ceiling") || light.name.StartsWith("PointLight"))
                {
                    light.color = Color.Lerp(light.color, new Color(1f, 0.94f, 0.85f), 0.35f);
                    if (light.intensity < 2.2f) light.intensity = 2.6f;
                }
            }
        }

        static GameObject CreateBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var ren = go.GetComponent<Renderer>();
            if (ren != null) ren.sharedMaterial = mat;
            return go;
        }

        static void TryAddWorldLabel(Transform parent, string name, string text, Vector3 localPos, float fontSize, Color color)
        {
            var tmpType = System.Type.GetType("TMPro.TextMeshPro, Unity.TextMeshPro");
            if (tmpType == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            var tmp = go.AddComponent(tmpType);
            // Prefer project Chinese TMP font (reference only — do not dirty/save font asset)
            var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/TMP_MSYH_Dynamic.asset");
            if (font != null) tmpType.GetProperty("font")?.SetValue(tmp, font);
            tmpType.GetProperty("text")?.SetValue(tmp, text);
            tmpType.GetProperty("fontSize")?.SetValue(tmp, fontSize);
            tmpType.GetProperty("color")?.SetValue(tmp, color);
            tmpType.GetProperty("alignment")?.SetValue(tmp, System.Enum.Parse(tmpType.Assembly.GetType("TMPro.TextAlignmentOptions"), "Center"));
            tmpType.GetProperty("enableAutoSizing")?.SetValue(tmp, false);
            var rt = go.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(2.5f, 0.5f);
        }

        static Material EnsureEmissivePanel(string name, Color baseColor, Color emission)
        {
            var mat = EnsureMaterial(name, baseColor, 0f, 0.25f, false);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material CreateMenuPanelMaterial(string title, int index)
        {
            Directory.CreateDirectory("Assets/Art/Textures/StoreShell_T48");
            var texPath = $"Assets/Art/Textures/StoreShell_T48/MenuCard_{index}.png";
            WriteMenuCardPng(texPath, title, index);
            AssetDatabase.ImportAsset(texPath);
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null)
            {
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            // Unlit keeps menu cards readable under flat kitchen lighting
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var path = $"{MatFolder}/Mat_MenuCard_{index}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(unlit != null ? unlit : Shader.Find("Universal Render Pipeline/Lit")) { name = $"Mat_MenuCard_{index}" };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (unlit != null)
            {
                mat.shader = unlit;
            }

            // Prefer bright paper tint; texture is optional accent (avoid dark-looking cards)
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Hex("FFF4E4"));
            if (mat.HasProperty("_BaseMap") && tex != null) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(2.0f, 1.7f, 1.2f));
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void WriteMenuCardPng(string path, string title, int index)
        {
            const int w = 256;
            const int h = 384;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var paper = Hex("F4F0E8");
            var ink = Hex("20282B");
            var accent = Hex("C75A3A");
            var gold = Hex("D9A441");
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = paper;
                if (y > h - 28) c = accent;
                else if (y > h - 34) c = gold;
                else if (x < 10 || x > w - 11 || y < 10 || y > h - 11) c = Color.Lerp(paper, ink, 0.12f);
                // soft vignette
                float vx = (x / (float)w - 0.5f) * 2f;
                float vy = (y / (float)h - 0.5f) * 2f;
                float v = 1f - 0.08f * (vx * vx + vy * vy);
                c *= v;
                tex.SetPixel(x, y, c);
            }
            // Soft title band (keep mostly paper/bright — dark fill made panels look graybox)
            for (int y = h / 2 - 18; y < h / 2 + 18; y++)
            for (int x = 48; x < w - 48; x++)
            {
                float edge = Mathf.Min(x - 48, w - 48 - x, y - (h / 2 - 18), (h / 2 + 18) - y);
                float a = Mathf.Clamp01(edge / 4f) * 0.22f;
                var src = tex.GetPixel(x, y);
                tex.SetPixel(x, y, Color.Lerp(src, ink, a));
            }
            // Accent underline under title band
            for (int y = h / 2 - 28; y < h / 2 - 22; y++)
            for (int x = 64; x < w - 64; x++)
                tex.SetPixel(x, y, accent);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static Material EnsureMaterial(string name, Color color, float metallic, float smoothness, bool transparent)
        {
            Directory.CreateDirectory(MatFolder);
            var path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_BaseColor"))
                {
                    var c = color; c.a = 0.32f;
                    mat.SetColor("_BaseColor", c);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void EnsureFolders()
        {
            Directory.CreateDirectory(MatFolder);
            Directory.CreateDirectory("Assets/Art/Materials");
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }
}
#endif
