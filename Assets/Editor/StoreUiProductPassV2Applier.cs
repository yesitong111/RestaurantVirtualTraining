#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.UI.TrainingApp;

namespace RestaurantVirtualTraining.EditorTools
{
    /// <summary>
    /// V0.4.1 UI 产品化。保留原按钮与流程绑定，只重做视觉、菜单摄像机和报告排版。
    /// </summary>
    public static class StoreUiProductPassV2Applier
    {
        const string SkinDir = "Assets/Art/UI/ProductV2";
        const string CardDir = "Assets/Art/UI/Cards";
        const string FontPath = "Assets/Fonts/TMP_MSYH_Dynamic.asset";

        static readonly Color Ink = Hex("1C2422");
        static readonly Color Paper = Hex("F6F1E8");
        static readonly Color PaperDeep = Hex("E7DFD2");
        static readonly Color Accent = Hex("C4512C");
        static readonly Color Gold = Hex("C8963E");
        static readonly Color Jade = Hex("2F6F68");
        static readonly Color Danger = Hex("9C3B32");
        static readonly Color Overlay = new Color(0.063f, 0.086f, 0.078f, 0.72f);
        static readonly Color HudGlass = new Color(0.078f, 0.110f, 0.102f, 0.90f);

        [MenuItem("RestaurantVirtualTraining/UI/Product Pass V2")]
        public static void ApplyFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            EnsureSprites();
            var canvas = GameObject.Find("TrainingUI_Canvas");
            if (canvas == null) return "FAIL canvas missing";

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var round16 = LoadSprite(SkinDir + "/UI_Round16.png");
            var round12 = LoadSprite(SkinDir + "/UI_Round12.png");
            var round8 = LoadSprite(SkinDir + "/UI_Round8.png");

            StyleMainMenu(canvas.transform.Find("Panel_MainMenu"), font, round16, round12);
            StyleModuleSelect(canvas.transform.Find("Panel_ModuleSelect"), font, round16, round12);
            StyleSimpleCard(canvas.transform.Find("Panel_OrderSelect"), "OrderCard", "选择实训订单", font, round16, round12);
            StylePause(canvas.transform.Find("Panel_Pause"), font, round16, round12);
            StyleResult(canvas.transform.Find("Panel_Result"), font, round16, round12, round8);
            StyleInfo(canvas.transform.Find("Panel_IngredientKnowledge"), "KnowledgeCard", font, round16, round12);
            StyleInfo(canvas.transform.Find("Panel_Instructions"), "InstructionsCard", font, round16, round12);
            StyleHud(canvas.transform.Find("Panel_TrainingHud"), font, round12, round8);
            StyleLegacyPrompt(font, round8);
            EnsureMenuCamera();
            WireButtons(canvas);
            EnsureFocus(canvas.transform);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "OK UI Product V2g";
        }

        static void StyleMainMenu(Transform menu, TMP_FontAsset font, Sprite round16, Sprite round12)
        {
            if (menu == null) return;
            Stretch(menu as RectTransform);
            var menuImage = menu.GetComponent<Image>();
            if (menuImage != null)
            {
                menuImage.color = new Color(0f, 0f, 0f, 0f);
                menuImage.raycastTarget = false;
            }

            var backdrop = menu.Find("KitchenBackdrop");
            if (backdrop != null) backdrop.gameObject.SetActive(false);

            var wash = EnsureImage(menu, "LeftWash", round16);
            var washRt = wash.rectTransform;
            washRt.anchorMin = new Vector2(0f, 0f);
            washRt.anchorMax = new Vector2(0.46f, 1f);
            washRt.offsetMin = Vector2.zero;
            washRt.offsetMax = Vector2.zero;
            wash.sprite = null;
            wash.color = new Color(0.07f, 0.09f, 0.08f, 0.62f);
            wash.raycastTarget = false;
            wash.transform.SetAsFirstSibling();

            var card = menu.Find("MainCard");
            if (card == null) return;
            var cardRt = card as RectTransform;
            cardRt.anchorMin = new Vector2(0f, 0f);
            cardRt.anchorMax = new Vector2(0f, 1f);
            cardRt.pivot = new Vector2(0f, 0.5f);
            cardRt.anchoredPosition = new Vector2(36f, 0f);
            cardRt.sizeDelta = new Vector2(560f, -72f);
            Paint(card, round16, new Color(Paper.r, Paper.g, Paper.b, 0.94f));
            EnsureShadow(card.gameObject, 0.38f, new Vector2(0f, -10f));

            Hide(card, "AccentBar");
            Hide(card, "BrandStrip");
            Hide(card, "BrandMark_V4");

            var brand = EnsureImage(card, "BrandBowl", LoadSprite(SkinDir + "/Icon_Bowl.png"));
            Place(brand.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(64f, 64f));
            brand.color = Accent;
            brand.raycastTarget = false;

            var eyebrow = EnsureText(card, "Eyebrow", font, "米线餐饮岗位虚拟仿真培训", 16, Ink, FontStyles.Normal);
            Place(eyebrow.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(112f, -36f), new Vector2(-148f, 28f));

            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                StyleText(title, font, "米线大王", 52, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
                Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(36f, -96f), new Vector2(-72f, 64f));
            }

            var intro = card.Find("Intro")?.GetComponent<TMP_Text>();
            if (intro != null)
            {
                StyleText(intro, font, "第一人称门店实训。按岗位动线完成认知、制作与考核。", 18, new Color(0.28f, 0.26f, 0.22f, 1f), FontStyles.Normal, TextAlignmentOptions.Left);
                intro.textWrappingMode = TextWrappingModes.Normal;
                Place(intro.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(36f, -164f), new Vector2(-72f, 52f));
            }

