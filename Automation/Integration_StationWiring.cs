// Editor one-shot: wire ChickenStock V2 + Broth station interactables into
// KitchenFullWorkflow_IntegrationPrototype. Does NOT modify prototype scenes.
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;

const string IntegrationPath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
const string RealProcessPath = "Assets/Scenes/Prototype/ChickenStockTraining_RealProcessPrototype.unity";
const string BrothPrepPath = "Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity";
const string BrothPotPrefabPath = "Assets/Art/Models/Kitchen/BrothPrep/BrothPot_Station.prefab";

var sb = new StringBuilder();
var scene = EditorSceneManager.OpenScene(IntegrationPath, OpenSceneMode.Single);

static Transform FindInScene(string scenePath, string name)
{
    return Resources.FindObjectsOfTypeAll<Transform>()
        .FirstOrDefault(t => t != null && t.gameObject.scene.path == scenePath && t.name == name);
}

static string PathOf(Transform t)
{
    if (t == null) return "null";
    var p = t.name;
    while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
    return p;
}

static GameObject CloneIntoScene(GameObject source, Scene targetScene, Transform parent = null)
{
    var clone = Object.Instantiate(source);
    clone.name = source.name;
    SceneManager.MoveGameObjectToScene(clone, targetScene);
    if (parent != null) clone.transform.SetParent(parent, true);
    return clone;
}

static void SetRef(SerializedObject so, string field, Object value)
{
    var p = so.FindProperty(field);
    if (p == null) throw new System.Exception("Missing serialized field: " + field);
    p.objectReferenceValue = value;
}

static void SetFloat(SerializedObject so, string field, float value)
{
    var p = so.FindProperty(field);
    if (p == null) throw new System.Exception("Missing serialized field: " + field);
    p.floatValue = value;
}

static void SetBool(SerializedObject so, string field, bool value)
{
    var p = so.FindProperty(field);
    if (p == null) throw new System.Exception("Missing serialized field: " + field);
    p.boolValue = value;
}

static BoxCollider EnsureBoxTrigger(GameObject go, Vector3 center, Vector3 size)
{
    var col = go.GetComponent<BoxCollider>();
    if (col == null) col = go.AddComponent<BoxCollider>();
    col.isTrigger = true;
    col.center = center;
    col.size = size;
    return col;
}

static T EnsureComponent<T>(GameObject go) where T : Component
{
    var c = go.GetComponent<T>();
    if (c == null) c = go.AddComponent<T>();
    return c;
}

// ---------- hosts ----------
var skeleton = GameObject.Find("WorkflowIntegration_Skeleton");
if (skeleton == null)
{
    skeleton = new GameObject("WorkflowIntegration_Skeleton");
    sb.AppendLine("created WorkflowIntegration_Skeleton");
}

var stockGo = GameObject.Find("WorkflowIntegration_Skeleton/ChickenStock_GateSkeleton");
if (stockGo == null)
{
    stockGo = new GameObject("ChickenStock_GateSkeleton");
    stockGo.transform.SetParent(skeleton.transform, false);
}
var stock = stockGo.GetComponent<ChickenStockPreparationControllerV2>();
if (stock == null) stock = stockGo.AddComponent<ChickenStockPreparationControllerV2>();

var brothGo = GameObject.Find("WorkflowIntegration_Skeleton/BrothStation_Skeleton");
if (brothGo == null)
{
    brothGo = new GameObject("BrothStation_Skeleton");
    brothGo.transform.SetParent(skeleton.transform, false);
}
var broth = brothGo.GetComponent<BrothPreparationController>();
if (broth == null) broth = brothGo.AddComponent<BrothPreparationController>();

var machine = GameObject.Find("ChickenBrothMachine");
if (machine == null) return "FAIL: ChickenBrothMachine missing in integration scene";

Transform FindMachineChild(string name)
{
    return machine.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
}

