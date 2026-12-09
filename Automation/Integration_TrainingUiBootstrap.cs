// Editor one-shot: build Training UGUI into KitchenFullWorkflow_IntegrationPrototype.
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using RestaurantVirtualTraining.UI.TrainingApp;
using RestaurantVirtualTraining.Player;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;

const string IntegrationPath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
const string FontPath = "Assets/Fonts/TMP_MSYH_Dynamic.asset";

var sb = new StringBuilder();
var scene = EditorSceneManager.OpenScene(IntegrationPath, OpenSceneMode.Single);

var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
if (font == null)
    font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
sb.AppendLine("font=" + (font != null ? font.name : "null"));

// Remove previous training UI root if re-run
var old = GameObject.Find("TrainingUI_Canvas");
if (old != null) Object.DestroyImmediate(old);

var host = GameObject.Find("WorkflowIntegration_Skeleton");
if (host == null) host = new GameObject("WorkflowIntegration_Skeleton");

// Colors — clean professional kitchen training look (cool slate, not purple)
Color bgDark = new Color(0.10f, 0.13f, 0.16f, 0.94f);
Color panelBg = new Color(0.14f, 0.18f, 0.22f, 0.96f);
Color accent = new Color(0.20f, 0.55f, 0.62f, 1f);
Color accentSoft = new Color(0.20f, 0.55f, 0.62f, 0.25f);
Color textMain = new Color(0.93f, 0.95f, 0.96f, 1f);
Color textMuted = new Color(0.72f, 0.78f, 0.82f, 1f);
Color danger = new Color(0.85f, 0.35f, 0.32f, 1f);
Color buttonBg = new Color(0.18f, 0.23f, 0.28f, 1f);
Color buttonHover = new Color(0.24f, 0.32f, 0.38f, 1f);

GameObject CreateUIObject(string name, Transform parent)
{
    var go = new GameObject(name, typeof(RectTransform));
    go.layer = LayerMask.NameToLayer("UI");
    go.transform.SetParent(parent, false);
    return go;
}

RectTransform Stretch(GameObject go)
{
    var rt = go.GetComponent<RectTransform>();
    rt.anchorMin = Vector2.zero;
    rt.anchorMax = Vector2.one;
    rt.offsetMin = Vector2.zero;
    rt.offsetMax = Vector2.zero;
    return rt;
}

Image AddImage(GameObject go, Color color, bool raycast = true)
{
    var img = go.GetComponent<Image>();
    if (img == null) img = go.AddComponent<Image>();
    img.color = color;
    img.raycastTarget = raycast;
    return img;
}

TMP_Text AddTmp(GameObject go, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false)
{
    var tmp = go.GetComponent<TextMeshProUGUI>();
    if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
    if (font != null) tmp.font = font;
    tmp.text = text;
    tmp.fontSize = size;
    tmp.color = color;
    tmp.alignment = align;
    tmp.enableWordWrapping = true;
    tmp.raycastTarget = false;
    if (bold) tmp.fontStyle = FontStyles.Bold;
    return tmp;
}

Button MakeButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size)
{
    var go = CreateUIObject(name, parent);
    var rt = go.GetComponent<RectTransform>();
    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
    rt.pivot = new Vector2(0.5f, 0.5f);
    rt.sizeDelta = size;
    rt.anchoredPosition = anchoredPos;
    var img = AddImage(go, buttonBg);
    var btn = go.AddComponent<Button>();
    var colors = btn.colors;
    colors.normalColor = buttonBg;
    colors.highlightedColor = buttonHover;
    colors.pressedColor = accent;
    colors.selectedColor = buttonHover;
    colors.disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
    btn.colors = colors;
    btn.targetGraphic = img;

    var textGo = CreateUIObject("Label", go.transform);
    Stretch(textGo);
    AddTmp(textGo, label, 28f, textMain, TextAlignmentOptions.Center, true);

    // accent bar
    var bar = CreateUIObject("Accent", go.transform);
    var brt = bar.GetComponent<RectTransform>();
    brt.anchorMin = new Vector2(0f, 0f);
    brt.anchorMax = new Vector2(0f, 1f);
    brt.pivot = new Vector2(0f, 0.5f);
    brt.sizeDelta = new Vector2(6f, 0f);
    brt.anchoredPosition = Vector2.zero;
    AddImage(bar, accent, false);
    return btn;
}

