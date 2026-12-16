#if UNITY_EDITOR
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.UI.TrainingApp;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// P3：UGUI 产品化手感（主菜单/模块/HUD/暂停/成绩）+ 挂接汤勺面篮反馈。
    /// 不引入 UI Toolkit；不改 Time.timeScale。
    /// </summary>
    public static class TrainingUiP3ProductPassApplier
    {
        const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";

        static readonly Color Ink = Hex("20282B");
        static readonly Color Paper = Hex("F4F0E8");
        static readonly Color Accent = Hex("C75A3A");
        static readonly Color Gold = Hex("D9A441");
        static readonly Color InkMuted = new Color(0.125f, 0.157f, 0.169f, 0.78f);
        static readonly Color Overlay = new Color(0.08f, 0.1f, 0.11f, 0.64f);

        [MenuItem("RestaurantVirtualTraining/UI/P3 Product Pass + Feel Feedback")]
        public static void ApplyFromMenu()
        {
            var msg = Apply();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("P3 UI Product Pass", msg, "OK");
        }

        public static string Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.Replace('\\', '/').EndsWith("KitchenFullWorkflow_IntegrationPrototype.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Re-apply formal baseline then product deltas
            TrainingUiFormalSkinApplier.Apply();

            var report = new StringBuilder();
            report.AppendLine("P3 UI Product Pass");

            var white = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Skin/UI_White.png");
            var round = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Skin/UI_Round8.png");
            var canvas = GameObject.Find("TrainingUI_Canvas");
            if (canvas == null) return "FAIL: TrainingUI_Canvas missing";

            report.AppendLine(PolishMainMenu(canvas.transform.Find("Panel_MainMenu"), white, round));
            report.AppendLine(PolishModuleSelect(canvas.transform.Find("Panel_ModuleSelect"), white, round));
            report.AppendLine(PolishHud(canvas.transform.Find("Panel_TrainingHud"), white, round));
            report.AppendLine(PolishPause(canvas.transform.Find("Panel_Pause"), white, round));
            report.AppendLine(PolishResult(canvas.transform.Find("Panel_Result"), white, round));
            report.AppendLine(EnsureFeelFeedback(canvas));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report.AppendLine("scene saved; Toolkit unused; timeScale untouched");
            return report.ToString();
        }

        static string PolishMainMenu(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return "MainMenu: missing";
            SetImage(panel, Overlay, white);
            var card = panel.Find("MainCard") as RectTransform;
            if (card == null) return "MainMenu: no card";

            card.sizeDelta = new Vector2(660, 740);
            card.anchoredPosition = new Vector2(-240, 0);

            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.text = "米线餐饮岗位\n虚拟仿真培训";
                title.fontSize = 40;
                title.fontStyle = FontStyles.Bold;
                title.color = Ink;
                title.alignment = TextAlignmentOptions.Center;
                title.textWrappingMode = TextWrappingModes.Normal;
                var tr = title.rectTransform;
                tr.anchorMin = new Vector2(0.08f, 0.72f);
                tr.anchorMax = new Vector2(0.92f, 0.92f);
                tr.offsetMin = Vector2.zero;
                tr.offsetMax = Vector2.zero;
            }

            var intro = card.Find("Intro")?.GetComponent<TMP_Text>();
            if (intro != null)
            {
                intro.text = "第一人称厨房实训 · 培训 / 考核双模式";
                intro.fontSize = 17;
                intro.color = InkMuted;
                intro.alignment = TextAlignmentOptions.Center;
            }

            // Brand strip under intro — keep clear of primary CTAs
            var brandGo = EnsureChild(card, "BrandStrip", typeof(Image));
            var brt = brandGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.22f, 0.655f);
            brt.anchorMax = new Vector2(0.78f, 0.662f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            SetImage(brandGo.transform, Gold, white);

            StylePrimary(card.Find("Btn_StartTraining"), round, white, "开始培训");
            StylePrimary(card.Find("Btn_StationAssessment"), round, white, null);
            return "MainMenu: brand hierarchy + CTA polish";
        }

        static string PolishModuleSelect(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return "ModuleSelect: missing";
            SetImage(panel, Overlay, white);
            var card = panel.Find("ModuleCard") as RectTransform;
            if (card == null) return "ModuleSelect: no card";

            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.text = "选择训练模块";
                title.fontSize = 36;
                title.color = Ink;
            }

            ColorizeModuleAccent(card, "Btn_Module_ChickenStock", Hex("B86B3A"), white);
            ColorizeModuleAccent(card, "Btn_Module_Broth", Accent, white);
            ColorizeModuleAccent(card, "Btn_Module_Noodle", Hex("3F7F6E"), white);

            StylePrimary(card.Find("Btn_Module_FullWorkflow"), round, white, "全流程联训");
            return "ModuleSelect: per-module accent + title";
        }

        static void ColorizeModuleAccent(Transform card, string btnName, Color accent, Sprite white)
        {
            var btn = card.Find(btnName);
            if (btn == null) return;
            var bar = btn.Find("CardAccent");
            if (bar != null) SetImage(bar, accent, white);
            var label = btn.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.color = Ink;
        }

        static string PolishHud(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return "HUD: missing";
            var top = panel.Find("TopBar") as RectTransform;
            if (top != null)
            {
                top.sizeDelta = new Vector2(0, 68);
                SetImage(top, new Color(Ink.r, Ink.g, Ink.b, 0.96f), white);
                StyleTmp(top.Find("ModeText"), Paper, 17, FontStyles.Bold);
                StyleTmp(top.Find("TimeText"), Gold, 17, FontStyles.Bold);
            }

            var bottom = panel.Find("BottomBar") as RectTransform;
            if (bottom != null)
            {
                bottom.anchorMin = new Vector2(0f, 0f);
                bottom.anchorMax = new Vector2(0.46f, 0f);
                bottom.pivot = new Vector2(0f, 0f);
                bottom.sizeDelta = new Vector2(0, 136);
                bottom.anchoredPosition = new Vector2(16, 16);
                SetImage(bottom, new Color(Ink.r, Ink.g, Ink.b, 0.96f), round);

                // xmin,xmax,ymin,ymax — must keep horizontal span or TMP wraps as vertical glyphs
                SetStretch(bottom.Find("TaskText") as RectTransform, 0.04f, 0.72f, 0.72f, 0.95f);
                SetStretch(bottom.Find("StepText") as RectTransform, 0.04f, 0.72f, 0.42f, 0.70f);
                SetStretch(bottom.Find("PromptText") as RectTransform, 0.04f, 0.72f, 0.08f, 0.40f);
                StyleTmp(bottom.Find("TaskText"), Paper, 15, FontStyles.Normal);
                StyleTmp(bottom.Find("StepText"), Paper, 18, FontStyles.Bold);
                StyleTmp(bottom.Find("PromptText"), new Color(Paper.r, Paper.g, Paper.b, 0.88f), 15, FontStyles.Normal);
                StyleTmp(bottom.Find("ProgressLabel"), Gold, 15, FontStyles.Bold);

                var finish = bottom.Find("Btn_Finish") as RectTransform;
                if (finish != null)
                {
                    finish.anchorMin = new Vector2(1, 1);
                    finish.anchorMax = new Vector2(1, 1);
                    finish.pivot = new Vector2(1, 1);
                    finish.anchoredPosition = new Vector2(-10, -8);
                    finish.sizeDelta = new Vector2(132, 36);
                }
            }

            return "HUD: fixed dock text anchors + denser bars";
        }

        static void SetStretch(RectTransform rt, float xmin, float xmax, float ymin, float ymax)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(xmin, ymin);
            rt.anchorMax = new Vector2(xmax, ymax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static string PolishPause(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return "Pause: missing";
            SetImage(panel, new Color(0.06f, 0.07f, 0.08f, 0.68f), white);
            var card = panel.Find("PauseCard") as RectTransform;
            if (card == null) return "Pause: no card";
            card.sizeDelta = new Vector2(420, 360);
            SetImage(card, Opaque(Paper), round);
            StyleTmp(card.Find("Title"), Ink, 38, FontStyles.Bold);
            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null) title.text = "暂停";
            StylePrimary(card.Find("Btn_Resume"), round, white, "继续培训");
            StyleSecondaryReadable(card.Find("Btn_Restart"), round, white);
            StyleGhostReadable(card.Find("Btn_PauseToMenu"), round, white);
            return "Pause: clearer resume CTA + contrast";
        }

        static string PolishResult(Transform panel, Sprite white, Sprite round)
        {
            if (panel == null) return "Result: missing";
            SetImage(panel, Overlay, white);
            var card = panel.Find("ResultCard") as RectTransform;
            if (card == null) return "Result: no card";
            card.sizeDelta = new Vector2(700, 600);
            SetImage(card, Opaque(Paper), round);

            StyleTmp(card.Find("Title"), Ink, 36, FontStyles.Bold);
            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null) title.text = "培训成绩报告";

            var summary = card.Find("Summary")?.GetComponent<TMP_Text>();
            if (summary != null)
            {
                summary.fontSize = 22;
                summary.color = Ink;
                summary.alignment = TextAlignmentOptions.Center;
            }

            // Score plate for report feel
            var plate = EnsureChild(card, "ScorePlate", typeof(Image));
            var prt = plate.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.12f, 0.52f);
            prt.anchorMax = new Vector2(0.88f, 0.72f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            SetImage(plate.transform, new Color(Ink.r, Ink.g, Ink.b, 0.06f), round);

            StylePrimary(card.Find("Btn_Retry"), round, white, "再试一次");
            StyleGhostReadable(card.Find("Btn_ResultMenu"), round, white);
            return "Result: report title + score plate";
        }

        static void StyleSecondaryReadable(Transform t, Sprite round, Sprite white)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = round != null ? round : white;
                img.type = Image.Type.Sliced;
                img.color = new Color(0.93f, 0.90f, 0.86f, 1f);
            }
            var tmp = t.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) { tmp.color = Ink; tmp.fontSize = 18; tmp.fontStyle = FontStyles.Bold; }
        }

        static void StyleGhostReadable(Transform t, Sprite round, Sprite white)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = round != null ? round : white;
                img.type = Image.Type.Sliced;
                img.color = new Color(1f, 1f, 1f, 0.92f);
            }
            var tmp = t.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) { tmp.color = Ink; tmp.fontSize = 18; }
        }

        static string EnsureFeelFeedback(GameObject canvas)
        {
            var existing = Object.FindObjectsByType<TrainingStationFeelFeedback>(FindObjectsInactive.Include);
            TrainingStationFeelFeedback feel = existing != null && existing.Length > 0 ? existing[0] : null;
            if (feel == null)
            {
                var host = canvas;
                feel = host.AddComponent<TrainingStationFeelFeedback>();
            }

            // Force serialized refs via script_eval-friendly public path: use SerializedObject
            var so = new SerializedObject(feel);
            var prompt = canvas.transform.Find("Panel_TrainingHud/BottomBar/PromptText");
            if (prompt != null)
                so.FindProperty("flashPrompt").objectReferenceValue = prompt.GetComponent<TMP_Text>();

            var ladle = Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothLadleController>();
            if (ladle != null)
                so.FindProperty("ladleVisual").objectReferenceValue = ladle.transform;

            var basket = Object.FindAnyObjectByType<RestaurantVirtualTraining.Interaction.NoodleBasketInteractable>();
            if (basket != null)
            {
                so.FindProperty("basketVisual").objectReferenceValue = basket.transform;
                so.FindProperty("basketInteractable").objectReferenceValue = basket;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feel);
            return "FeelFeedback: wired to PromptText + ladle/basket";
        }

        static void StylePrimary(Transform t, Sprite round, Sprite white, string label)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = round != null ? round : white;
                img.type = Image.Type.Sliced;
                img.color = Accent;
            }
            var btn = t.GetComponent<Button>();
            if (btn != null)
            {
                var c = btn.colors;
                c.normalColor = Color.white;
                c.highlightedColor = new Color(1f, 0.95f, 0.9f, 1f);
                c.pressedColor = new Color(0.9f, 0.85f, 0.8f, 1f);
                btn.colors = c;
            }
            var tmp = t.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null)
            {
                if (!string.IsNullOrEmpty(label)) tmp.text = label;
                tmp.color = Paper;
                tmp.fontSize = 20;
                tmp.fontStyle = FontStyles.Bold;
            }
        }

        static void StyleTmp(Transform t, Color c, float size, FontStyles style)
        {
            if (t == null) return;
            var tmp = t.GetComponent<TMP_Text>();
            if (tmp == null) return;
            tmp.color = c;
            tmp.fontSize = size;
            tmp.fontStyle = style;
        }

        static void SetImage(Transform t, Color c, Sprite sprite)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            if (img == null) img = t.gameObject.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            img.color = c;
        }

        static Color Opaque(Color c)
        {
            c.a = 1f;
            return c;
        }

        static GameObject EnsureChild(Transform parent, string name, params System.Type[] types)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(name, types);
            go.transform.SetParent(parent, false);
            return go;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out var c);
            return c;
        }
    }
}
#endif
