#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// T-50：按 UI_Design_System 对整合场景 TrainingUI 做正式换肤（不改流程绑定）。
    /// </summary>
    public static class TrainingUiFormalSkinApplier
    {
        static readonly Color Ink = Hex("20282B");
        static readonly Color Paper = Hex("F4F0E8");
        static readonly Color Accent = Hex("C75A3A");
        static readonly Color Gold = Hex("D9A441");
        static readonly Color Danger = Hex("A63D2F");
        static readonly Color InkMuted = new Color(0.125f, 0.157f, 0.169f, 0.72f);
        static readonly Color Overlay = new Color(0.125f, 0.157f, 0.169f, 0.55f);

        [MenuItem("RestaurantVirtualTraining/UI/Apply Formal Skin (T-50)")]
        public static void ApplyFromMenu()
        {
            var msg = Apply();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("T-50 UI Skin", msg, "OK");
        }

        public static string Apply()
        {
            EnsureSprites();
            var canvas = GameObject.Find("TrainingUI_Canvas");
            if (canvas == null) return "FAIL: TrainingUI_Canvas missing";

            var white = LoadSprite("Assets/Art/UI/Skin/UI_White.png");
            var round = LoadSprite("Assets/Art/UI/Skin/UI_Round8.png");
            var kitchen = LoadSprite("Assets/Art/UI/Backgrounds/UI_KitchenBackdrop.png");
            if (kitchen == null)
                kitchen = LoadSprite("Assets/Art/UI/Backgrounds/UI_StoreDiningBackdrop.jpg");

            SkinMainMenu(canvas.transform.Find("Panel_MainMenu"), white, round, kitchen);
            SkinModuleSelect(canvas.transform.Find("Panel_ModuleSelect"), white, round);
            SkinOrderSelect(canvas.transform.Find("Panel_OrderSelect"), white, round);
            SkinHud(canvas.transform.Find("Panel_TrainingHud"), white, round);
            SkinPause(canvas.transform.Find("Panel_Pause"), white, round);
            SkinResult(canvas.transform.Find("Panel_Result"), white, round);
            SkinInfoPanel(canvas.transform.Find("Panel_IngredientKnowledge"), white, round);
            SkinInfoPanel(canvas.transform.Find("Panel_Instructions"), white, round);
            SkinLegacyHud();

            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            return "OK: formal UI skin applied & scene saved";
        }

        static void SkinMainMenu(Transform panel, Sprite white, Sprite round, Sprite kitchen)
        {
            if (panel == null) return;
            SetImage(panel, Overlay, white);
            EnsureBackdrop(panel, kitchen);

            var card = panel.Find("MainCard") as RectTransform;
            if (card == null) return;
            card.sizeDelta = new Vector2(640, 720);
            card.anchoredPosition = new Vector2(-220, 0);
            SetImage(card, Opaque(Paper), round);

            var accentBar = EnsureChild(card, "AccentBar", typeof(Image));
            var abrt = accentBar.GetComponent<RectTransform>();
            abrt.anchorMin = new Vector2(0, 1);
            abrt.anchorMax = new Vector2(1, 1);
            abrt.pivot = new Vector2(0.5f, 1);
            abrt.sizeDelta = new Vector2(0, 6);
            abrt.anchoredPosition = Vector2.zero;
            SetImage(accentBar.transform, Gold, white);

            StyleTmp(card.Find("Title"), Ink, 44, FontStyles.Bold);
            StyleTmp(card.Find("Intro"), InkMuted, 18, FontStyles.Normal);

            StylePrimaryButton(card.Find("Btn_StartTraining"), round, white, "开始培训");
            StyleSecondaryButton(card.Find("Btn_IngredientKnowledge"), round, white);
            StyleSecondaryButton(card.Find("Btn_NoodlePractice"), round, white);
            StylePrimaryButton(card.Find("Btn_StationAssessment"), round, white, null);
            StyleSecondaryButton(card.Find("Btn_Instructions"), round, white);
            StyleGhostButton(card.Find("Btn_Exit"), round, white);

            // Restack positions: primary cluster then secondary
            PlaceButton(card.Find("Btn_StartTraining"), 150);
            PlaceButton(card.Find("Btn_StationAssessment"), 78);
            PlaceButton(card.Find("Btn_NoodlePractice"), 6);
            PlaceButton(card.Find("Btn_IngredientKnowledge"), -66);
            PlaceButton(card.Find("Btn_Instructions"), -138);
            PlaceButton(card.Find("Btn_Exit"), -210);
        }

        static void SkinModuleSelect(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return;
            SetImage(panel, Overlay, white);
            var card = panel.Find("ModuleCard") as RectTransform;
            if (card == null) return;
            card.sizeDelta = new Vector2(1180, 560);
            SetImage(card, Opaque(Paper), round);

            var title = card.Find("Title");
            StyleTmp(title, Ink, 34, FontStyles.Bold);
            if (title is RectTransform tr)
            {
                tr.anchorMin = new Vector2(0.05f, 0.86f);
                tr.anchorMax = new Vector2(0.95f, 0.96f);
            }

            // Three module cards across
            LayoutModuleCard(card, "Btn_Module_ChickenStock", "鸡汤熬制", "整鸡投放与文火熬制", -360, round, white);
            LayoutModuleCard(card, "Btn_Module_Broth", "汤底调制", "口味料包与浇头流程", 0, round, white);
            LayoutModuleCard(card, "Btn_Module_Noodle", "米线煮制与装碗", "煮面、装碗与出餐", 360, round, white);

            var full = card.Find("Btn_Module_FullWorkflow") as RectTransform;
            if (full != null)
            {
                full.sizeDelta = new Vector2(420, 48);
                full.anchoredPosition = new Vector2(-120, -210);
                StylePrimaryButton(full, round, white, "全流程联训");
            }

            var back = card.Find("Btn_Module_Back") as RectTransform;
            if (back != null)
            {
                back.sizeDelta = new Vector2(220, 48);
                back.anchoredPosition = new Vector2(220, -210);
                StyleGhostButton(back, round, white);
            }
        }

        static void LayoutModuleCard(Transform parent, string btnName, string title, string subtitle, float x, Sprite round, Sprite white)
        {
            var btn = parent.Find(btnName) as RectTransform;
            if (btn == null) return;
            btn.sizeDelta = new Vector2(320, 280);
            btn.anchoredPosition = new Vector2(x, 20);
            SetImage(btn, Opaque(Paper), round);

            // top accent
            var barGo = EnsureChild(btn, "CardAccent", typeof(Image));
            var bar = barGo.GetComponent<RectTransform>();
            bar.anchorMin = new Vector2(0, 1);
            bar.anchorMax = new Vector2(1, 1);
            bar.pivot = new Vector2(0.5f, 1);
            bar.sizeDelta = new Vector2(0, 5);
            bar.anchoredPosition = Vector2.zero;
            SetImage(barGo.transform, Accent, white);

            var label = btn.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = title + "\n<size=16>" + subtitle + "</size>";
                label.fontSize = 26;
                label.color = Ink;
                label.alignment = TextAlignmentOptions.Center;
                label.richText = true;
                var lrt = label.rectTransform;
                lrt.anchorMin = new Vector2(0.08f, 0.15f);
                lrt.anchorMax = new Vector2(0.92f, 0.85f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
            }

            var colors = btn.GetComponent<Button>().colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.97f, 0.94f, 1f);
            colors.pressedColor = new Color(0.92f, 0.9f, 0.86f, 1f);
            colors.selectedColor = Color.white;
            btn.GetComponent<Button>().colors = colors;
        }

        static void SkinOrderSelect(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return;
            SetImage(panel, Overlay, white);
            var card = panel.Find("OrderCard") as RectTransform;
            if (card == null) return;
            card.sizeDelta = new Vector2(720, 620);
            SetImage(card, Opaque(Paper), round);
            StyleTmp(card.Find("Title"), Ink, 34, FontStyles.Bold);
            StyleTmp(card.Find("Hint"), InkMuted, 18, FontStyles.Normal);
            StylePrimaryButton(card.Find("Btn_Order_0"), round, white, null);
            StyleSecondaryButton(card.Find("Btn_Order_1"), round, white);
            StyleSecondaryButton(card.Find("Btn_Order_2"), round, white);
            StyleGhostButton(card.Find("Btn_Order_Back"), round, white);
        }

        static void SkinHud(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return;
            SetImage(panel, new Color(0, 0, 0, 0), white);

            var top = panel.Find("TopBar") as RectTransform;
            if (top != null)
            {
                top.sizeDelta = new Vector2(0, 64);
                SetImage(top, new Color(Ink.r, Ink.g, Ink.b, 0.94f), white);
                StyleTmp(top.Find("ModeText"), Paper, 16, FontStyles.Bold);
                StyleTmp(top.Find("ModuleText"), Paper, 16, FontStyles.Normal);
                StyleTmp(top.Find("OrderText"), Paper, 16, FontStyles.Normal);
                StyleTmp(top.Find("TimeText"), Gold, 16, FontStyles.Bold);
                StyleTmp(top.Find("ErrorText"), Danger, 16, FontStyles.Bold);
                StyleSecondaryButton(top.Find("Btn_Pause"), round, white);
                var pauseLabel = top.Find("Btn_Pause")?.GetComponentInChildren<TMP_Text>();
                if (pauseLabel) pauseLabel.color = Ink;
            }

            var bottom = panel.Find("BottomBar") as RectTransform;
            if (bottom != null)
            {
                // Left dock only — leave center clear for interaction
                bottom.anchorMin = new Vector2(0f, 0f);
                bottom.anchorMax = new Vector2(0.42f, 0f);
                bottom.pivot = new Vector2(0f, 0f);
                bottom.sizeDelta = new Vector2(0, 128);
                bottom.anchoredPosition = new Vector2(16, 16);
                SetImage(bottom, new Color(Ink.r, Ink.g, Ink.b, 0.94f), round);

                StyleTmp(bottom.Find("TaskText"), Paper, 16, FontStyles.Normal);
                StyleTmp(bottom.Find("StepText"), Paper, 17, FontStyles.Bold);
                StyleTmp(bottom.Find("PromptText"), new Color(Paper.r, Paper.g, Paper.b, 0.75f), 14, FontStyles.Normal);
                StyleTmp(bottom.Find("ProgressLabel"), Gold, 14, FontStyles.Bold);

                var finish = bottom.Find("Btn_Finish") as RectTransform;
                if (finish != null)
                {
                    finish.anchorMin = new Vector2(1, 1);
                    finish.anchorMax = new Vector2(1, 1);
                    finish.pivot = new Vector2(1, 1);
                    finish.anchoredPosition = new Vector2(-12, -10);
                    finish.sizeDelta = new Vector2(140, 40);
                    StyleGhostButton(finish, round, white);
                    var fl = finish.GetComponentInChildren<TMP_Text>();
                    if (fl) { fl.color = Paper; fl.fontSize = 16; }
                }

                // Re-anchor texts for narrower dock (xmin, xmax, ymin, ymax)
                SetStretch(bottom.Find("TaskText") as RectTransform, 0.04f, 0.92f, 0.70f, 0.95f);
                SetStretch(bottom.Find("StepText") as RectTransform, 0.04f, 0.92f, 0.40f, 0.68f);
                SetStretch(bottom.Find("PromptText") as RectTransform, 0.04f, 0.92f, 0.08f, 0.36f);
            }
        }

        static void SkinPause(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return;
            SetImage(panel, new Color(0.08f, 0.1f, 0.11f, 0.62f), white);
            var card = panel.Find("PauseCard");
            if (card == null) return;
            SetImage(card, Opaque(Paper), round);
            StyleTmp(card.Find("Title"), Ink, 36, FontStyles.Bold);
            StylePrimaryButton(card.Find("Btn_Resume"), round, white, null);
            StyleSecondaryButton(card.Find("Btn_Restart"), round, white);
            StyleGhostButton(card.Find("Btn_PauseToMenu"), round, white);
        }

        static void SkinResult(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return;
            SetImage(panel, Overlay, white);
            var card = panel.Find("ResultCard") as RectTransform;
            if (card == null) return;
            card.sizeDelta = new Vector2(680, 580);
            SetImage(card, Opaque(Paper), round);

            var bar = EnsureChild(card, "ReportAccent", typeof(Image));
            var brt = bar.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0, 1);
            brt.anchorMax = new Vector2(1, 1);
            brt.pivot = new Vector2(0.5f, 1);
            brt.sizeDelta = new Vector2(0, 8);
            brt.anchoredPosition = Vector2.zero;
            SetImage(bar.transform, Gold, white);

            StyleTmp(card.Find("Title"), Ink, 34, FontStyles.Bold);
            StyleTmp(card.Find("Summary"), Ink, 20, FontStyles.Normal);
            StylePrimaryButton(card.Find("Btn_Retry"), round, white, null);
            StyleGhostButton(card.Find("Btn_ResultMenu"), round, white);
        }

        static void SkinInfoPanel(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return;
            SetImage(panel, Overlay, white);
            Transform card = null;
            for (int i = 0; i < panel.childCount; i++)
            {
                var c = panel.GetChild(i);
                if (c.name.Contains("Card")) { card = c; break; }
            }
            if (card == null) return;
            SetImage(card, Opaque(Paper), round);
            StyleTmp(card.Find("Title"), Ink, 32, FontStyles.Bold);
            StyleTmp(card.Find("Body"), Ink, 18, FontStyles.Normal);
            var close = card.Find("Btn_KnowledgeClose") ?? card.Find("Btn_InstructionsClose");
            StylePrimaryButton(close, round, white, null);
        }

        static void SkinLegacyHud()
        {
            var hud = GameObject.Find("HUD_Canvas");
            if (hud == null) return;
            foreach (var name in new[] { "PauseHintPanel", "StepGuidePanel", "ControlsHintPanel", "InteractionPrompt/PromptPanel" })
            {
                var t = hud.transform.Find(name);
                if (t == null) continue;
                var img = t.GetComponent<Image>();
                if (img != null)
                {
                    var c = Ink;
                    c.a = 0.92f;
                    img.color = c;
                }
            }
        }

        static void EnsureBackdrop(Transform panel, Sprite kitchen)
        {
            if (kitchen == null) return;
            var go = EnsureChild(panel, "KitchenBackdrop", typeof(Image));
            go.transform.SetAsFirstSibling();
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = kitchen;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        static void StylePrimaryButton(Transform t, Sprite round, Sprite white, string forceLabel)
        {
            if (t == null) return;
            SetImage(t, Accent, round);
            var tmp = t.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null)
            {
                if (!string.IsNullOrEmpty(forceLabel)) tmp.text = forceLabel;
                tmp.color = Paper;
                tmp.fontSize = Mathf.Max(tmp.fontSize, 20);
                tmp.fontStyle = FontStyles.Bold;
            }
            var btn = t.GetComponent<Button>();
            if (btn != null)
            {
                var c = btn.colors;
                c.normalColor = Color.white;
                c.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
                c.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                btn.colors = c;
            }
            EnsureTopGoldLine(t, white);
        }

        static void StyleSecondaryButton(Transform t, Sprite round, Sprite white)
        {
            if (t == null) return;
            SetImage(t, Opaque(Paper), round);
            var tmp = t.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null)
            {
                tmp.color = Ink;
                tmp.fontSize = Mathf.Max(tmp.fontSize, 18);
            }
            var outline = t.gameObject.GetComponent<Outline>();
            if (outline == null) outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.18f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
        }

        static void StyleGhostButton(Transform t, Sprite round, Sprite white)
        {
            if (t == null) return;
            SetImage(t, new Color(Ink.r, Ink.g, Ink.b, 0.08f), round);
            var tmp = t.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.color = Ink;
        }

        static void EnsureTopGoldLine(Transform button, Sprite white)
        {
            var go = EnsureChild(button, "GoldTop", typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(0, 3);
            rt.anchoredPosition = Vector2.zero;
            SetImage(go.transform, Gold, white);
            go.GetComponent<Image>().raycastTarget = false;
        }

        static void PlaceButton(Transform t, float y)
        {
            if (t is RectTransform rt)
            {
                rt.sizeDelta = new Vector2(420, 52);
                rt.anchoredPosition = new Vector2(0, y);
            }
        }

        static void StyleTmp(Transform t, Color color, float size, FontStyles style)
        {
            if (t == null) return;
            var tmp = t.GetComponent<TMP_Text>();
            if (tmp == null) return;
            tmp.color = color;
            tmp.fontSize = size;
            tmp.fontStyle = style;
        }

        static void SetImage(Transform t, Color color, Sprite sprite)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            if (img == null) img = t.gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border.sqrMagnitude > 0.01f ? Image.Type.Sliced : Image.Type.Simple;
            }
        }

        static void SetStretch(RectTransform rt, float xmin, float xmax, float ymin, float ymax)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(xmin, ymin);
            rt.anchorMax = new Vector2(xmax, ymax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static GameObject EnsureChild(Transform parent, string name, params System.Type[] components)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(name, components);
            go.transform.SetParent(parent, false);
            if (go.GetComponent<RectTransform>() == null)
                go.AddComponent<RectTransform>();
            return go;
        }

        static Color Opaque(Color c) { c.a = 1f; return c; }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void EnsureSprites()
        {
            Directory.CreateDirectory("Assets/Art/UI/Skin");
            WriteSolidPng("Assets/Art/UI/Skin/UI_White.png", 8, 8, Color.white);
            WriteRoundSlicePng("Assets/Art/UI/Skin/UI_Round8.png", 64, 8);

            AssetDatabase.ImportAsset("Assets/Art/UI/Skin/UI_White.png");
            AssetDatabase.ImportAsset("Assets/Art/UI/Skin/UI_Round8.png");
            ConfigureSprite("Assets/Art/UI/Skin/UI_White.png", false);
            ConfigureSprite("Assets/Art/UI/Skin/UI_Round8.png", true);

            if (File.Exists("Assets/Art/UI/Backgrounds/UI_KitchenBackdrop.png"))
            {
                AssetDatabase.ImportAsset("Assets/Art/UI/Backgrounds/UI_KitchenBackdrop.png");
                ConfigureSprite("Assets/Art/UI/Backgrounds/UI_KitchenBackdrop.png", false);
            }
            if (File.Exists("Assets/Art/UI/Backgrounds/UI_StoreDiningBackdrop.jpg"))
            {
                AssetDatabase.ImportAsset("Assets/Art/UI/Backgrounds/UI_StoreDiningBackdrop.jpg");
                ConfigureSprite("Assets/Art/UI/Backgrounds/UI_StoreDiningBackdrop.jpg", false);
            }
            AssetDatabase.Refresh();
        }

        static void ConfigureSprite(string path, bool sliced)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            if (sliced)
            {
                importer.spriteBorder = new Vector4(8, 8, 8, 8);
            }
            importer.SaveAndReimport();
        }

        static void WriteSolidPng(string path, int w, int h, Color color)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static void WriteRoundSlicePng(string path, int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = radius;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float ax = Mathf.Min(x, size - 1 - x);
                float ay = Mathf.Min(y, size - 1 - y);
                float a = 1f;
                if (ax < r && ay < r)
                {
                    float dx = r - ax;
                    float dy = r - ay;
                    a = (dx * dx + dy * dy) <= r * r ? 1f : 0f;
                }
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
#endif