TMP_Text MakeLabel(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, float size, TextAlignmentOptions align, Color? color = null, bool bold = false)
{
    var go = CreateUIObject(name, parent);
    var rt = go.GetComponent<RectTransform>();
    rt.anchorMin = anchorMin;
    rt.anchorMax = anchorMax;
    rt.offsetMin = offsetMin;
    rt.offsetMax = offsetMax;
    return AddTmp(go, text, size, color ?? textMain, align, bold);
}

GameObject MakePanel(Transform parent, string name, bool active)
{
    var go = CreateUIObject(name, parent);
    Stretch(go);
    AddImage(go, bgDark);
    go.SetActive(active);
    return go;
}

GameObject MakeCard(Transform parent, string name, Vector2 size)
{
    var go = CreateUIObject(name, parent);
    var rt = go.GetComponent<RectTransform>();
    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
    rt.sizeDelta = size;
    rt.anchoredPosition = Vector2.zero;
    AddImage(go, panelBg);
    return go;
}

// ---------- Canvas ----------
var canvasGo = CreateUIObject("TrainingUI_Canvas", null);
var canvas = canvasGo.AddComponent<Canvas>();
canvas.renderMode = RenderMode.ScreenSpaceOverlay;
canvas.sortingOrder = 50;
var scaler = canvasGo.AddComponent<CanvasScaler>();
scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
scaler.referenceResolution = new Vector2(1920f, 1080f);
scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
scaler.matchWidthOrHeight = 0.5f;
canvasGo.AddComponent<GraphicRaycaster>();

if (Object.FindAnyObjectByType<EventSystem>() == null)
{
    var es = new GameObject("EventSystem");
    es.AddComponent<EventSystem>();
    es.AddComponent<StandaloneInputModule>();
    sb.AppendLine("created EventSystem");
}

var flow = canvasGo.AddComponent<TrainingAppFlowController>();
var binder = canvasGo.AddComponent<TrainingMenuButtonBinder>();

// ---------- Main Menu ----------
var main = MakePanel(canvasGo.transform, "Panel_MainMenu", true);
var mainCard = MakeCard(main.transform, "MainCard", new Vector2(720f, 780f));
MakeLabel(mainCard.transform, "Title", TrainingAppFlowController.ProjectTitle,
    new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.96f), Vector2.zero, Vector2.zero, 36f, TextAlignmentOptions.Center, textMain, true);
MakeLabel(mainCard.transform, "Intro",
    "面向米线餐饮岗位的第一人称虚拟仿真实训。支持鸡汤熬制、汤底调制、米线煮制与装碗的培训引导与岗位考核。",
    new Vector2(0.1f, 0.68f), new Vector2(0.9f, 0.82f), Vector2.zero, Vector2.zero, 20f, TextAlignmentOptions.Center, textMuted);

float y = 160f;
float step = 72f;
var btnStart = MakeButton(mainCard.transform, "Btn_StartTraining", "开始培训", new Vector2(0f, y), new Vector2(420f, 58f)); y -= step;
var btnIngredient = MakeButton(mainCard.transform, "Btn_IngredientKnowledge", "食材设备认知", new Vector2(0f, y), new Vector2(420f, 58f)); y -= step;
var btnNoodle = MakeButton(mainCard.transform, "Btn_NoodlePractice", "米线实训", new Vector2(0f, y), new Vector2(420f, 58f)); y -= step;
var btnAssess = MakeButton(mainCard.transform, "Btn_StationAssessment", "岗位考核", new Vector2(0f, y), new Vector2(420f, 58f)); y -= step;
var btnInstr = MakeButton(mainCard.transform, "Btn_Instructions", "操作说明", new Vector2(0f, y), new Vector2(420f, 58f)); y -= step;
var btnExit = MakeButton(mainCard.transform, "Btn_Exit", "退出", new Vector2(0f, y), new Vector2(420f, 58f));