var aromaticsBasketRoot = FindMachineChild("AromaticsBasket_Root");
var basketRest = FindMachineChild("BasketRestAnchor");
var basketLift = FindMachineChild("BasketLiftTarget");
var waterSurfaceAnchor = FindMachineChild("WaterSurfaceAnchor");
var waterFlowTarget = FindMachineChild("WaterFlowTarget");
var floorHole = FindMachineChild("CookingTank_FloorHole_Patch");
var lidPivot = FindMachineChild("LidPivot");
var faucetTrigger = FindMachineChild("Faucet_InteractionTrigger");
var panelTrigger = FindMachineChild("ControlPanel_InteractionTrigger");

if (aromaticsBasketRoot == null || basketRest == null || basketLift == null ||
    waterSurfaceAnchor == null || lidPivot == null || faucetTrigger == null || panelTrigger == null)
{
    return "FAIL: machine anchors/triggers incomplete"
        + " basket=" + (aromaticsBasketRoot != null)
        + " rest=" + (basketRest != null)
        + " lift=" + (basketLift != null)
        + " surface=" + (waterSurfaceAnchor != null)
        + " lid=" + (lidPivot != null)
        + " faucet=" + (faucetTrigger != null)
        + " panel=" + (panelTrigger != null);
}

// ---------- copy support objects from RealProcess (close without save) ----------
var real = EditorSceneManager.OpenScene(RealProcessPath, OpenSceneMode.Additive);
Transform CopyNamed(string name, Transform parent)
{
    var src = FindInScene(RealProcessPath, name);
    if (src == null) return null;
    // Prefer root-ish object: if name has parent under ChickenStockTraining, copy that transform's GO
    var clone = CloneIntoScene(src.gameObject, scene, parent);
    return clone.transform;
}

// Remove previous wiring clones if re-run
string[] staleNames = {
    "WholeChicken_Blockout_01", "ChickenStagingPoint", "ChickenLoadTarget",
    "ChickenLoad_InteractionTrigger", "StockLid_InteractionTrigger",
    "StockWaterStream", "StockWaterStreamParticles", "StockBubbleParticles", "StockSteamParticles",
    "StockPowerIndicator", "StockHeatIndicator", "StockTankWater",
    "AromaticsIngredientSet_Blockout", "BrothPot_Station", "BrothLadle_Station",
    "MeatChoices", "SeasoningPacks", "SharedToppingsStation", "StockScoop_InteractionTrigger",
    "ChickenStockFlowAutoTestHost", "BrothFlowAutoTestHost"
};
foreach (var n in staleNames)
{
    foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()
                 .Where(t => t != null && t.gameObject.scene.path == IntegrationPath && t.name == n)
                 .ToArray())
    {
        // only destroy top-level wiring hosts / known clones, not nested machine mesh names except ingredient set
        if (n == "AromaticsIngredientSet_Blockout" && t.parent != null && t.parent.name == "AromaticsBasket_Root")
        {
            Object.DestroyImmediate(t.gameObject);
            continue;
        }
        if (t.parent == null || t.parent == stockGo.transform || t.parent == skeleton.transform ||
            t.parent == machine.transform || t.parent.name == "WorkflowIntegration_Skeleton" ||
            t.parent.name == "ChickenStock_GateSkeleton" || t.parent.name == "BrothStation_Skeleton")
        {
            Object.DestroyImmediate(t.gameObject);
        }
    }
}

var chickenSrc = FindInScene(RealProcessPath, "WholeChicken_Blockout_01");
Transform wholeChicken = null;
if (chickenSrc != null)
{
    var chickenClone = CloneIntoScene(chickenSrc.gameObject, scene, stockGo.transform);
    wholeChicken = chickenClone.transform;
    sb.AppendLine("copied WholeChicken_Blockout_01");
}

var staging = CopyNamed("ChickenStagingPoint", stockGo.transform);
var loadTarget = CopyNamed("ChickenLoadTarget", stockGo.transform);
var chickenLoadTrigger = CopyNamed("ChickenLoad_InteractionTrigger", stockGo.transform);
var lidTrigger = CopyNamed("StockLid_InteractionTrigger", stockGo.transform);
var waterStream = CopyNamed("StockWaterStream", stockGo.transform);
var waterStreamParticlesTf = CopyNamed("StockWaterStreamParticles", stockGo.transform);
var bubbleParticlesTf = CopyNamed("StockBubbleParticles", stockGo.transform);
var steamParticlesTf = CopyNamed("StockSteamParticles", stockGo.transform);
var powerInd = CopyNamed("StockPowerIndicator", stockGo.transform);
var heatInd = CopyNamed("StockHeatIndicator", stockGo.transform);
var stockTankWater = CopyNamed("StockTankWater", stockGo.transform);

