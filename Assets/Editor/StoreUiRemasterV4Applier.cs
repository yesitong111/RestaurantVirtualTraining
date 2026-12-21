#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.UI.TrainingApp;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>V4 UI 观感加强。不改培训流程绑定，不复制外部游戏 UI。</summary>
    public static class StoreUiRemasterV4Applier
    {
        [MenuItem("RestaurantVirtualTraining/UI/Spatial V4 Commercial Pass")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            var skin = TrainingUiFormalSkinApplier.Apply();
            var canvas = GameObject.Find("TrainingUI_Canvas");
            if (canvas == null) return "FAIL canvas missing; skin=" + skin;

            var round = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Skin/UI_Round8.png");
            var menu = canvas.transform.Find("Panel_MainMenu");
            if (menu != null)
            {
                var backdrop = menu.Find("KitchenBackdrop");
                if (backdrop != null) backdrop.gameObject.SetActive(false);
                var menuImage = menu.GetComponent<Image>();
                if (menuImage != null)
                {
                    var c = menuImage.color;
                    c.a = 0.28f;
                    menuImage.color = c;
                }
                var card = menu.Find("MainCard");
                if (card != null)
                {
                    EnsureBrand(card, round);
                    StyleMenuCard(card, round);
                    var title = card.Find("Title")?.GetComponent<TMP_Text>();
                    if (title != null)
                    {
                        title.text = "米线大王";
                        title.fontSize = 56;
                        title.fontStyle = FontStyles.Bold;
                        title.color = new Color(0.18f, 0.12f, 0.10f, 1f);
                    }
                    var intro = card.Find("Intro")?.GetComponent<TMP_Text>();
                    if (intro != null)
                    {
                        intro.text = "米线餐饮岗位虚拟仿真培训\n按门店动线完成煮面、装碗、汤底与鸡汤";
                        intro.fontSize = 16;
                        intro.color = new Color(0.32f, 0.28f, 0.24f, 1f);
                        var introRt = intro.rectTransform;
                        introRt.anchorMin = new Vector2(0.5f, 0.5f);
                        introRt.anchorMax = new Vector2(0.5f, 0.5f);
                        introRt.pivot = new Vector2(0.5f, 0.5f);
                        introRt.anchoredPosition = new Vector2(0f, 208f);
                        introRt.sizeDelta = new Vector2(380f, 40f);
                    }
                }
                EnsureFade(menu.gameObject);
            }

            foreach (var panelName in new[] { "Panel_ModuleSelect", "Panel_OrderSelect", "Panel_Pause", "Panel_Result", "Panel_TrainingHud" })
            {
                var panel = canvas.transform.Find(panelName);
                if (panel != null) EnsureFade(panel.gameObject);
            }

            int buttons = 0;
            foreach (var button in canvas.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponent<UiButtonMotion>() == null)
                    button.gameObject.AddComponent<UiButtonMotion>();
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 0.96f, 0.90f, 1f);
                colors.pressedColor = new Color(0.86f, 0.78f, 0.70f, 1f);
                colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.55f);
                colors.fadeDuration = 0.08f;
                button.colors = colors;
                buttons++;
            }

            var hud = canvas.transform.Find("Panel_TrainingHud");
            HideDuplicateHudLines(hud);
            TightenHud(hud, round);
            MarkMenuButtons(menu, round);
            var strip = hud != null ? hud.Find("ProductOpStrip") : null;
            if (strip != null) strip.gameObject.SetActive(false);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "OK UI V4 buttons=" + buttons + " skin=" + skin;
        }

        static void StyleMenuCard(Transform card, Sprite round)
        {
            var rt = card as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(48f, 0f);
                rt.sizeDelta = new Vector2(460f, 620f);
            }
            var img = card.GetComponent<Image>();
            if (img != null)
            {
                if (round != null)
                {
                    img.sprite = round;
                    img.type = Image.Type.Sliced;
                }
                img.color = new Color(0.98f, 0.96f, 0.93f, 0.94f);
            }
            var shadow = card.GetComponent<Shadow>();
            if (shadow == null) shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.08f, 0.06f, 0.05f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -8f);

            foreach (var button in card.GetComponentsInChildren<Button>(true))
            {
                var label = button.GetComponentInChildren<TMP_Text>(true);
                string text = label != null ? label.text : button.name;
                bool primary = text.Contains("开始培训") || text.Contains("岗位考核") || button.name.Contains("StartTraining") || button.name.Contains("StartExam");
                var brt = button.transform as RectTransform;
                if (brt != null) brt.sizeDelta = new Vector2(Mathf.Max(brt.sizeDelta.x, 320f), 48f);
                var bimg = button.GetComponent<Image>();
                if (bimg != null && round != null)
                {
                    bimg.sprite = round;
                    bimg.type = Image.Type.Sliced;
                    bimg.color = primary ? new Color(0.72f, 0.28f, 0.20f, 1f) : new Color(0.93f, 0.90f, 0.86f, 1f);
                }
                if (label != null)
                {
                    label.fontSize = 22;
                    label.color = primary ? Color.white : new Color(0.22f, 0.18f, 0.16f, 1f);
                }
            }
        }

        static void EnsureBrand(Transform card, Sprite round)
        {
            var brand = card.Find("BrandMark_V4");
            if (brand == null)
            {
                var go = new GameObject("BrandMark_V4", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(card, false);
                brand = go.transform;
            }
            var rt = brand.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(72, 28);
            rt.anchoredPosition = new Vector2(0, -18);
            var img = brand.GetComponent<Image>();
            img.sprite = round;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.78f, 0.35f, 0.23f, 1f);

            var labelT = brand.Find("BowlLabel");
            if (labelT == null)
            {
                var labelGo = new GameObject("BowlLabel", typeof(RectTransform));
                labelGo.transform.SetParent(brand, false);
                labelT = labelGo.transform;
                labelGo.AddComponent<TextMeshProUGUI>();
            }
            var lrt = labelT.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            var tmp = labelT.GetComponent<TextMeshProUGUI>();
            tmp.text = "碗";
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 16;
            tmp.color = Color.white;
        }

        static void EnsureFade(GameObject panel)
        {
            if (panel.GetComponent<CanvasGroup>() == null)
                panel.AddComponent<CanvasGroup>();
            if (panel.GetComponent<UiPanelFade>() == null)
                panel.AddComponent<UiPanelFade>();
        }

        static void HideDuplicateHudLines(Transform hud)
        {
            if (hud == null) return;
            // 底部旧状态条若与主任务卡重复，关闭重复行，保留主卡与交互提示。
            foreach (var tmp in hud.GetComponentsInChildren<TMP_Text>(true))
            {
                if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;
                if (tmp.text.Contains("订单:") && tmp.transform.parent != null && tmp.transform.parent.name.Contains("Bottom"))
                    tmp.gameObject.SetActive(false);
            }

            var product = hud.Find("BrothStock_ProductPanel");
            if (product != null)
            {
                foreach (var tmp in product.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (tmp != null && tmp.text != null && tmp.text.StartsWith("步骤"))
                        tmp.gameObject.SetActive(false);
                }
            }

            var bottomStep = hud.Find("BottomBar/StepText");
            if (bottomStep != null) bottomStep.gameObject.SetActive(false);
            var leftStep = hud.Find("BrothStock_ProductPanel/Step");
            if (leftStep != null) leftStep.gameObject.SetActive(false);
            var leftDetail = hud.Find("BrothStock_ProductPanel/Detail");
            if (leftDetail != null) leftDetail.gameObject.SetActive(false);
            var bottomTask = hud.Find("BottomBar/TaskText");
            if (bottomTask != null) bottomTask.gameObject.SetActive(true);

            var bottomOrder = hud.Find("BottomBar/OrderText");
            if (bottomOrder != null) bottomOrder.gameObject.SetActive(false);
        }

        static void TightenHud(Transform hud, Sprite round)
        {
            if (hud == null) return;
            var card = hud.Find("TaskCard") ?? hud.Find("LeftPanel") ?? hud.Find("BrothStock_ProductPanel");
            if (card is RectTransform rt)
            {
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(24f, -24f);
                rt.sizeDelta = new Vector2(360f, 168f);
                var img = card.GetComponent<Image>();
                if (img != null && round != null)
                {
                    img.sprite = round;
                    img.type = Image.Type.Sliced;
                    img.color = new Color(0.12f, 0.14f, 0.15f, 0.78f);
                }
            }
        }

        static void MarkMenuButtons(Transform menu, Sprite round)
        {
            if (menu == null) return;
            foreach (var button in menu.GetComponentsInChildren<Button>(true))
            {
                var mark = button.transform.Find("IconMark_V4");
                if (mark == null)
                {
                    var go = new GameObject("IconMark_V4", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(button.transform, false);
                    mark = go.transform;
                }
                var rt = mark.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(10f, 28f);
                rt.anchoredPosition = new Vector2(16f, 0f);
                var img = mark.GetComponent<Image>();
                img.sprite = round;
                img.type = Image.Type.Sliced;
                img.color = new Color(0.78f, 0.35f, 0.23f, 1f);
                img.raycastTarget = false;
            }
        }
    }
}
#endif