// ---------- Module Select ----------
var module = MakePanel(canvasGo.transform, "Panel_ModuleSelect", false);
var moduleCard = MakeCard(module.transform, "ModuleCard", new Vector2(720f, 700f));
MakeLabel(moduleCard.transform, "Title", "选择培训模块",
    new Vector2(0.1f, 0.86f), new Vector2(0.9f, 0.96f), Vector2.zero, Vector2.zero, 34f, TextAlignmentOptions.Center, textMain, true);
y = 180f;
var btnModStock = MakeButton(moduleCard.transform, "Btn_Module_ChickenStock", "鸡汤熬制", new Vector2(0f, y), new Vector2(420f, 58f)); y -= step;
var btnModBroth = MakeButton(moduleCard.transform, "Btn_Module_Broth", "汤底调制", new Vector2(0f, y), new Vector2(420f, 58f)); y -= step;
var btnModNoodle = MakeButton(moduleCard.transform, "Btn_Module_Noodle", "米线煮制与装碗", new Vector2(0f, y), new Vector2(420f, 58f)); y -= step;
var btnModFull = MakeButton(moduleCard.transform, "Btn_Module_FullWorkflow", "全流程联训", new Vector2(0f, y), new Vector2(420f, 58f)); y -= step;
var btnModBack = MakeButton(moduleCard.transform, "Btn_Module_Back", "返回主界面", new Vector2(0f, y), new Vector2(420f, 58f));

// ---------- Order Select ----------
var order = MakePanel(canvasGo.transform, "Panel_OrderSelect", false);
var orderCard = MakeCard(order.transform, "OrderCard", new Vector2(720f, 620f));
MakeLabel(orderCard.transform, "Title", "选择实训订单",
    new Vector2(0.1f, 0.86f), new Vector2(0.9f, 0.96f), Vector2.zero, Vector2.zero, 34f, TextAlignmentOptions.Center, textMain, true);
MakeLabel(orderCard.transform, "Hint", "三份标准订单对应不同口味与肉类，请按订单完成汤底与装碗。",
    new Vector2(0.1f, 0.74f), new Vector2(0.9f, 0.85f), Vector2.zero, Vector2.zero, 18f, TextAlignmentOptions.Center, textMuted);

var orderBtns = new Button[3];
var orderLabels = new TMP_Text[3];
string[] fallbackNames = { "原味牛肉米线", "番茄猪肉米线", "香辣鸡肉米线" };
y = 120f;
for (int i = 0; i < 3; i++)
{
    orderBtns[i] = MakeButton(orderCard.transform, $"Btn_Order_{i}", fallbackNames[i], new Vector2(0f, y), new Vector2(420f, 58f));
    orderLabels[i] = orderBtns[i].GetComponentInChildren<TMP_Text>();
    y -= step;
}
var btnOrderBack = MakeButton(orderCard.transform, "Btn_Order_Back", "返回", new Vector2(0f, y), new Vector2(420f, 58f));

// ---------- Training HUD ----------
var hudRoot = MakePanel(canvasGo.transform, "Panel_TrainingHud", false);
// transparent full screen so gameplay visible; only chrome opaque
hudRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
hudRoot.GetComponent<Image>().raycastTarget = false;

var topBar = CreateUIObject("TopBar", hudRoot.transform);
var topRt = topBar.GetComponent<RectTransform>();
topRt.anchorMin = new Vector2(0f, 1f);
topRt.anchorMax = new Vector2(1f, 1f);
topRt.pivot = new Vector2(0.5f, 1f);
topRt.sizeDelta = new Vector2(0f, 110f);
topRt.anchoredPosition = Vector2.zero;
AddImage(topBar, new Color(0.08f, 0.10f, 0.13f, 0.82f), false);

var modeText = MakeLabel(topBar.transform, "ModeText", "培训模式",
    new Vector2(0.02f, 0.55f), new Vector2(0.25f, 0.95f), Vector2.zero, Vector2.zero, 20f, TextAlignmentOptions.Left, accent, true);