var ingredientSrc = FindInScene(RealProcessPath, "AromaticsIngredientSet_Blockout");
GameObject ingredientSet = null;
if (ingredientSrc != null && aromaticsBasketRoot != null)
{
    ingredientSet = CloneIntoScene(ingredientSrc.gameObject, scene, aromaticsBasketRoot);
    sb.AppendLine("copied AromaticsIngredientSet_Blockout under basket");
}

if (staging == null || loadTarget == null || chickenLoadTrigger == null || lidTrigger == null)
{
    EditorSceneManager.CloseScene(real, true);
    return "FAIL: RealProcess copy missing staging/load/lid triggers"
        + " staging=" + (staging != null)
        + " load=" + (loadTarget != null)
        + " chickenTrig=" + (chickenLoadTrigger != null)
        + " lidTrig=" + (lidTrigger != null);
}

EditorSceneManager.CloseScene(real, true); // discard — never save prototype
sb.AppendLine("closed RealProcess without save");

// Ensure water tank children exist under stock host if copy failed partially
if (stockTankWater == null)
{
    var go = new GameObject("StockTankWater");
    go.transform.SetParent(stockGo.transform, false);
    stockTankWater = go.transform;
}
Transform brothVolume = stockTankWater.Find("StockTankWaterVolume");
Transform brothSurface = stockTankWater.Find("StockTankWaterSurface");
if (brothVolume == null)
{
    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
    cube.name = "StockTankWaterVolume";
    Object.DestroyImmediate(cube.GetComponent<Collider>());
    cube.transform.SetParent(stockTankWater, false);
    brothVolume = cube.transform;
}
if (brothSurface == null)
{
    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
    quad.name = "StockTankWaterSurface";
    Object.DestroyImmediate(quad.GetComponent<Collider>());
    quad.transform.SetParent(stockTankWater, false);
    brothSurface = quad.transform;
}

var clearVolMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/ChickenStock/M_StockClearWater_Volume.mat");
var clearSurfMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Kitchen/ChickenStock/M_StockClearWater_Surface.mat");
var particleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_HotWater_Particle.mat");
if (clearVolMat != null)
{
    var r = brothVolume.GetComponent<Renderer>();
    if (r != null) r.sharedMaterial = clearVolMat;
}
if (clearSurfMat != null)
{
    var r = brothSurface.GetComponent<Renderer>();
    if (r != null) r.sharedMaterial = clearSurfMat;
}

// ---------- visual controller on stock host ----------
var brothVisual = stockGo.GetComponent<ChickenBrothVisualController>();
if (brothVisual == null) brothVisual = stockGo.AddComponent<ChickenBrothVisualController>();
brothVisual.ConfigureRenderers(
    brothVolume.GetComponent<Renderer>(),
    brothSurface.GetComponent<Renderer>());
var bubblePs = bubbleParticlesTf != null ? bubbleParticlesTf.GetComponent<ParticleSystem>() : null;
var steamPs = steamParticlesTf != null ? steamParticlesTf.GetComponent<ParticleSystem>() : null;
brothVisual.ConfigureParticles(bubblePs, steamPs);

