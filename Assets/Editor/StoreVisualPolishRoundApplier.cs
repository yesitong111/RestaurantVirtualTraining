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
    /// T-48/49/50 视觉加压轮次：灯箱真图裁切、玻璃透射、白块遮罩、UI 对比度。
    /// </summary>
    public static class StoreVisualPolishRoundApplier
    {
        const string MatFolder = "Assets/Art/Materials/StoreShell_T48";
        const string TexFolder = "Assets/Art/Textures/StoreShell_T48";
        const string RefFolder = "Assets/Art/Textures/StoreShell_T48/Ref";

        [MenuItem("RestaurantVirtualTraining/Store/Apply Visual Polish Round")]
        public static void ApplyFromMenu()
        {
            var msg = ApplyRound(1);
            Debug.Log(msg);
            EditorUtility.DisplayDialog("Visual Polish", msg, "OK");
        }

        public static string ApplyRound(int round)
        {
            EnsureFolders();
            int nLight = round >= 2 ? RebuildLightboxQuads() : ApplyLightboxPhotos();
            int nGlass = ImproveDoorGlass();
            if (round >= 2) nGlass += ForceGlassUnlitTransparent();
            int nMask = MaskWhiteBlocks();
            int nUi = BoostUiContrast();
            if (round >= 2) nUi += BoostUiContrastRound2();
            SoftenShellLighting();
            if (round >= 2) DimDoorHeaderBloom();
            if (round >= 3) nUi += BoostModuleCardInkFill();

            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"OK round={round}: lightbox={nLight} glass={nGlass} mask={nMask} ui={nUi}";
        }

        static int ApplyLightboxPhotos()
        {
            // Prefer StoreReference derivative thumb of menu wall (IMG-010)
            var srcPath = $"{RefFolder}/STORE-IMG-010_menu.jpg";
            if (!File.Exists(srcPath))
                return 0;

            AssetDatabase.ImportAsset(srcPath);
            var importer = AssetImporter.GetAtPath(srcPath) as TextureImporter;
            if (importer != null)
            {
                importer.isReadable = true;
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            var src = AssetDatabase.LoadAssetAtPath<Texture2D>(srcPath);
            if (src == null) return 0;

            string[] titles = { "番茄肥牛", "三鲜米线", "老坛酸菜", "麻辣肥牛" };
            // Crop 4 vertical bands from menu wall photo (left→right)
            for (int i = 0; i < 4; i++)
            {
                float u0 = i / 4f;
                float u1 = (i + 1) / 4f;
                // Focus upper 70% (menu panels), avoid counter clutter at bottom
                WriteCropCard($"{TexFolder}/MenuCard_{i}.png", src, u0, u1, 0.08f, 0.78f, titles[i]);
                AssetDatabase.ImportAsset($"{TexFolder}/MenuCard_{i}.png");
                var ti = AssetImporter.GetAtPath($"{TexFolder}/MenuCard_{i}.png") as TextureImporter;
                if (ti != null)
                {
                    ti.sRGBTexture = true;
                    ti.mipmapEnabled = true;
                    ti.SaveAndReimport();
                }
            }

            // Rebind materials on existing lightboxes
            var root = GameObject.Find("MenuLightboxes");
            if (root == null) root = GameObject.Find("StoreShell_T48/MenuLightboxes");
            int bound = 0;
            if (root != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var panel = root.transform.Find($"Lightbox_{i}_{titles[i]}/Panel");
                    if (panel == null)
                    {
                        // fuzzy find
                        foreach (Transform box in root.transform)
                        {
                            if (!box.name.StartsWith($"Lightbox_{i}_")) continue;
                            panel = box.Find("Panel");
                            break;
                        }
                    }
                    if (panel == null) continue;
                    var mat = BuildPhotoPanelMat(i);
                    var ren = panel.GetComponent<Renderer>();
                    if (ren != null) { ren.sharedMaterial = mat; bound++; }

                    // Title label: ink on paper chip for readability over photo
                    var title = panel.parent.Find("Title");
                    if (title != null)
                    {
                        var tmp = title.GetComponent<TMP_Text>();
                        if (tmp != null)
                        {
                            tmp.text = titles[i];
                            tmp.fontSize = 2.4f;
                            tmp.color = Hex("F4F0E8");
                            tmp.fontStyle = FontStyles.Bold;
                            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP_MSYH_Dynamic.asset");
                            if (font != null) tmp.font = font;
                        }
                        // dark caption bar behind text
                        EnsureCaptionBar(panel.parent, titles[i]);
                    }
                }
            }
            return bound;
        }

        static void EnsureCaptionBar(Transform box, string title)
        {
            var existing = box.Find("CaptionBar");
            GameObject go;
            if (existing != null) go = existing.gameObject;
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "CaptionBar";
                go.transform.SetParent(box, false);
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            go.transform.localPosition = new Vector3(0f, -0.28f, -0.055f);
            go.transform.localScale = new Vector3(0.54f, 0.14f, 0.012f);
            var mat = EnsureUnlit("Mat_CaptionBar", Hex("20282B"));
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static Material BuildPhotoPanelMat(int index)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexFolder}/MenuCard_{index}.png");
            var path = $"{MatFolder}/Mat_MenuCard_{index}.mat";
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(unlit != null ? unlit : Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (unlit != null) mat.shader = unlit;
            if (mat.HasProperty("_BaseMap") && tex != null) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.55f, 0.48f, 0.38f));
                if (tex != null && mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", tex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void WriteCropCard(string outPath, Texture2D src, float u0, float u1, float v0, float v1, string title)
        {
            const int w = 384;
            const int h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = Mathf.Lerp(u0, u1, x / (float)(w - 1));
                // Unity tex v=0 bottom; photo crop v0 top-ish → flip
                float v = Mathf.Lerp(1f - v1, 1f - v0, y / (float)(h - 1));
                var c = src.GetPixelBilinear(u, v);
                // slight warm lift + vignette
                c = Color.Lerp(c, new Color(1f, 0.95f, 0.88f), 0.08f);
                float vx = (x / (float)w - 0.5f) * 2f;
                float vy = (y / (float)h - 0.5f) * 2f;
                c *= 1f - 0.12f * (vx * vx + vy * vy);
                tex.SetPixel(x, y, c);
            }
            // brand accent strip top
            var accent = Hex("C75A3A");
            var gold = Hex("D9A441");
            for (int y = h - 18; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, y > h - 6 ? gold : accent);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static int ImproveDoorGlass()
        {
            var glassPath = $"{MatFolder}/Mat_DoorGlass.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(glassPath);
            if (mat == null) return 0;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null) mat.shader = shader;

            // Transparent surface setup for URP Lit
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.EnableKeyword("_SPECULAR_SETUP");

            var baseCol = new Color(0.72f, 0.84f, 0.90f, 0.22f);
            mat.SetColor("_BaseColor", baseCol);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.96f);
            if (mat.HasProperty("_SpecularColor"))
                mat.SetColor("_SpecularColor", new Color(0.55f, 0.65f, 0.75f, 1f));

            // Mild emission so glass reads in flat lighting without going opaque white
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.08f, 0.1f, 0.12f));

            EditorUtility.SetDirty(mat);

            // Ensure leaves use glass; frames stay dark
            var doors = GameObject.Find("EntranceDoors");
            if (doors == null)
            {
                var shell = GameObject.Find("StoreShell_T48");
                if (shell) doors = shell.transform.Find("EntranceDoors")?.gameObject;
            }
            int n = 0;
            if (doors != null)
            {
                foreach (var r in doors.GetComponentsInChildren<Renderer>())
                {
                    if (r.name.Contains("DoorLeaf"))
                    {
                        r.sharedMaterial = mat;
                        n++;
                    }
                }
                // Brand bar: ink plaque with paper text feel
                var brand = doors.transform.Find("BrandBar");
                if (brand != null)
                {
                    var bm = EnsureUnlit("Mat_DoorBrandBar", Hex("C75A3A"));
                    brand.GetComponent<Renderer>().sharedMaterial = bm;
                }
            }
            return n;
        }

        static int MaskWhiteBlocks()
        {
            int n = 0;

            // 1) Hide scale reference capsule in product shots
            var scale = GameObject.Find("ScaleReference_Human");
            if (scale != null)
            {
                foreach (var r in scale.GetComponentsInChildren<Renderer>())
                {
                    r.enabled = false;
                    n++;
                }
            }

            // 2) Fix mis-oriented / oversized double fridge (lying white slab)
            var fridge = GameObject.Find("BOH_I_FridgeDouble");
            if (fridge != null)
            {
                // Prefer hide broken slab; ReachInFridge already covers cold storage
                fridge.SetActive(false);
                n++;
            }

            // 3) Recolor bare carcass / cream blocks on bar module
            var wood = EnsureLit("Mat_CounterWoodFace", Hex("5A4030"), 0f, 0.35f);
            var steel = EnsureLit("Mat_CounterSteelTone", Hex("8A9298"), 0.55f, 0.62f);
            var cream = EnsureLit("Mat_CounterCreamTone", Hex("D8D0C4"), 0f, 0.28f);
            foreach (var name in new[] { "FOH_C_BarModule", "FOH_C_ServiceCounter", "ServingCounter" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    var m = r.sharedMaterial;
                    if (m == null) continue;
                    var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                    float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                    bool noTex = !m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap") == null;
                    if (!noTex) continue;
                    if (m.name.Contains("carcass") || (lum > 0.88f && c.a > 0.9f))
                    {
                        r.sharedMaterial = cream;
                        n++;
                    }
                    else if (m.name.Contains("dark"))
                    {
                        r.sharedMaterial = wood;
                        n++;
                    }
                    else if (m.name.Contains("metal") || m.name.Contains("Steel") || lum > 0.75f)
                    {
                        // keep metal but slightly less blown-out
                        if (m.HasProperty("_BaseColor"))
                        {
                            var mc = m.GetColor("_BaseColor");
                            mc = Color.Lerp(mc, new Color(0.65f, 0.68f, 0.72f), 0.45f);
                            // unique instance to avoid shared asset blowout across kits
                            var inst = new Material(m);
                            inst.SetColor("_BaseColor", mc);
                            if (inst.HasProperty("_Smoothness")) inst.SetFloat("_Smoothness", 0.55f);
                            r.sharedMaterial = inst;
                            n++;
                        }
                    }
                }
            }

            // 4) Soften Splashback blockout
            var splash = GameObject.Find("Splashback_WorkZone");
            if (splash != null)
            {
                var r = splash.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = steel;
                    n++;
                }
            }

            return n;
        }

        static int BoostUiContrast()
        {
            var canvas = GameObject.Find("TrainingUI_Canvas");
            if (canvas == null) return 0;
            int n = 0;
            var round = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Skin/UI_Round8.png");
            var white = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Skin/UI_White.png");

            // Module cards: stronger border + darker title ink + light card fill with accent header band
            var moduleCard = canvas.transform.Find("Panel_ModuleSelect/ModuleCard");
            if (moduleCard != null)
            {
                SetImg(moduleCard, Opaque(Hex("F4F0E8")), round);
                n++;
                foreach (var btnName in new[] { "Btn_Module_ChickenStock", "Btn_Module_Broth", "Btn_Module_Noodle" })
                {
                    var btn = moduleCard.Find(btnName);
                    if (btn == null) continue;
                    SetImg(btn, Opaque(Hex("FFFDF8")), round);
                    // dark outline via Outline
                    var outline = btn.GetComponent<Outline>();
                    if (outline == null) outline = btn.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color(0.125f, 0.157f, 0.169f, 0.35f);
                    outline.effectDistance = new Vector2(2f, -2f);
                    var tmp = btn.GetComponentInChildren<TMP_Text>(true);
                    if (tmp != null)
                    {
                        tmp.color = Hex("20282B");
                        tmp.fontStyle = FontStyles.Bold;
                    }
                    // ensure accent bar
                    var accent = btn.Find("CardAccent");
                    if (accent != null) SetImg(accent, Hex("C75A3A"), white);
                    n++;
                }
            }

            // Order / assessment-adjacent cards
            var orderCard = canvas.transform.Find("Panel_OrderSelect/OrderCard");
            if (orderCard != null)
            {
                SetImg(orderCard, Opaque(Hex("F4F0E8")), round);
                var title = orderCard.Find("Title")?.GetComponent<TMP_Text>();
                if (title != null) { title.color = Hex("20282B"); title.fontStyle = FontStyles.Bold; title.fontSize = 36; n++; }
                foreach (var bn in new[] { "Btn_Order_0", "Btn_Order_1", "Btn_Order_2" })
                {
                    var b = orderCard.Find(bn);
                    if (b == null) continue;
                    bool primary = bn == "Btn_Order_0";
                    SetImg(b, primary ? Hex("C75A3A") : Opaque(Hex("FFFDF8")), round);
                    var t = b.GetComponentInChildren<TMP_Text>(true);
                    if (t != null) t.color = primary ? Hex("F4F0E8") : Hex("20282B");
                    n++;
                }
            }

            // Result / assessment card
            var resultCard = canvas.transform.Find("Panel_Result/ResultCard");
            if (resultCard != null)
            {
                SetImg(resultCard, Opaque(Hex("F7F3EB")), round);
                var summary = resultCard.Find("Summary")?.GetComponent<TMP_Text>();
                if (summary != null) { summary.color = Hex("20282B"); summary.fontSize = 22; n++; }
                var rtitle = resultCard.Find("Title")?.GetComponent<TMP_Text>();
                if (rtitle != null) { rtitle.color = Hex("20282B"); rtitle.fontStyle = FontStyles.Bold; n++; }
            }

            // Main menu: denser overlay so kitchen noise doesn't wash buttons
            var main = canvas.transform.Find("Panel_MainMenu");
            if (main != null)
            {
                var overlay = main.GetComponent<Image>();
                if (overlay != null)
                {
                    overlay.color = new Color(0.08f, 0.1f, 0.11f, 0.62f);
                    n++;
                }
                var card = main.Find("MainCard");
                if (card != null)
                {
                    SetImg(card, Opaque(Hex("F7F3EB")), round);
                    n++;
                }
            }

            // HUD: fully opaque ink bars
            var top = canvas.transform.Find("Panel_TrainingHud/TopBar");
            if (top != null)
            {
                SetImg(top, new Color(0.125f, 0.157f, 0.169f, 0.97f), white);
                n++;
            }
            var bottom = canvas.transform.Find("Panel_TrainingHud/BottomBar");
            if (bottom != null)
            {
                SetImg(bottom, new Color(0.125f, 0.157f, 0.169f, 0.97f), round);
                n++;
            }

            return n;
        }

        static void SoftenShellLighting()
        {
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light == null) continue;
                if (light.name.StartsWith("Strip_") || light.name == "PanelLight")
                {
                    light.intensity = Mathf.Min(light.intensity, 1.6f);
                    light.range = Mathf.Min(light.range, 3.2f);
                }
                // reduce blown-out whites on stainless
                if (light.name.StartsWith("Light_Ceiling") && light.intensity > 2.4f)
                    light.intensity = 2.2f;
            }
        }

        /// <summary>Round2: replace cube panels with aisle-facing Quads + high-contrast menu art.</summary>
        static int RebuildLightboxQuads()
        {
            string[] titles = { "番茄肥牛", "三鲜米线", "老坛酸菜", "麻辣肥牛" };
            Color[] accents =
            {
                Hex("C75A3A"), Hex("D9A441"), Hex("3D6B4F"), Hex("A63D2F")
            };

            // Build readable product cards (photo inset if available)
            Texture2D refTex = null;
            var refPath = $"{RefFolder}/STORE-IMG-010_menu.jpg";
            if (File.Exists(refPath))
            {
                MakeReadable(refPath);
                refTex = AssetDatabase.LoadAssetAtPath<Texture2D>(refPath);
            }

            for (int i = 0; i < 4; i++)
            {
                WriteProductMenuCard($"{TexFolder}/MenuCard_{i}.png", titles[i], accents[i], refTex, i);
                AssetDatabase.ImportAsset($"{TexFolder}/MenuCard_{i}.png");
                var ti = AssetImporter.GetAtPath($"{TexFolder}/MenuCard_{i}.png") as TextureImporter;
                if (ti != null) { ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
            }

            var root = GameObject.Find("MenuLightboxes");
            if (root == null)
            {
                var shell = GameObject.Find("StoreShell_T48");
                root = shell ? shell.transform.Find("MenuLightboxes")?.gameObject : null;
            }
            if (root == null) return 0;

            // Destroy old children and rebuild clean quads
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

            float startZ = -1.85f;
            float spacing = 0.72f;
            float x = -2.28f;
            float y = 1.95f;
            int n = 0;
            for (int i = 0; i < 4; i++)
            {
                var box = new GameObject($"Lightbox_{i}_{titles[i]}");
                box.transform.SetParent(root.transform, false);
                box.transform.position = new Vector3(x, y, startZ + i * spacing);
                // Quad default faces +Z; rotate so +Z → +X (aisle)
                box.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

                // Frame sits toward wall (-X); photo quad must be closer to aisle (+X) or Frame occludes it.
                var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
                frame.name = "Frame";
                frame.transform.SetParent(box.transform, false);
                frame.transform.localPosition = new Vector3(0f, 0f, 0.03f); // after Y=90 → toward -X (wall)
                frame.transform.localScale = new Vector3(0.66f, 0.86f, 0.04f);
                Object.DestroyImmediate(frame.GetComponent<Collider>());
                frame.GetComponent<Renderer>().sharedMaterial = EnsureUnlit("Mat_LightboxTrim", Hex("2A2420"));

                // Photo quad facing aisle (+X). Place at more aisle-ward world X than Frame.
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Panel";
                quad.transform.SetParent(box.transform, false);
                quad.transform.localPosition = new Vector3(0f, 0.02f, -0.04f); // after Y=90 → toward +X (aisle)
                quad.transform.localRotation = Quaternion.identity;
                quad.transform.localScale = new Vector3(0.58f, 0.76f, 1f);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.GetComponent<Renderer>().sharedMaterial = BuildPhotoPanelMat(i);

                // Soft fill light
                var lightGo = new GameObject("PanelLight");
                lightGo.transform.SetParent(box.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0f, -0.25f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.92f, 0.8f);
                light.intensity = 1.1f;
                light.range = 2.4f;
                light.shadows = LightShadows.None;

                // World title
                TryWorldTitle(box.transform, titles[i]);
                n++;
            }

            // Slogan strip (quad facing aisle)
            var slogan = GameObject.CreatePrimitive(PrimitiveType.Quad);
            slogan.name = "SloganStrip";
            slogan.transform.SetParent(root.transform, false);
            slogan.transform.position = new Vector3(x + 0.02f, 1.35f, startZ + 1.5f * spacing);
            slogan.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // Quad +Z → world +X
            slogan.transform.localScale = new Vector3(2.6f, 0.22f, 1f);
            Object.DestroyImmediate(slogan.GetComponent<Collider>());
            var sloganMat = EnsureUnlit("Mat_SloganEmission", Hex("C75A3A"));
            slogan.GetComponent<Renderer>().sharedMaterial = sloganMat;
            TryWorldTitle(slogan.transform, "现熬鸡汤是米线的灵魂", 1.35f, Hex("F4F0E8"));

            // Depth fix pass: aisle is +X; panel must be aisle-side of frame or Frame occludes texture
            foreach (Transform box in root.transform)
            {
                if (!box.name.StartsWith("Lightbox_")) continue;
                var frameT = box.Find("Frame");
                var panelT = box.Find("Panel");
                if (frameT == null || panelT == null) continue;
                var fp = frameT.position;
                var pp = panelT.position;
                if (pp.x <= fp.x + 0.01f)
                {
                    panelT.position = new Vector3(fp.x + 0.05f, pp.y, pp.z);
                }
            }
            return n;
        }

        static void WriteProductMenuCard(string path, string title, Color accent, Texture2D refTex, int index)
        {
            const int w = 512;
            const int h = 640;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var paper = Hex("F4F0E8");
            var ink = Hex("20282B");
            var gold = Hex("D9A441");
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = paper;
                if (y > h - 22) c = accent;
                else if (y > h - 28) c = gold;
                else if (x < 14 || x > w - 15 || y < 14) c = Color.Lerp(paper, ink, 0.1f);
                tex.SetPixel(x, y, c);
            }

            // Photo window
            int px0 = 48, px1 = w - 48, py0 = 160, py1 = h - 80;
            for (int y = py0; y < py1; y++)
            for (int x = px0; x < px1; x++)
            {
                Color c;
                if (refTex != null)
                {
                    // Sample a warm band of the ref image with per-card offset
                    float u = Mathf.Lerp(0.15f + index * 0.05f, 0.85f - index * 0.03f, (x - px0) / (float)(px1 - px0));
                    float v = Mathf.Lerp(0.35f, 0.85f, (y - py0) / (float)(py1 - py0));
                    c = refTex.GetPixelBilinear(u, v);
                    c = Color.Lerp(c, accent, 0.08f);
                }
                else
                {
                    c = Color.Lerp(accent, paper, 0.55f);
                }
                tex.SetPixel(x, y, c);
            }

            // Title band
            for (int y = 40; y < 120; y++)
            for (int x = 40; x < w - 40; x++)
            {
                var src = tex.GetPixel(x, y);
                tex.SetPixel(x, y, Color.Lerp(src, ink, 0.88f));
            }
            // Fake bold title blocks (readable as brand band; TMP overlays real glyphs)
            for (int y = 60; y < 100; y++)
            for (int x = 70; x < w - 70; x++)
            {
                if (((x / 18) + (y / 10) + index) % 5 == 0) continue;
                tex.SetPixel(x, y, Hex("F4F0E8"));
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static void TryWorldTitle(Transform parent, string text, float size = 2.2f, Color? color = null)
        {
            var go = new GameObject("Title");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, -0.28f, -0.02f);
            go.transform.localRotation = Quaternion.identity; // parent Y=90 → text faces aisle (+X)
            var tmp = go.AddComponent<TextMeshPro>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TMP_MSYH_Dynamic.asset");
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color ?? Hex("F4F0E8");
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(2.4f, 0.4f);
        }

        static int ForceGlassUnlitTransparent()
        {
            var path = $"{MatFolder}/Mat_DoorGlass.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) return 0;
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null) mat.shader = unlit;

            // Transparent unlit
            mat.SetFloat("_Surface", 1f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            var c = new Color(0.65f, 0.78f, 0.88f, 0.18f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.05f, 0.07f, 0.09f));
            }
            EditorUtility.SetDirty(mat);

            int n = 0;
            foreach (var name in new[] { "DoorLeaf_L", "DoorLeaf_R" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                var r = go.GetComponent<Renderer>();
                if (r != null) { r.sharedMaterial = mat; n++; }
            }
            return n;
        }

        static int BoostUiContrastRound2()
        {
            var canvas = GameObject.Find("TrainingUI_Canvas");
            if (canvas == null) return 0;
            int n = 0;
            // Module card buttons: ink text on near-white, thick outline, accent top
            var moduleCard = canvas.transform.Find("Panel_ModuleSelect/ModuleCard");
            if (moduleCard != null)
            {
                foreach (Transform child in moduleCard)
                {
                    if (!child.name.StartsWith("Btn_Module_")) continue;
                    if (child.name.Contains("Full") || child.name.Contains("Back")) continue;
                    var img = child.GetComponent<Image>();
                    if (img != null) { img.color = Opaque(Hex("FFFEFA")); n++; }
                    var outline = child.GetComponent<Outline>() ?? child.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color(0.125f, 0.157f, 0.169f, 0.55f);
                    outline.effectDistance = new Vector2(2.5f, -2.5f);
                    var tmp = child.GetComponentInChildren<TMP_Text>(true);
                    if (tmp != null)
                    {
                        tmp.color = Hex("1A2225");
                        tmp.fontStyle = FontStyles.Bold;
                        tmp.fontSize = Mathf.Max(tmp.fontSize, 26);
                        n++;
                    }
                }
            }

            // Assessment entry on main: already accent; strengthen secondary buttons to ink-on-paper with border
            var mainCard = canvas.transform.Find("Panel_MainMenu/MainCard");
            if (mainCard != null)
            {
                foreach (var bn in new[] { "Btn_IngredientKnowledge", "Btn_NoodlePractice", "Btn_Instructions" })
                {
                    var b = mainCard.Find(bn);
                    if (b == null) continue;
                    var img = b.GetComponent<Image>();
                    if (img != null) img.color = Opaque(Hex("FFFEFA"));
                    var outline = b.GetComponent<Outline>() ?? b.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color(0.125f, 0.157f, 0.169f, 0.4f);
                    outline.effectDistance = new Vector2(1.5f, -1.5f);
                    var tmp = b.GetComponentInChildren<TMP_Text>(true);
                    if (tmp != null) { tmp.color = Hex("20282B"); tmp.fontStyle = FontStyles.Bold; n++; }
                }
            }
            return n;
        }

        static void DimDoorHeaderBloom()
        {
            var header = GameObject.Find("Wall_Front_DoorHeader");
            if (header == null) return;
            var r = header.GetComponent<Renderer>();
            if (r == null || r.sharedMaterial == null) return;
            // Instance so we don't dirty shared wall mat globally
            var mat = new Material(r.sharedMaterial);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", new Color(0.82f, 0.78f, 0.72f, 1f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
            r.sharedMaterial = mat;

            // Kill strip light that blooms the door opening
            var strip = GameObject.Find("Strip_Front");
            if (strip != null)
            {
                var l = strip.GetComponent<Light>();
                if (l != null) l.intensity = 0.9f;
            }
        }

        static void MakeReadable(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            if (importer.isReadable) return;
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        static int BoostModuleCardInkFill()
        {
            var canvas = GameObject.Find("TrainingUI_Canvas");
            if (canvas == null) return 0;
            int n = 0;
            var moduleCard = canvas.transform.Find("Panel_ModuleSelect/ModuleCard");
            if (moduleCard == null) return 0;
            // Outer plate slightly darker paper so white cards pop
            var plate = moduleCard.GetComponent<Image>();
            if (plate != null) { plate.color = Opaque(Hex("E8E0D4")); n++; }
            foreach (var bn in new[] { "Btn_Module_ChickenStock", "Btn_Module_Broth", "Btn_Module_Noodle" })
            {
                var btn = moduleCard.Find(bn);
                if (btn == null) continue;
                var img = btn.GetComponent<Image>();
                if (img != null) { img.color = Color.white; n++; }
                var tmp = btn.GetComponentInChildren<TMP_Text>(true);
                if (tmp != null)
                {
                    tmp.color = Hex("141A1C");
                    tmp.fontSize = 28;
                    tmp.fontStyle = FontStyles.Bold;
                    n++;
                }
            }
            // Order select: darker plate + white options
            var orderCard = canvas.transform.Find("Panel_OrderSelect/OrderCard");
            if (orderCard != null)
            {
                var oc = orderCard.GetComponent<Image>();
                if (oc != null) { oc.color = Opaque(Hex("E8E0D4")); n++; }
            }
            return n;
        }

        static Material EnsureUnlit(string name, Color color)
        {
            var path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (shader != null) mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureLit(string name, Color color, float metallic, float smooth)
        {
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

        static void SetImg(Transform t, Color c, Sprite s)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            if (img == null) return;
            img.color = c;
            if (s != null)
            {
                img.sprite = s;
                img.type = s.border.sqrMagnitude > 0.01f ? Image.Type.Sliced : Image.Type.Simple;
            }
        }

        static Color Opaque(Color c) { c.a = 1f; return c; }
        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        static void EnsureFolders()
        {
            Directory.CreateDirectory(MatFolder);
            Directory.CreateDirectory(TexFolder);
            Directory.CreateDirectory(RefFolder);
        }
    }
}
#endif