var moduleText = MakeLabel(topBar.transform, "ModuleText", "模块：—",
    new Vector2(0.02f, 0.05f), new Vector2(0.40f, 0.55f), Vector2.zero, Vector2.zero, 22f, TextAlignmentOptions.Left, textMain, true);
var orderText = MakeLabel(topBar.transform, "OrderText", "订单：—",
    new Vector2(0.40f, 0.05f), new Vector2(0.72f, 0.55f), Vector2.zero, Vector2.zero, 22f, TextAlignmentOptions.Left, textMain);
var timeText = MakeLabel(topBar.transform, "TimeText", "时间 00:00",
    new Vector2(0.72f, 0.55f), new Vector2(0.88f, 0.95f), Vector2.zero, Vector2.zero, 22f, TextAlignmentOptions.Right, textMain, true);
var errorText = MakeLabel(topBar.transform, "ErrorText", "错误 0",
    new Vector2(0.72f, 0.05f), new Vector2(0.88f, 0.55f), Vector2.zero, Vector2.zero, 20f, TextAlignmentOptions.Right, danger);

var btnPause = MakeButton(topBar.transform, "Btn_Pause", "暂停", new Vector2(0f, 0f), new Vector2(110f, 44f));
var pauseRt = btnPause.GetComponent<RectTransform>();
pauseRt.anchorMin = pauseRt.anchorMax = new Vector2(1f, 0.5f);
pauseRt.pivot = new Vector2(1f, 0.5f);
pauseRt.anchoredPosition = new Vector2(-24f, 0f);

var bottomBar = CreateUIObject("BottomBar", hudRoot.transform);
var botRt = bottomBar.GetComponent<RectTransform>();
botRt.anchorMin = new Vector2(0f, 0f);
botRt.anchorMax = new Vector2(1f, 0f);
botRt.pivot = new Vector2(0.5f, 0f);
botRt.sizeDelta = new Vector2(0f, 150f);
botRt.anchoredPosition = Vector2.zero;
AddImage(bottomBar, new Color(0.08f, 0.10f, 0.13f, 0.85f), false);

var taskText = MakeLabel(bottomBar.transform, "TaskText", "任务：—",
    new Vector2(0.03f, 0.62f), new Vector2(0.78f, 0.95f), Vector2.zero, Vector2.zero, 20f, TextAlignmentOptions.Left, textMain);
var stepText = MakeLabel(bottomBar.transform, "StepText", "步骤：—",
    new Vector2(0.03f, 0.30f), new Vector2(0.78f, 0.62f), Vector2.zero, Vector2.zero, 22f, TextAlignmentOptions.Left, textMain, true);
var promptText = MakeLabel(bottomBar.transform, "PromptText", "交互：[E]    暂停：[Esc]",
    new Vector2(0.03f, 0.02f), new Vector2(0.50f, 0.30f), Vector2.zero, Vector2.zero, 18f, TextAlignmentOptions.Left, accent);

var progressGo = CreateUIObject("Progress", bottomBar.transform);
var progRt = progressGo.GetComponent<RectTransform>();
progRt.anchorMin = new Vector2(0.55f, 0.18f);
progRt.anchorMax = new Vector2(0.88f, 0.42f);
progRt.offsetMin = progRt.offsetMax = Vector2.zero;
var slider = progressGo.AddComponent<Slider>();
var bg = CreateUIObject("Background", progressGo.transform);
Stretch(bg);
AddImage(bg, new Color(0.2f, 0.25f, 0.3f, 1f), false);
var fillArea = CreateUIObject("Fill Area", progressGo.transform);
Stretch(fillArea);
var fill = CreateUIObject("Fill", fillArea.transform);
Stretch(fill);
var fillImg = AddImage(fill, accent, false);
slider.fillRect = fill.GetComponent<RectTransform>();
slider.targetGraphic = fillImg;
slider.minValue = 0f;
slider.maxValue = 1f;
slider.value = 0f;
var progressLabel = MakeLabel(bottomBar.transform, "ProgressLabel", "0%",
    new Vector2(0.88f, 0.12f), new Vector2(0.97f, 0.48f), Vector2.zero, Vector2.zero, 18f, TextAlignmentOptions.Right, textMuted);