// ---------- wire V2 serialized refs ----------
var stockSo = new SerializedObject(stock);
SetRef(stockSo, "wholeChicken", wholeChicken);
SetRef(stockSo, "chickenStagingPoint", staging);
SetRef(stockSo, "chickenLoadTarget", loadTarget);
SetRef(stockSo, "aromaticsBasketRoot", aromaticsBasketRoot);
SetRef(stockSo, "basketRestAnchor", basketRest);
SetRef(stockSo, "basketLiftTarget", basketLift);
SetRef(stockSo, "aromaticsIngredientSet", ingredientSet);
SetRef(stockSo, "brothVolume", brothVolume);
SetRef(stockSo, "brothSurface", brothSurface);
SetRef(stockSo, "waterFloorAnchor", floorHole != null ? floorHole : waterFlowTarget);
SetRef(stockSo, "waterSurfaceAnchor", waterSurfaceAnchor);
SetRef(stockSo, "waterStreamVisual", waterStream != null ? waterStream.gameObject : null);
SetRef(stockSo, "waterStreamParticles", waterStreamParticlesTf != null ? waterStreamParticlesTf.GetComponent<ParticleSystem>() : null);
SetRef(stockSo, "clearWaterVolumeMaterial", clearVolMat);
SetRef(stockSo, "clearWaterSurfaceMaterial", clearSurfMat);
SetRef(stockSo, "lidPivot", lidPivot);
SetRef(stockSo, "brothVisual", brothVisual);
SetRef(stockSo, "powerIndicatorRenderer", powerInd != null ? powerInd.GetComponent<Renderer>() : null);
SetRef(stockSo, "heatIndicatorRenderer", heatInd != null ? heatInd.GetComponent<Renderer>() : null);
SetFloat(stockSo, "cookDuration", 1.2f);
SetFloat(stockSo, "waterFillDuration", 0.6f);
SetFloat(stockSo, "chickenMoveDuration", 0.15f);
SetFloat(stockSo, "basketMoveDuration", 0.2f);
SetFloat(stockSo, "lidMoveDuration", 0.2f);
stockSo.ApplyModifiedPropertiesWithoutUndo();
sb.AppendLine("wired ChickenStockPreparationControllerV2 anchors");

// ---------- interactables on triggers ----------
var basketIx = EnsureComponent<ChickenStockBasketInteractableV2>(aromaticsBasketRoot.gameObject);
basketIx.SetController(stock);
if (aromaticsBasketRoot.GetComponent<Collider>() == null)
    EnsureBoxTrigger(aromaticsBasketRoot.gameObject, Vector3.zero, new Vector3(0.35f, 0.25f, 0.35f));

var waterIx = EnsureComponent<ChickenStockWaterInteractableV2>(faucetTrigger.gameObject);
waterIx.SetController(stock);

var panelIx = EnsureComponent<ChickenStockControlPanelInteractable>(panelTrigger.gameObject);
panelIx.SetController(stock);

var lidIx = EnsureComponent<ChickenStockLidInteractableV2>(lidTrigger.gameObject);
lidIx.SetController(stock);

var chickenIx = EnsureComponent<ChickenStockChickenInteractableV2>(chickenLoadTrigger.gameObject);
chickenIx.SetController(stock);

sb.AppendLine("bound Lid/Basket/Water/Chicken/Panel interactables");

// ---------- Broth station: prefab + copy packs from BrothPrep ----------
var brothAddon = EditorSceneManager.OpenScene(BrothPrepPath, OpenSceneMode.Additive);

// Prefer prefab for pot; fall back to scene copy
GameObject potGo = null;
var potPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrothPotPrefabPath);
if (potPrefab != null)
{
    potGo = (GameObject)PrefabUtility.InstantiatePrefab(potPrefab, scene);
    potGo.name = "BrothPot_Station";
    // Match BrothPrep world pose
    var potSrc = FindInScene(BrothPrepPath, "BrothPot_Station");
    if (potSrc != null)
    {
        potGo.transform.SetPositionAndRotation(potSrc.position, potSrc.rotation);
        potGo.transform.localScale = potSrc.localScale;
    }
    sb.AppendLine("instanced BrothPot_Station prefab");
}
else
{
    var potSrc = FindInScene(BrothPrepPath, "BrothPot_Station");
    if (potSrc != null)
    {
        potGo = CloneIntoScene(potSrc.gameObject, scene, null);
        sb.AppendLine("copied BrothPot_Station from BrothPrep");
    }
}

GameObject CloneBrothRoot(string name)
{
    var src = FindInScene(BrothPrepPath, name);
    if (src == null) return null;
    return CloneIntoScene(src.gameObject, scene, null);
}