            var rule = EnsureImage(card, "BrandRule", null);
            Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -228f), new Vector2(72f, 3f));
            rule.color = Gold;
            rule.raycastTarget = false;

            StyleActionButton(card.Find("Btn_StartTraining"), "开始培训", true, font, round12, LoadSprite(SkinDir + "/Icon_Play.png"));
            PlaceButton(card.Find("Btn_StartTraining"), 36f, -252f, 488f, 56f);

            PlaceModuleCard(card, "Card_Knowledge", "Btn_IngredientKnowledge", "食材设备认知", "认识鸡汤机、汤底工位与米线设备。", "Card_Knowledge.png", "Icon_Book.png", font, round12, 36f, -328f);
            PlaceModuleCard(card, "Card_Noodle", "Btn_NoodlePractice", "米线制作实训", "按订单完成煮面、汤底与装碗。", "Card_Noodle.png", "Icon_Noodle.png", font, round12, 36f, -500f);
            PlaceModuleCard(card, "Card_Assessment", "Btn_StationAssessment", "岗位考核", "按考核流程完成关键节点并查看报告。", "Card_Assessment.png", "Icon_Clipboard.png", font, round12, 36f, -672f);

            StyleActionButton(card.Find("Btn_Instructions"), "操作说明", false, font, round12, null);
            PlaceButton(card.Find("Btn_Instructions"), 36f, -856f, 232f, 48f);
            StyleActionButton(card.Find("Btn_Exit"), "退出", false, font, round12, null);
            PlaceButton(card.Find("Btn_Exit"), 292f, -856f, 232f, 48f);

            var version = EnsureText(card, "VersionStamp", font, "米线大王  ·  V0.4.1", 14, new Color(0.38f, 0.34f, 0.30f, 1f), FontStyles.Normal);
            Place(version.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(36f, 18f), new Vector2(-72f, 24f));

            EnsureFade(menu.gameObject);
            EnsureFocus(menu, card.Find("Btn_StartTraining"));
        }

        static void PlaceModuleCard(Transform card, string cardName, string buttonName, string title, string blurb, string photo, string icon, TMP_FontAsset font, Sprite round, float x, float y)
        {
            var button = card.Find(buttonName);
            if (button == null)
            {
                var existingHost = card.Find(cardName);
                if (existingHost != null) button = existingHost.Find(buttonName);
            }
            if (button == null) return;
            var host = EnsureRect(card, cardName);
            Place(host, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, y), new Vector2(488f, 156f));
            Paint(host, round, PaperDeep);
            EnsureShadow(host.gameObject, 0.22f, new Vector2(0f, -4f));

            var photoImg = EnsureImage(host, "Photo", LoadSprite(CardDir + "/" + photo));
            Place(photoImg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(148f, -20f));
            photoImg.color = Color.white;
            photoImg.preserveAspect = false;
            photoImg.raycastTarget = false;
            if (photoImg.sprite == null)
            {
                var loaded = LoadSprite(CardDir + "/" + photo);
                if (loaded != null) photoImg.sprite = loaded;
            }
            photoImg.color = photoImg.sprite == null ? Jade : Color.white;

            button.SetParent(host, false);
            var brt = button as RectTransform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            var bimg = button.GetComponent<Image>();
            if (bimg != null)
            {
                bimg.sprite = round;
                bimg.type = Image.Type.Sliced;
                bimg.color = new Color(1f, 1f, 1f, 0.02f);
            }

            Hide(button, "Accent");
            Hide(button, "GoldTop");
            Hide(button, "IconMark_V4");

            var iconImg = EnsureImage(button, "Icon", LoadSprite(SkinDir + "/" + icon));
            Place(iconImg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(172f, -16f), new Vector2(28f, 28f));
            iconImg.color = Accent;
            iconImg.raycastTarget = false;

            var label = button.Find("Label")?.GetComponent<TMP_Text>();
            if (label != null)
            {
                StyleText(label, font, title, 24, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
                Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(208f, -14f), new Vector2(-120f, 32f));
            }

            var blurbText = EnsureText(button, "Blurb", font, blurb, 16, new Color(0.30f, 0.28f, 0.24f, 1f), FontStyles.Normal);
            blurbText.textWrappingMode = TextWrappingModes.Normal;
            Place(blurbText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(172f, -54f), new Vector2(-196f, 52f));

            var status = EnsureText(button, "Status", font, "进入后开始", 14, Jade, FontStyles.Normal);
            Place(status.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(172f, 16f), new Vector2(-250f, 24f));

            var enter = EnsureText(button, "EnterHint", font, "进入", 16, Accent, FontStyles.Bold);
            Place(enter.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 14f), new Vector2(64f, 28f));
            enter.alignment = TextAlignmentOptions.Right;
        }

        static void StyleModuleSelect(Transform panel, TMP_FontAsset font, Sprite round16, Sprite round12)
        {
            if (panel == null) return;
            Stretch(panel as RectTransform);
            var bg = panel.GetComponent<Image>();
            if (bg != null) bg.color = Overlay;

            var card = panel.Find("ModuleCard");
            if (card == null) return;
            var rt = card as RectTransform;
            rt.anchorMin = new Vector2(0.06f, 0.08f);
            rt.anchorMax = new Vector2(0.94f, 0.92f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            Paint(card, round16, Paper);
            EnsureShadow(card.gameObject, 0.4f, new Vector2(0f, -12f));

            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                StyleText(title, font, "选择训练模块", 32, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
                Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(-72f, 44f));
            }

            var sub = EnsureText(card, "Subtitle", font, "选择工位后进入对应实训。", 16, new Color(0.32f, 0.28f, 0.24f, 1f), FontStyles.Normal);
            Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(36f, -74f), new Vector2(-72f, 28f));

            StyleStationCard(card.Find("Btn_Module_ChickenStock"), "鸡汤熬制", "整鸡投放、香料与文火出汤。", "Card_Chicken.png", "Icon_Bowl.png", font, round12, 0.04f);
            StyleStationCard(card.Find("Btn_Module_Broth"), "汤底调制", "按订单完成舀汤、料包与配菜。", "Card_Broth.png", "Icon_Noodle.png", font, round12, 0.36f);
            StyleStationCard(card.Find("Btn_Module_Noodle"), "米线煮制与装碗", "煮面、装碗并完成出餐。", "Card_Noodle.png", "Icon_Play.png", font, round12, 0.68f);

            StyleActionButton(card.Find("Btn_Module_FullWorkflow"), "全流程联训", true, font, round12, LoadSprite(SkinDir + "/Icon_Play.png"));
            var full = card.Find("Btn_Module_FullWorkflow") as RectTransform;
            if (full != null)
            {
                full.anchorMin = new Vector2(0.04f, 0.06f);
                full.anchorMax = new Vector2(0.46f, 0.06f);
                full.pivot = new Vector2(0f, 0f);
                full.anchoredPosition = Vector2.zero;
                full.sizeDelta = new Vector2(0f, 52f);
            }

            StyleActionButton(card.Find("Btn_Module_Back"), "返回主界面", false, font, round12, null);
            var back = card.Find("Btn_Module_Back") as RectTransform;
            if (back != null)
            {
                back.anchorMin = new Vector2(0.54f, 0.06f);
                back.anchorMax = new Vector2(0.96f, 0.06f);
                back.pivot = new Vector2(0f, 0f);
                back.anchoredPosition = Vector2.zero;
                back.sizeDelta = new Vector2(0f, 52f);
            }

            EnsureFade(panel.gameObject);
            EnsureFocus(panel, card.Find("Btn_Module_ChickenStock"));
        }

        static void StyleStationCard(Transform button, string title, string blurb, string photo, string icon, TMP_FontAsset font, Sprite round, float anchorX)
        {
            if (button == null) return;
            var rt = button as RectTransform;
            rt.anchorMin = new Vector2(anchorX, 0.20f);
            rt.anchorMax = new Vector2(anchorX + 0.28f, 0.82f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            Paint(button, round, PaperDeep);
            EnsureShadow(button.gameObject, 0.24f, new Vector2(0f, -6f));
            Hide(button, "Accent");
            Hide(button, "CardAccent");

            var photoImg = EnsureImage(button, "Photo", LoadSprite(CardDir + "/" + photo));
            var prt = photoImg.rectTransform;
            prt.anchorMin = new Vector2(0.06f, 0.46f);
            prt.anchorMax = new Vector2(0.94f, 0.94f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            photoImg.color = photoImg.sprite == null ? Jade : Color.white;
            photoImg.raycastTarget = false;

            var iconImg = EnsureImage(button, "Icon", LoadSprite(SkinDir + "/" + icon));
            Place(iconImg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 78f), new Vector2(28f, 28f));
            iconImg.color = Accent;
            iconImg.raycastTarget = false;

            var label = button.Find("Label")?.GetComponent<TMP_Text>();
            if (label != null)
            {
                StyleText(label, font, title, 22, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
                var lrt = label.rectTransform;
                lrt.anchorMin = new Vector2(0.08f, 0.28f);
                lrt.anchorMax = new Vector2(0.92f, 0.44f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
            }

            var blurbText = EnsureText(button, "Blurb", font, blurb, 15, new Color(0.30f, 0.28f, 0.24f, 1f), FontStyles.Normal);
            blurbText.textWrappingMode = TextWrappingModes.Normal;
            var br = blurbText.rectTransform;
            br.anchorMin = new Vector2(0.08f, 0.16f);
            br.anchorMax = new Vector2(0.92f, 0.28f);
            br.offsetMin = Vector2.zero;
            br.offsetMax = Vector2.zero;

            var enter = EnsureText(button, "EnterHint", font, "进入训练", 16, Accent, FontStyles.Bold);
            var er = enter.rectTransform;
            er.anchorMin = new Vector2(0.08f, 0.04f);
            er.anchorMax = new Vector2(0.92f, 0.15f);
            er.offsetMin = Vector2.zero;
            er.offsetMax = Vector2.zero;
        }

        static void StylePause(Transform panel, TMP_FontAsset font, Sprite round16, Sprite round12)
        {
            if (panel == null) return;
            Stretch(panel as RectTransform);
            var bg = panel.GetComponent<Image>();
            if (bg != null) bg.color = Overlay;
            var card = panel.Find("PauseCard");
            if (card == null) return;
            var rt = card as RectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(460f, 420f);
            Paint(card, round16, Paper);
            EnsureShadow(card.gameObject, 0.4f, new Vector2(0f, -10f));

            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                StyleText(title, font, "暂停", 34, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
                Place(title.rectTransform, new Vector2(0.1f, 0.78f), new Vector2(0.9f, 0.94f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            }

            StyleActionButton(card.Find("Btn_Resume"), "继续培训", true, font, round12, LoadSprite(SkinDir + "/Icon_Play.png"));
            PlaceCenterButton(card.Find("Btn_Resume"), 78f);
            StyleActionButton(card.Find("Btn_Restart"), "重新开始", false, font, round12, null);
            PlaceCenterButton(card.Find("Btn_Restart"), 8f);
            StyleActionButton(card.Find("Btn_PauseToMenu"), "返回主界面", false, font, round12, null);
            PlaceCenterButton(card.Find("Btn_PauseToMenu"), -78f);
            EnsureFade(panel.gameObject);
            EnsureFocus(panel, card.Find("Btn_Resume"));
        }

        static void StyleResult(Transform panel, TMP_FontAsset font, Sprite round16, Sprite round12, Sprite round8)
        {
            if (panel == null) return;
            Stretch(panel as RectTransform);
            var bg = panel.GetComponent<Image>();
            if (bg != null) bg.color = Overlay;
            var card = panel.Find("ResultCard");
            if (card == null) return;
            var rt = card as RectTransform;
            rt.anchorMin = new Vector2(0.10f, 0.08f);
            rt.anchorMax = new Vector2(0.90f, 0.92f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Paint(card, round16, Paper);
            EnsureShadow(card.gameObject, 0.4f, new Vector2(0f, -12f));
            Hide(card, "ReportAccent");

            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                StyleText(title, font, "考核报告", 32, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
                Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(36f, -24f), new Vector2(-72f, 42f));
            }

            var plate = card.Find("ScorePlate");
            if (plate != null)
            {
                var prt = plate as RectTransform;
                prt.anchorMin = new Vector2(0.05f, 0.36f);
                prt.anchorMax = new Vector2(0.34f, 0.86f);
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
                Paint(plate, round12, HudGlass);
            }

            var score = EnsureText(card, "ScoreValue", font, "—", 64, Paper, FontStyles.Bold);
            Place(score.rectTransform, new Vector2(0.06f, 0.58f), new Vector2(0.33f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            score.alignment = TextAlignmentOptions.Center;
            var caption = EnsureText(card, "ScoreCaption", font, "完成度", 18, Gold, FontStyles.Normal);
            Place(caption.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.33f, 0.58f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            caption.alignment = TextAlignmentOptions.Center;

            var fillBg = EnsureImage(card, "ScoreTrack", round8);
            var fbrt = fillBg.rectTransform;
            fbrt.anchorMin = new Vector2(0.08f, 0.42f);
            fbrt.anchorMax = new Vector2(0.31f, 0.455f);
            fbrt.offsetMin = Vector2.zero;
            fbrt.offsetMax = Vector2.zero;
            fillBg.color = new Color(1f, 1f, 1f, 0.22f);
            fillBg.raycastTarget = false;
            var fill = EnsureImage(card, "ScoreFill", round8);
            var frt = fill.rectTransform;
            frt.anchorMin = new Vector2(0.08f, 0.42f);
            frt.anchorMax = new Vector2(0.31f, 0.455f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            fill.color = Gold;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;

            var verdict = EnsureText(card, "VerdictText", font, "—", 28, Ink, FontStyles.Bold);
            Place(verdict.rectTransform, new Vector2(0.38f, 0.78f), new Vector2(0.95f, 0.88f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);

            var summary = card.Find("Summary")?.GetComponent<TMP_Text>();
            if (summary != null)
            {
                summary.color = new Color(Ink.r, Ink.g, Ink.b, 0f);
                summary.raycastTarget = false;
            }

            var evidence = EnsureSection(card, "EvidenceText", font, 0.38f, 0.60f, 0.95f, 0.78f);
            var correct = EnsureSection(card, "CorrectText", font, 0.38f, 0.50f, 0.95f, 0.60f);
            var errors = EnsureSection(card, "ErrorStepsText", font, 0.38f, 0.40f, 0.95f, 0.50f);
            var deduction = EnsureSection(card, "DeductionText", font, 0.38f, 0.30f, 0.95f, 0.40f);

            var advice = EnsureText(card, "AdviceText", font, "", 18, Jade, FontStyles.Normal);
            advice.textWrappingMode = TextWrappingModes.Normal;
            advice.alignment = TextAlignmentOptions.TopLeft;
            var art = advice.rectTransform;
            art.anchorMin = new Vector2(0.05f, 0.16f);
            art.anchorMax = new Vector2(0.95f, 0.27f);
            art.offsetMin = Vector2.zero;
            art.offsetMax = Vector2.zero;

            StyleActionButton(card.Find("Btn_Retry"), "重新训练", true, font, round12, LoadSprite(SkinDir + "/Icon_Play.png"));
            var retry = card.Find("Btn_Retry") as RectTransform;
            if (retry != null)
            {
                retry.anchorMin = new Vector2(0.04f, 0.06f);
                retry.anchorMax = new Vector2(0.46f, 0.06f);
                retry.pivot = new Vector2(0f, 0f);
                retry.anchoredPosition = Vector2.zero;
                retry.sizeDelta = new Vector2(0f, 52f);
            }

            StyleActionButton(card.Find("Btn_ResultMenu"), "返回模块选择", false, font, round12, null);
            var back = card.Find("Btn_ResultMenu") as RectTransform;
            if (back != null)
            {
                back.anchorMin = new Vector2(0.54f, 0.06f);
                back.anchorMax = new Vector2(0.96f, 0.06f);
                back.pivot = new Vector2(0f, 0f);
                back.anchoredPosition = Vector2.zero;
                back.sizeDelta = new Vector2(0f, 52f);
            }

            var presenter = panel.GetComponent<UiResultReportPresenterV2>();
            if (presenter == null) presenter = panel.gameObject.AddComponent<UiResultReportPresenterV2>();
            var so = new SerializedObject(presenter);
            so.FindProperty("flow").objectReferenceValue = Object.FindAnyObjectByType<TrainingAppFlowController>();
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("summarySource").objectReferenceValue = summary;
            so.FindProperty("scoreValue").objectReferenceValue = score;
            so.FindProperty("scoreCaption").objectReferenceValue = caption;
            so.FindProperty("verdictText").objectReferenceValue = verdict;
            so.FindProperty("evidenceText").objectReferenceValue = evidence;
            so.FindProperty("correctText").objectReferenceValue = correct;
            so.FindProperty("errorStepsText").objectReferenceValue = errors;
            so.FindProperty("deductionText").objectReferenceValue = deduction;
            so.FindProperty("adviceText").objectReferenceValue = advice;
            so.FindProperty("scoreFill").objectReferenceValue = fill;
            so.FindProperty("retryButton").objectReferenceValue = card.Find("Btn_Retry")?.GetComponent<Button>();
            so.FindProperty("backToModulesButton").objectReferenceValue = card.Find("Btn_ResultMenu")?.GetComponent<Button>();
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureFade(panel.gameObject);
            EnsureFocus(panel, card.Find("Btn_Retry"));
        }

        static void StyleHud(Transform hud, TMP_FontAsset font, Sprite round12, Sprite round8)
        {
            if (hud == null) return;
            Stretch(hud as RectTransform);
            var top = hud.Find("TopBar");
            if (top != null)
            {
                var rt = top as RectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(0f, 72f);
                Paint(top, null, HudGlass);
                StyleHudText(top.Find("ModeText"), font, 15, Gold);
                StyleHudText(top.Find("ModuleText"), font, 18, Paper);
                StyleHudText(top.Find("OrderText"), font, 16, Paper);
                StyleHudText(top.Find("TimeText"), font, 16, Paper);
                StyleHudText(top.Find("ErrorText"), font, 16, new Color(1f, 0.78f, 0.62f, 1f));
                StyleActionButton(top.Find("Btn_Pause"), "暂停", false, font, round12, LoadSprite(SkinDir + "/Icon_Pause.png"));
                var pauseRt = top.Find("Btn_Pause") as RectTransform;
                if (pauseRt != null) pauseRt.sizeDelta = new Vector2(132f, 44f);
            }

            var objective = EnsureRect(hud, "ObjectiveCard");
            var ort = objective;
            ort.anchorMin = new Vector2(0f, 1f);
            ort.anchorMax = new Vector2(0f, 1f);
            ort.pivot = new Vector2(0f, 1f);
            ort.anchoredPosition = new Vector2(24f, -92f);
            ort.sizeDelta = new Vector2(560f, 176f);
            Paint(objective, round12, HudGlass);
            EnsureShadow(objective.gameObject, 0.35f, new Vector2(0f, -3f));

            var bottom = hud.Find("BottomBar");
            if (bottom != null)
            {
                MoveKeep(bottom.Find("TaskText"), objective);
                MoveKeep(bottom.Find("StepText"), objective);
                MoveKeep(bottom.Find("Progress"), objective);
                MoveKeep(bottom.Find("ProgressLabel"), objective);
                var step = bottom.Find("StepText");
                if (step == null) step = objective.Find("StepText");
                if (step != null) step.gameObject.SetActive(true);

                PlaceHudLine(objective.Find("TaskText"), font, 0.08f, 0.68f, 0.94f, 0.94f, 18, Paper);
                PlaceHudLine(objective.Find("StepText"), font, 0.08f, 0.40f, 0.94f, 0.66f, 16, new Color(0.90f, 0.86f, 0.78f, 1f));
                var progress = objective.Find("Progress") as RectTransform;
                if (progress != null)
                {
                    progress.anchorMin = new Vector2(0.08f, 0.14f);
                    progress.anchorMax = new Vector2(0.72f, 0.30f);
                    progress.offsetMin = Vector2.zero;
                    progress.offsetMax = Vector2.zero;
                }
                PlaceHudLine(objective.Find("ProgressLabel"), font, 0.74f, 0.12f, 0.94f, 0.32f, 16, Gold);

                var brt = bottom as RectTransform;
                brt.anchorMin = new Vector2(0.5f, 0f);
                brt.anchorMax = new Vector2(0.5f, 0f);
                brt.pivot = new Vector2(0.5f, 0f);
                brt.anchoredPosition = new Vector2(0f, 24f);
                brt.sizeDelta = new Vector2(920f, 72f);
                Paint(bottom, round12, HudGlass);
                PlaceHudLine(bottom.Find("PromptText"), font, 0.03f, 0.12f, 0.78f, 0.88f, 16, Paper);
                StyleProgress(objective.Find("Progress"));
                var finish = bottom.Find("Btn_Finish") as RectTransform;
                if (finish != null)
                {
                    finish.anchorMin = finish.anchorMax = new Vector2(1f, 0.5f);
                    finish.pivot = new Vector2(1f, 0.5f);
                    finish.anchoredPosition = new Vector2(-12f, 0f);
                    finish.sizeDelta = new Vector2(150f, 40f);
                }
                StyleActionButton(bottom.Find("Btn_Finish"), "结束并结算", false, font, round8, null);
            }

            var station = hud.Find("BrothStock_ProductPanel");
            if (station != null)
            {
                var srt = station as RectTransform;
                srt.anchorMin = srt.anchorMax = new Vector2(1f, 1f);
                srt.pivot = new Vector2(1f, 1f);
                srt.anchoredPosition = new Vector2(-24f, -92f);
                srt.sizeDelta = new Vector2(460f, 196f);
                Paint(station, round12, HudGlass);
                PlaceHudLine(station.Find("Title"), font, 0.06f, 0.78f, 0.94f, 0.96f, 18, Gold);
                PlaceHudLine(station.Find("Station"), font, 0.06f, 0.62f, 0.94f, 0.78f, 16, Paper);
                PlaceHudLine(station.Find("Step"), font, 0.06f, 0.40f, 0.94f, 0.62f, 16, Paper);
                var step = station.Find("Step");
                if (step != null)
                {
                    step.gameObject.SetActive(true);
                    var stepTmp = step.GetComponent<TMP_Text>();
                    if (stepTmp != null) stepTmp.overflowMode = TextOverflowModes.Ellipsis;
                }
                var detail = station.Find("Detail");
                if (detail != null) detail.gameObject.SetActive(false);
                var stationProgress = station.Find("Progress") as RectTransform;
                if (stationProgress != null)
                {
                    stationProgress.anchorMin = new Vector2(0.06f, 0.24f);
                    stationProgress.anchorMax = new Vector2(0.74f, 0.36f);
                    stationProgress.offsetMin = Vector2.zero;
                    stationProgress.offsetMax = Vector2.zero;
                    StyleProgress(stationProgress);
                }
                PlaceHudLine(station.Find("ProgressLabel"), font, 0.76f, 0.22f, 0.94f, 0.38f, 16, Gold);
                var dots = station.Find("StepDots") as RectTransform;
                if (dots != null)
                {
                    dots.anchorMin = new Vector2(0.06f, 0.06f);
                    dots.anchorMax = new Vector2(0.94f, 0.20f);
                    dots.offsetMin = Vector2.zero;
                    dots.offsetMax = Vector2.zero;
                }
            }

            var strip = hud.Find("ProductOpStrip");
            if (strip != null) strip.gameObject.SetActive(false);

            var deduper = hud.GetComponent<UiHudDeduperV2>();
            if (deduper == null) deduper = hud.gameObject.AddComponent<UiHudDeduperV2>();
            var so = new SerializedObject(deduper);
            so.FindProperty("hudStepText").objectReferenceValue = objective.Find("StepText")?.GetComponent<TMP_Text>();
            so.FindProperty("stationStepText").objectReferenceValue = station != null ? station.Find("Step")?.GetComponent<TMP_Text>() : null;
            so.FindProperty("stationPanel").objectReferenceValue = station != null ? station.gameObject : null;
            so.FindProperty("flow").objectReferenceValue = Object.FindAnyObjectByType<TrainingAppFlowController>();
            so.FindProperty("objectiveCard").objectReferenceValue = objective;
            so.ApplyModifiedPropertiesWithoutUndo();

            var copy = hud.GetComponent<UiHudCopyV2>();
            if (copy == null) copy = hud.gameObject.AddComponent<UiHudCopyV2>();
            var copySo = new SerializedObject(copy);
            copySo.FindProperty("taskText").objectReferenceValue = objective.Find("TaskText")?.GetComponent<TMP_Text>();
            copySo.FindProperty("stepText").objectReferenceValue = objective.Find("StepText")?.GetComponent<TMP_Text>();
            copySo.FindProperty("promptText").objectReferenceValue = hud.Find("BottomBar/PromptText")?.GetComponent<TMP_Text>();
            copySo.ApplyModifiedPropertiesWithoutUndo();
        }

        static void StyleSimpleCard(Transform panel, string cardName, string titleText, TMP_FontAsset font, Sprite round16, Sprite round12)
        {
            if (panel == null) return;
            Stretch(panel as RectTransform);
            var bg = panel.GetComponent<Image>();
            if (bg != null) bg.color = Overlay;
            var card = panel.Find(cardName);
            if (card == null) return;
            Paint(card, round16, Paper);
            EnsureShadow(card.gameObject, 0.36f, new Vector2(0f, -10f));
            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null) StyleText(title, font, titleText, 32, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
            foreach (var button in card.GetComponentsInChildren<Button>(true))
            {
                bool primary = button.name.Contains("Order_0") || button.name.Contains("Back") == false && button.name.StartsWith("Btn_Order");
                if (button.name.Contains("Back")) primary = false;
                StyleActionButton(button.transform, button.GetComponentInChildren<TMP_Text>(true)?.text, primary && button.name == "Btn_Order_0", font, round12, null);
            }
            EnsureFade(panel.gameObject);
        }

        static void StyleInfo(Transform panel, string cardName, TMP_FontAsset font, Sprite round16, Sprite round12)
        {
            if (panel == null) return;
            Stretch(panel as RectTransform);
            var bg = panel.GetComponent<Image>();
            if (bg != null) bg.color = Overlay;
            var card = panel.Find(cardName);
            if (card == null) return;
            Paint(card, round16, Paper);
            var title = card.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null) StyleText(title, font, title.text, 30, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
            var body = card.Find("Body")?.GetComponent<TMP_Text>();
            if (body != null)
            {
                body.font = font != null ? font : body.font;
                body.fontSize = 18;
                body.color = Ink;
                body.textWrappingMode = TextWrappingModes.Normal;
            }
            foreach (var button in card.GetComponentsInChildren<Button>(true))
                StyleActionButton(button.transform, "关闭", true, font, round12, null);
            EnsureFade(panel.gameObject);
        }

        static void StyleLegacyPrompt(TMP_FontAsset font, Sprite round8)
        {
            var prompt = GameObject.Find("InteractionPrompt");
            if (prompt == null)
            {
                var hud = GameObject.Find("HUD_Canvas");
                if (hud != null)
                {
                    var t = hud.transform.Find("InteractionPrompt");
                    if (t != null) prompt = t.gameObject;
                }
            }
            if (prompt == null) return;
            var rt = prompt.transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.42f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -36f);
                rt.sizeDelta = new Vector2(420f, 72f);
            }
            var img = prompt.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = round8;
                img.type = Image.Type.Sliced;
                img.color = HudGlass;
            }
            foreach (var tmp in prompt.GetComponentsInChildren<TMP_Text>(true))
            {
                if (font != null) tmp.font = font;
                tmp.color = Paper;
                tmp.fontSize = Mathf.Max(tmp.fontSize, 16);
            }
        }

        static void EnsureMenuCamera()
        {
            var existing = GameObject.Find("MenuCamera_V2");
            if (existing == null) existing = new GameObject("MenuCamera_V2");
            var cam = existing.GetComponent<Camera>();
            if (cam == null) cam = existing.AddComponent<Camera>();
            cam.depth = 20f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            cam.enabled = true;
            var listener = existing.GetComponent<AudioListener>();
            if (listener != null) Object.DestroyImmediate(listener);

            existing.transform.position = new Vector3(2.45f, 1.52f, -8.05f);
            existing.transform.rotation = Quaternion.Euler(9f, -6f, 0f);

            var rig = existing.GetComponent<UiMenuCameraRigV2>();
            if (rig == null) rig = existing.AddComponent<UiMenuCameraRigV2>();
            var so = new SerializedObject(rig);
            so.FindProperty("menuCamera").objectReferenceValue = cam;
            so.FindProperty("flow").objectReferenceValue = Object.FindAnyObjectByType<TrainingAppFlowController>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void WireButtons(GameObject canvas)
        {
            foreach (var button in canvas.GetComponentsInChildren<Button>(true))
            {
                var motion = button.GetComponent<UiButtonMotion>();
                if (motion != null) motion.enabled = false;
                if (button.GetComponent<UiButtonStateV2>() == null)
                    button.gameObject.AddComponent<UiButtonStateV2>();
                var outline = button.GetComponent<Outline>();
                if (outline == null) outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.9f);
                outline.effectDistance = new Vector2(2f, -2f);
                outline.enabled = false;

                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = Color.white;
                colors.pressedColor = Color.white;
                colors.selectedColor = Color.white;
                colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
                colors.fadeDuration = 0.08f;
                button.colors = colors;
                button.transition = Selectable.Transition.ColorTint;
            }
        }

        static void EnsureFocus(Transform canvas)
        {
            EnsureFocus(canvas.Find("Panel_MainMenu"), canvas.Find("Panel_MainMenu/MainCard/Btn_StartTraining"));
        }

        static void EnsureFocus(Transform panel, Transform button)
        {
            if (panel == null) return;
            var focus = panel.GetComponent<UiScreenFocusV2>();
            if (focus == null) focus = panel.gameObject.AddComponent<UiScreenFocusV2>();
            var so = new SerializedObject(focus);
            so.FindProperty("firstSelectable").objectReferenceValue = button != null ? button.GetComponent<Selectable>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void StyleActionButton(Transform button, string label, bool primary, TMP_FontAsset font, Sprite round, Sprite icon)
        {
            if (button == null) return;
            Paint(button, round, primary ? Accent : PaperDeep);
            Hide(button, "Accent");
            Hide(button, "GoldTop");
            Hide(button, "IconMark_V4");
            var text = button.Find("Label")?.GetComponent<TMP_Text>();
            if (text != null)
            {
                StyleText(text, font, label, 20, primary ? Paper : Ink, FontStyles.Bold, TextAlignmentOptions.Center);
                var lrt = text.rectTransform;
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(icon != null ? 36f : 8f, 0f);
                lrt.offsetMax = new Vector2(-8f, 0f);
            }
            if (icon != null)
            {
                var iconImg = EnsureImage(button, "Icon", icon);
                Place(iconImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(24f, 24f));
                iconImg.color = primary ? Paper : Accent;
                iconImg.raycastTarget = false;
            }
            EnsureShadow(button.gameObject, primary ? 0.28f : 0.16f, new Vector2(0f, -4f));
        }

        static TMP_Text EnsureSection(Transform card, string name, TMP_FontAsset font, float x0, float y0, float x1, float y1)
        {
            var tmp = EnsureText(card, name, font, "", 18, Ink, FontStyles.Normal);
            tmp.lineSpacing = 4f;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            var rt = tmp.rectTransform;
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return tmp;
        }

        static void StyleProgress(Transform progress)
        {
            if (progress == null) return;
            var bg = progress.Find("Background")?.GetComponent<Image>();
            if (bg != null) bg.color = new Color(1f, 1f, 1f, 0.16f);
            var fill = progress.Find("Fill Area/Fill")?.GetComponent<Image>();
            if (fill != null) fill.color = Gold;
        }

        static void StyleHudText(Transform t, TMP_FontAsset font, float size, Color color)
        {
            var tmp = t != null ? t.GetComponent<TMP_Text>() : null;
            if (tmp == null) return;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
        }

        static void PlaceHudLine(Transform t, TMP_FontAsset font, float x0, float y0, float x1, float y1, float size, Color color)
        {
            if (t == null) return;
            var rt = t as RectTransform;
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            StyleHudText(t, font, size, color);
        }

        static void MoveKeep(Transform child, Transform parent)
        {
            if (child == null || parent == null) return;
            child.SetParent(parent, false);
        }

        static void PlaceButton(Transform button, float x, float y, float w, float h)
        {
            if (button == null) return;
            Place(button as RectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, y), new Vector2(w, h));
        }

        static void PlaceCenterButton(Transform button, float y)
        {
            if (button == null) return;
            var rt = button as RectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(360f, 54f);
        }

        static void Place(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            if (rt == null) return;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void Paint(Transform t, Sprite sprite, Color color)
        {
            var img = t.GetComponent<Image>();
            if (img == null) img = t.gameObject.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            img.color = color;
        }

        static Image EnsureImage(Transform parent, string name, Sprite sprite)
        {
            var t = parent.Find(name);
            if (t == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(parent, false);
                t = go.transform;
            }
            var img = t.GetComponent<Image>();
            if (img == null) img = t.gameObject.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            }
            return img;
        }

        static TMP_Text EnsureText(Transform parent, string name, TMP_FontAsset font, string text, float size, Color color, FontStyles style)
        {
            var t = parent.Find(name);
            if (t == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.transform.SetParent(parent, false);
                t = go.transform;
            }
            var tmp = t.GetComponent<TextMeshProUGUI>();
            StyleText(tmp, font, text, size, color, style, TextAlignmentOptions.Left);
            tmp.raycastTarget = false;
            return tmp;
        }

        static RectTransform EnsureRect(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t == null)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                t = go.transform;
            }
            return t as RectTransform;
        }

        static void StyleText(TMP_Text tmp, TMP_FontAsset font, string text, float size, Color color, FontStyles style, TextAlignmentOptions align)
        {
            if (tmp == null) return;
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.overflowMode = TextOverflowModes.Overflow;
        }

        static void EnsureShadow(GameObject go, float alpha, Vector2 distance)
        {
            var shadow = go.GetComponent<Shadow>();
            if (shadow == null) shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.08f, 0.05f, 0.04f, alpha);
            shadow.effectDistance = distance;
        }

        static void EnsureFade(GameObject panel)
        {
            if (panel.GetComponent<CanvasGroup>() == null) panel.AddComponent<CanvasGroup>();
            var fade = panel.GetComponent<UiPanelFade>();
            if (fade == null) panel.AddComponent<UiPanelFade>();
        }

        static void Hide(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) t.gameObject.SetActive(false);
        }

        static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        static void EnsureSprites()
        {
            Directory.CreateDirectory(SkinDir);
            Directory.CreateDirectory(CardDir);
            WriteRound(SkinDir + "/UI_Round16.png", 64, 16);
            WriteRound(SkinDir + "/UI_Round12.png", 64, 12);
            WriteRound(SkinDir + "/UI_Round8.png", 48, 8);
            WriteIcon(SkinDir + "/Icon_Bowl.png", DrawBowl);
            WriteIcon(SkinDir + "/Icon_Book.png", DrawBook);
            WriteIcon(SkinDir + "/Icon_Noodle.png", DrawNoodle);
            WriteIcon(SkinDir + "/Icon_Clipboard.png", DrawClipboard);
            WriteIcon(SkinDir + "/Icon_Play.png", DrawPlay);
            WriteIcon(SkinDir + "/Icon_Pause.png", DrawPause);
            WriteIcon(SkinDir + "/Icon_Check.png", DrawCheck);
            WriteIcon(SkinDir + "/Icon_Alert.png", DrawAlert);
            WriteIcon(SkinDir + "/Icon_Clock.png", DrawClock);
            AssetDatabase.Refresh();
            foreach (var file in Directory.GetFiles(SkinDir, "*.png"))
                ConfigureSprite(file.Replace("\\", "/"), file.Contains("Round"));
            if (Directory.Exists(CardDir))
            {
                foreach (var file in Directory.GetFiles(CardDir, "*.png"))
                    ConfigureSprite(file.Replace("\\", "/"), false);
            }
        }

        static void WriteRound(string path, int size, int radius)
        {
            if (File.Exists(path)) return;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float ax = Mathf.Min(x, size - 1 - x);
                float ay = Mathf.Min(y, size - 1 - y);
                float a = 1f;
                if (ax < radius && ay < radius)
                {
                    float dx = radius - ax;
                    float dy = radius - ay;
                    a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        delegate void IconPainter(Texture2D tex);

        static void WriteIcon(string path, IconPainter paint)
        {
            if (File.Exists(path)) return;
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var clear = new Color(1f, 1f, 1f, 0f);
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
                tex.SetPixel(x, y, clear);
            paint(tex);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static void Cover(Texture2D tex, int x, int y, float alpha, Color rgb)
        {
            if (x < 0 || y < 0 || x >= tex.width || y >= tex.height || alpha <= 0f) return;
            var prev = tex.GetPixel(x, y);
            float a = Mathf.Clamp01(alpha);
            float outA = a + prev.a * (1f - a);
            tex.SetPixel(x, y, new Color(rgb.r, rgb.g, rgb.b, outA));
        }

        static void FillCircle(Texture2D tex, float cx, float cy, float r, Color c)
        {
            int minX = Mathf.FloorToInt(cx - r - 1);
            int maxX = Mathf.CeilToInt(cx + r + 1);
            int minY = Mathf.FloorToInt(cy - r - 1);
            int maxY = Mathf.CeilToInt(cy + r + 1);
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                Cover(tex, x, y, Mathf.Clamp01(r - d + 0.5f), c);
            }
        }

        static void FillRect(Texture2D tex, float x0, float y0, float x1, float y1, Color c)
        {
            for (int y = Mathf.FloorToInt(y0); y <= Mathf.CeilToInt(y1); y++)
            for (int x = Mathf.FloorToInt(x0); x <= Mathf.CeilToInt(x1); x++)
            {
                float ax = Mathf.Min(x + 0.5f - x0, x1 - (x + 0.5f));
                float ay = Mathf.Min(y + 0.5f - y0, y1 - (y + 0.5f));
                Cover(tex, x, y, Mathf.Clamp01(Mathf.Min(ax, ay) + 0.5f), c);
            }
        }

        static void StrokeCircle(Texture2D tex, float cx, float cy, float r, float w, Color c)
        {
            int minX = Mathf.FloorToInt(cx - r - w);
            int maxX = Mathf.CeilToInt(cx + r + w);
            int minY = Mathf.FloorToInt(cy - r - w);
            int maxY = Mathf.CeilToInt(cy + r + w);
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                float d = Mathf.Abs(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - r);
                Cover(tex, x, y, Mathf.Clamp01(w * 0.5f - d + 0.5f), c);
            }
        }

        static void DrawBowl(Texture2D tex)
        {
            var ink = Color.white;
            for (int y = 28; y <= 70; y++)
            for (int x = 22; x <= 106; x++)
            {
                float nx = (x - 64f) / 40f;
                float ny = (y - 70f) / 36f;
                float d = nx * nx + ny * ny;
                if (y <= 70) Cover(tex, x, y, Mathf.Clamp01((1f - d) * 8f), ink);
            }
            FillRect(tex, 20, 68, 108, 76, ink);
            FillRect(tex, 48, 78, 54, 104, ink);
            FillRect(tex, 62, 82, 68, 108, ink);
            FillRect(tex, 76, 78, 82, 102, ink);
        }

        static void DrawBook(Texture2D tex)
        {
            var c = Color.white;
            FillRect(tex, 28, 24, 62, 104, c);
            FillRect(tex, 66, 24, 100, 104, c);
            FillRect(tex, 60, 24, 68, 104, new Color(1f, 1f, 1f, 0.35f));
        }

        static void DrawNoodle(Texture2D tex)
        {
            DrawBowl(tex);
            FillRect(tex, 40, 86, 88, 92, Color.white);
            FillRect(tex, 46, 96, 82, 102, Color.white);
        }

        static void DrawClipboard(Texture2D tex)
        {
            var c = Color.white;
            FillRect(tex, 34, 22, 94, 108, c);
            FillRect(tex, 42, 30, 86, 100, new Color(1f, 1f, 1f, 0f));
            for (int y = 30; y <= 100; y++)
            for (int x = 42; x <= 86; x++)
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
            FillRect(tex, 50, 96, 78, 112, c);
            FillRect(tex, 48, 48, 80, 54, c);
            FillRect(tex, 48, 64, 80, 70, c);
            FillRect(tex, 48, 80, 72, 86, c);
        }

        static void DrawPlay(Texture2D tex)
        {
            for (int y = 28; y <= 100; y++)
            for (int x = 40; x <= 96; x++)
            {
                float t = (y - 28f) / 72f;
                float left = 44f;
                float right = 44f + 48f * (1f - Mathf.Abs(t - 0.5f) * 2f);
                float a = Mathf.Clamp01(Mathf.Min(x - left, right - x) + 0.5f);
                Cover(tex, x, y, a, Color.white);
            }
        }

        static void DrawPause(Texture2D tex)
        {
            FillRect(tex, 38, 30, 54, 98, Color.white);
            FillRect(tex, 74, 30, 90, 98, Color.white);
        }

        static void DrawCheck(Texture2D tex)
        {
            for (int i = 0; i < 28; i++) FillCircle(tex, 36 + i, 62 - i, 4.2f, Color.white);
            for (int i = 0; i < 46; i++) FillCircle(tex, 64 + i, 34 + i, 4.2f, Color.white);
        }

        static void DrawAlert(Texture2D tex)
        {
            FillRect(tex, 58, 28, 70, 78, Color.white);
            FillCircle(tex, 64, 96, 7f, Color.white);
        }

        static void DrawClock(Texture2D tex)
        {
            StrokeCircle(tex, 64, 64, 36, 6, Color.white);
            FillRect(tex, 61, 40, 67, 66, Color.white);
            FillRect(tex, 64, 61, 88, 67, Color.white);
        }

        static void ConfigureSprite(string assetPath, bool sliced)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single && !importer.mipmapEnabled)
                return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = 100f;
            if (sliced)
            {
                int border = assetPath.Contains("16") ? 16 : assetPath.Contains("12") ? 12 : 8;
                importer.spriteBorder = new Vector4(border, border, border, border);
            }
            importer.SaveAndReimport();
        }
    }
}
#endif