var btnFinish = MakeButton(bottomBar.transform, "Btn_Finish", "结束并结算", new Vector2(0f, 0f), new Vector2(160f, 44f));
var finRt = btnFinish.GetComponent<RectTransform>();
finRt.anchorMin = finRt.anchorMax = new Vector2(0.97f, 0.72f);
finRt.pivot = new Vector2(1f, 0.5f);
finRt.anchoredPosition = Vector2.zero;

var hud = hudRoot.AddComponent<TrainingHudController>();

// ---------- Pause ----------
var pause = MakePanel(canvasGo.transform, "Panel_Pause", false);
pause.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.08f, 0.72f);
var pauseCard = MakeCard(pause.transform, "PauseCard", new Vector2(520f, 420f));
MakeLabel(pauseCard.transform, "Title", "已暂停",
    new Vector2(0.1f, 0.78f), new Vector2(0.9f, 0.95f), Vector2.zero, Vector2.zero, 36f, TextAlignmentOptions.Center, textMain, true);
y = 70f;
var btnResume = MakeButton(pauseCard.transform, "Btn_Resume", "继续训练", new Vector2(0f, y), new Vector2(360f, 56f)); y -= step;
var btnRestart = MakeButton(pauseCard.transform, "Btn_Restart", "重新开始", new Vector2(0f, y), new Vector2(360f, 56f)); y -= step;
var btnPauseMenu = MakeButton(pauseCard.transform, "Btn_PauseToMenu", "返回主界面", new Vector2(0f, y), new Vector2(360f, 56f));

// ---------- Result ----------
var result = MakePanel(canvasGo.transform, "Panel_Result", false);
var resultCard = MakeCard(result.transform, "ResultCard", new Vector2(640f, 560f));
MakeLabel(resultCard.transform, "Title", "训练结果",
    new Vector2(0.1f, 0.84f), new Vector2(0.9f, 0.96f), Vector2.zero, Vector2.zero, 34f, TextAlignmentOptions.Center, textMain, true);
var resultSummary = MakeLabel(resultCard.transform, "Summary", "本次训练已结束。",
    new Vector2(0.1f, 0.32f), new Vector2(0.9f, 0.82f), Vector2.zero, Vector2.zero, 22f, TextAlignmentOptions.Center, textMuted);
var btnRetry = MakeButton(resultCard.transform, "Btn_Retry", "再练一次", new Vector2(0f, -140f), new Vector2(360f, 56f));
var btnResultMenu = MakeButton(resultCard.transform, "Btn_ResultMenu", "返回主界面", new Vector2(0f, -212f), new Vector2(360f, 56f));

// ---------- Ingredient Knowledge ----------
var knowledge = MakePanel(canvasGo.transform, "Panel_IngredientKnowledge", false);
var knowledgeCard = MakeCard(knowledge.transform, "KnowledgeCard", new Vector2(900f, 720f));
MakeLabel(knowledgeCard.transform, "Title", "食材与设备认知",
    new Vector2(0.08f, 0.88f), new Vector2(0.92f, 0.97f), Vector2.zero, Vector2.zero, 32f, TextAlignmentOptions.Center, textMain, true);
MakeLabel(knowledgeCard.transform, "Body",
    "【设备】\n• 鸡汤机：整鸡投放、香料篮、加水、开机与文火熬制，完成后进入 StockReady。\n• 汤底工位：长柄汤勺、电磁炉、料包与肉类选择。\n• 米线锅炉与出餐碗：补水、装篮、煮制升起后装碗。\n\n【食材】\n• 鸡汤：整鸡、香料篮浸泡。\n• 汤底：原味/番茄/香辣料包；青菜、番茄、鹌鹑蛋、木耳；牛肉/猪肉/鸡肉。\n• 米线：浸泡米线入篮煮制后装碗。\n\n请在主界面选择「开始培训」或「米线实训」进入实操。",
    new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.86f), Vector2.zero, Vector2.zero, 20f, TextAlignmentOptions.TopLeft, textMuted);