var ladleGo = CloneBrothRoot("BrothLadle_Station");
var meatGo = CloneBrothRoot("MeatChoices");
var seasoningGo = CloneBrothRoot("SeasoningPacks");
var toppingsGo = CloneBrothRoot("SharedToppingsStation");
var scoopSrc = FindInScene(BrothPrepPath, "StockScoop_InteractionTrigger");
GameObject scoopGo = null;
if (scoopSrc != null)
{
    scoopGo = CloneIntoScene(scoopSrc.gameObject, scene, machine.transform);
    scoopGo.transform.SetPositionAndRotation(scoopSrc.position, scoopSrc.rotation);
    scoopGo.transform.localScale = scoopSrc.localScale;
}

EditorSceneManager.CloseScene(brothAddon, true);
sb.AppendLine("closed BrothPrep without save");
sb.AppendLine("broth copies pot=" + (potGo != null)
    + " ladle=" + (ladleGo != null)
    + " meat=" + (meatGo != null)
    + " seasoning=" + (seasoningGo != null)
    + " toppings=" + (toppingsGo != null)
    + " scoop=" + (scoopGo != null));

if (potGo == null || ladleGo == null || meatGo == null || seasoningGo == null || toppingsGo == null)
    return "FAIL: Broth interactable copy incomplete | " + sb.ToString();

// Orders + stock gate on broth controller
var beef = AssetDatabase.LoadAssetAtPath<BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_OriginalBeef.asset");
var tomato = AssetDatabase.LoadAssetAtPath<BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_TomatoPork.asset");
var spicy = AssetDatabase.LoadAssetAtPath<BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_SpicyChicken.asset");
var potVisual = potGo.GetComponent<BrothPotVisualController>()
                ?? potGo.GetComponentInChildren<BrothPotVisualController>(true);
broth.Configure(new[] { beef, tomato, spicy }, potVisual, stock, debugStockReady: false);
var brothSo = new SerializedObject(broth);
SetFloat(brothSo, "heatDurationSeconds", 0.8f);
brothSo.ApplyModifiedPropertiesWithoutUndo();
sb.AppendLine("configured BrothPreparationController orders+stock+pot");

// Rebind interactables to integration broth/ladle
var ladle = ladleGo.GetComponent<BrothLadleController>()
            ?? ladleGo.GetComponentInChildren<BrothLadleController>(true);
if (ladle != null)
{
    // Keep existing visual anchors from clone; only swap controller via Configure if we can read fields
    var lso = new SerializedObject(ladle);
    SetRef(lso, "controller", broth);
    lso.ApplyModifiedPropertiesWithoutUndo();
}

foreach (var meat in meatGo.GetComponentsInChildren<BrothMeatChoiceInteractable>(true))
{
    var mso = new SerializedObject(meat);
    var flavorProp = mso.FindProperty("meat");
    var meatType = flavorProp != null ? (BrothMeatType)flavorProp.enumValueIndex : BrothMeatType.Beef;
    var nameProp = mso.FindProperty("displayName");
    var dname = nameProp != null ? nameProp.stringValue : meat.gameObject.name;
    meat.Configure(broth, meatType, dname);
}

foreach (var pack in seasoningGo.GetComponentsInChildren<BrothSeasoningPackInteractable>(true))
{
    var pso = new SerializedObject(pack);
    var fprop = pso.FindProperty("flavor");
    var flavor = fprop != null ? (BrothFlavorType)fprop.enumValueIndex : BrothFlavorType.Original;
    var nameProp = pso.FindProperty("displayName");
    var dname = nameProp != null ? nameProp.stringValue : pack.gameObject.name;
    pack.Configure(broth, flavor, dname);
}

foreach (var top in toppingsGo.GetComponentsInChildren<BrothSharedToppingsInteractable>(true))
    top.Configure(broth);

foreach (var pour in potGo.GetComponentsInChildren<BrothPotPourInteractable>(true))
    pour.Configure(broth, ladle);

foreach (var ind in potGo.GetComponentsInChildren<BrothInductionInteractable>(true))
    ind.Configure(broth);