var btnKnowledgeClose = MakeButton(knowledgeCard.transform, "Btn_KnowledgeClose", "关闭", new Vector2(0f, -300f), new Vector2(280f, 52f));

// ---------- Instructions ----------
var instr = MakePanel(canvasGo.transform, "Panel_Instructions", false);
var instrCard = MakeCard(instr.transform, "InstructionsCard", new Vector2(900f, 720f));
MakeLabel(instrCard.transform, "Title", "操作说明",
    new Vector2(0.08f, 0.88f), new Vector2(0.92f, 0.97f), Vector2.zero, Vector2.zero, 32f, TextAlignmentOptions.Center, textMain, true);
MakeLabel(instrCard.transform, "Body",
    "【视角与移动】\n• WASD 移动，鼠标转动视角，Shift 加速。\n• Esc 释放鼠标 / 打开暂停菜单；继续训练后自动锁定鼠标。\n\n【交互】\n• 准星对准可交互设备，按 E 执行当前步骤。\n• 培训 HUD 显示模块、订单、任务、步骤、进度、时间与错误次数。\n\n【模式】\n• 培训模式：按步骤引导完成，允许试错。\n• 岗位考核：要求鸡汤/汤底/装碗关键节点完成，错误次数受限。\n\n【建议流程】\n鸡汤熬制 → 汤底调制（选订单）→ 米线煮制装碗 → 查看结果面板。",
    new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.86f), Vector2.zero, Vector2.zero, 20f, TextAlignmentOptions.TopLeft, textMuted);
var btnInstrClose = MakeButton(instrCard.transform, "Btn_InstructionsClose", "关闭", new Vector2(0f, -300f), new Vector2(280f, 52f));

// ---------- Wire flow ----------
var beef = AssetDatabase.LoadAssetAtPath<BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_OriginalBeef.asset");
var tomato = AssetDatabase.LoadAssetAtPath<BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_TomatoPork.asset");
var spicy = AssetDatabase.LoadAssetAtPath<BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_SpicyChicken.asset");
flow.SetAvailableOrders(new[] { beef, tomato, spicy });

var player = Object.FindAnyObjectByType<FirstPersonController>();
var broth = Object.FindAnyObjectByType<BrothPreparationController>();
var stock = Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
var cooking = Object.FindAnyObjectByType<NoodleBasketCookingController>();
var serving = Object.FindAnyObjectByType<NoodleServingController>();
flow.BindSceneControllers(player, broth, stock, cooking, serving);
if (player != null) player.SetLockCursorOnStart(false);

flow.ConfigurePanels(main, module, order, hudRoot, pause, result, knowledge, instr, hud);
hud.Configure(flow, moduleText, orderText, taskText, stepText, promptText, timeText, errorText, modeText, slider, progressLabel, btnPause, btnFinish);
binder.Configure(
    flow,
    btnStart, btnIngredient, btnNoodle, btnAssess, btnInstr, btnExit,
    btnModStock, btnModBroth, btnModNoodle, btnModFull, btnModBack,
    orderBtns, orderLabels, btnOrderBack,
    btnResume, btnRestart, btnPauseMenu,
    resultSummary, btnRetry, btnResultMenu,
    btnKnowledgeClose, btnInstrClose);

// Persist startAtMainMenu via SerializedObject
var flowSo = new SerializedObject(flow);
flowSo.FindProperty("startAtMainMenu").boolValue = true;
flowSo.FindProperty("unlockPlayerCursorForMenus").boolValue = true;
flowSo.ApplyModifiedPropertiesWithoutUndo();

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);

sb.AppendLine("TrainingUI_Canvas created");
sb.AppendLine("orders=" + (beef != null) + "/" + (tomato != null) + "/" + (spicy != null));
sb.AppendLine("player=" + (player != null) + " broth=" + (broth != null) + " stock=" + (stock != null));
sb.AppendLine("cooking=" + (cooking != null) + " serving=" + (serving != null));
return sb.ToString();