if (scoopGo != null)
{
    var scoop = EnsureComponent<BrothStockScoopInteractable>(scoopGo);
    scoop.Configure(broth, ladle);
}

sb.AppendLine("rebound Broth interactables to integration controller");

// ---------- B3: requireBrothReady on + AutoTest still overrides for noodle path ----------
var serving = Object.FindAnyObjectByType<NoodleServingController>();
if (serving != null)
{
    serving.SetBrothController(broth);
    serving.SetRequireBrothReady(true);
    sb.AppendLine("enabled requireBrothReady=true on NoodleServingController");
}

// ---------- AutoTest hosts ----------
var noodleHost = GameObject.Find("WorkflowIntegration_Skeleton/NoodleFlowAutoTestHost");
if (noodleHost == null)
{
    noodleHost = new GameObject("NoodleFlowAutoTestHost");
    noodleHost.transform.SetParent(skeleton.transform, false);
}
if (noodleHost.GetComponent<NoodleFlowAutoTest>() == null)
    noodleHost.AddComponent<NoodleFlowAutoTest>();

var stockTestHost = GameObject.Find("WorkflowIntegration_Skeleton/ChickenStockFlowAutoTestHost");
if (stockTestHost == null)
{
    stockTestHost = new GameObject("ChickenStockFlowAutoTestHost");
    stockTestHost.transform.SetParent(skeleton.transform, false);
}
var stockTest = stockTestHost.GetComponent<ChickenStockFlowAutoTestV2>();
if (stockTest == null) stockTest = stockTestHost.AddComponent<ChickenStockFlowAutoTestV2>();
var stSo = new SerializedObject(stockTest);
SetRef(stSo, "controller", stock);
SetRef(stSo, "brothVisual", brothVisual);
SetBool(stSo, "runOnStart", false);
SetBool(stSo, "stopPlayModeWhenDone", false);
stSo.ApplyModifiedPropertiesWithoutUndo();

var brothTestHost = GameObject.Find("WorkflowIntegration_Skeleton/BrothFlowAutoTestHost");
if (brothTestHost == null)
{
    brothTestHost = new GameObject("BrothFlowAutoTestHost");
    brothTestHost.transform.SetParent(skeleton.transform, false);
}
var brothTest = brothTestHost.GetComponent<BrothFlowAutoTest>();
if (brothTest == null) brothTest = brothTestHost.AddComponent<BrothFlowAutoTest>();
var btSo = new SerializedObject(brothTest);
SetRef(btSo, "controller", broth);
SetRef(btSo, "ladle", ladle);
SetBool(btSo, "runOnStart", false);
SetBool(btSo, "stopPlayModeWhenDone", false);
btSo.ApplyModifiedPropertiesWithoutUndo();

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);

// Verify bindings
var verify = new SerializedObject(stock);
bool Bound(string f) => verify.FindProperty(f).objectReferenceValue != null;
sb.AppendLine("VERIFY stock"
    + " lidPivot=" + Bound("lidPivot")
    + " basket=" + Bound("aromaticsBasketRoot")
    + " waterSurface=" + Bound("waterSurfaceAnchor")
    + " chicken=" + Bound("wholeChicken")
    + " visual=" + Bound("brothVisual"));
sb.AppendLine("VERIFY interactables"
    + " lid=" + (Object.FindAnyObjectByType<ChickenStockLidInteractableV2>() != null)
    + " basket=" + (Object.FindAnyObjectByType<ChickenStockBasketInteractableV2>() != null)
    + " water=" + (Object.FindAnyObjectByType<ChickenStockWaterInteractableV2>() != null)
    + " scoop=" + (Object.FindAnyObjectByType<BrothStockScoopInteractable>() != null)
    + " ladle=" + (Object.FindAnyObjectByType<BrothLadleController>() != null)
    + " pot=" + (Object.FindAnyObjectByType<BrothPotVisualController>() != null));
var serveSo = new SerializedObject(serving);
sb.AppendLine("VERIFY requireBrothReady=" + serveSo.FindProperty("requireBrothReady").boolValue);

return sb.ToString();
