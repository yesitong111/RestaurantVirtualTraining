using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;

const string BrothPrepPath = "Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity";
const string IntegrationPath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
var sb = new StringBuilder();

Transform FindInLoaded(string scenePath, string name)
{
    return Resources.FindObjectsOfTypeAll<Transform>()
        .FirstOrDefault(t => t != null
            && t.gameObject.scene.IsValid()
            && t.gameObject.scene.path == scenePath
            && t.name == name);
}

GameObject CloneInto(GameObject src, UnityEngine.SceneManagement.Scene destScene)
{
    var clone = (GameObject)PrefabUtility.InstantiatePrefab(
        PrefabUtility.GetCorrespondingObjectFromSource(src) != null
            ? PrefabUtility.GetCorrespondingObjectFromSource(src)
            : src);
    // InstantiatePrefab only works for assets; for scene objects use plain Instantiate.
    if (clone == null || PrefabUtility.GetCorrespondingObjectFromSource(src) == null)
    {
        if (clone != null) Object.DestroyImmediate(clone);
        clone = Object.Instantiate(src);
    }
    clone.name = src.name;
    SceneManagerMove(clone, destScene);
    clone.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
    clone.transform.localScale = src.transform.localScale;
    return clone;
}

void SceneManagerMove(GameObject go, UnityEngine.SceneManagement.Scene scene)
{
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
}

void SetRef(SerializedObject so, string field, Object value)
{
    var p = so.FindProperty(field);
    if (p != null) p.objectReferenceValue = value;
}

var integ = EditorSceneManager.OpenScene(IntegrationPath, OpenSceneMode.Single);
var brothAddon = EditorSceneManager.OpenScene(BrothPrepPath, OpenSceneMode.Additive);

var brothCtrl = Object.FindObjectsByType<BrothPreparationController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
    .FirstOrDefault(c => c.gameObject.scene.path == IntegrationPath);
if (brothCtrl == null)
{
    return "FAIL: Integration BrothPreparationController missing";
}

string[] roots = { "BrothPot_Station", "BrothLadle_Station", "MeatChoices", "SeasoningPacks", "SharedToppingsStation" };
foreach (var name in roots)
{
    var existing = FindInLoaded(IntegrationPath, name);
    if (existing != null)
    {
        Object.DestroyImmediate(existing.gameObject);
        sb.AppendLine("removed old " + name);
    }
}

GameObject CopyRoot(string name)
{
    var src = FindInLoaded(BrothPrepPath, name);
    if (src == null)
    {
        sb.AppendLine("MISS source " + name);
        return null;
    }
    var clone = Object.Instantiate(src.gameObject);
    clone.name = name;
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone, integ);
    clone.transform.SetPositionAndRotation(src.position, src.rotation);
    clone.transform.localScale = src.localScale;
    sb.AppendLine("cloned " + name);
    return clone;
}

var potGo = CopyRoot("BrothPot_Station");
var ladleGo = CopyRoot("BrothLadle_Station");
var meatGo = CopyRoot("MeatChoices");
var seasoningGo = CopyRoot("SeasoningPacks");
var toppingsGo = CopyRoot("SharedToppingsStation");

// Also copy ladle hold/scoop anchors if they live outside the station root
foreach (var anchorName in new[] { "LadleHoldAnchor", "LadleScoopPose" })
{
    var existing = FindInLoaded(IntegrationPath, anchorName);
    if (existing != null) continue;
    var src = FindInLoaded(BrothPrepPath, anchorName);
    if (src == null) { sb.AppendLine("MISS " + anchorName); continue; }
    var clone = Object.Instantiate(src.gameObject);
    clone.name = anchorName;
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone, integ);
    clone.transform.SetPositionAndRotation(src.position, src.rotation);
    clone.transform.localScale = src.localScale;
    sb.AppendLine("cloned " + anchorName);
}

// Stock scoop trigger optional
var scoopExisting = FindInLoaded(IntegrationPath, "StockScoop_InteractionTrigger");
if (scoopExisting == null)
{
    var scoopSrc = FindInLoaded(BrothPrepPath, "StockScoop_InteractionTrigger");
    if (scoopSrc != null)
    {
        var scoop = Object.Instantiate(scoopSrc.gameObject);
        scoop.name = "StockScoop_InteractionTrigger";
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(scoop, integ);
        scoop.transform.SetPositionAndRotation(scoopSrc.position, scoopSrc.rotation);
        sb.AppendLine("cloned StockScoop_InteractionTrigger");
    }
}

EditorSceneManager.CloseScene(brothAddon, true);

if (potGo == null || ladleGo == null || meatGo == null || seasoningGo == null || toppingsGo == null)
    return "FAIL incomplete clone | " + sb;

var potVisual = potGo.GetComponent<BrothPotVisualController>()
                ?? potGo.GetComponentInChildren<BrothPotVisualController>(true);

var beef = AssetDatabase.LoadAssetAtPath<BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_OriginalBeef.asset");
var tomato = AssetDatabase.LoadAssetAtPath<BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_TomatoPork.asset");
var spicy = AssetDatabase.LoadAssetAtPath<BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_SpicyChicken.asset");
var stock = Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.ChickenStock.ChickenStockPreparationControllerV2>();
brothCtrl.Configure(new[] { beef, tomato, spicy }, potVisual, stock, debugStockReady: false);
var brothSo = new SerializedObject(brothCtrl);
var heat = brothSo.FindProperty("heatDurationSeconds");
if (heat != null) heat.floatValue = 0.8f;
brothSo.ApplyModifiedPropertiesWithoutUndo();
sb.AppendLine("configured BrothPreparationController");

var ladle = ladleGo.GetComponent<BrothLadleController>()
            ?? ladleGo.GetComponentInChildren<BrothLadleController>(true);
if (ladle != null)
{
    var lso = new SerializedObject(ladle);
    SetRef(lso, "controller", brothCtrl);
    // Rebind anchors that may have been duplicated with new instances
    var hold = FindInLoaded(IntegrationPath, "LadleHoldAnchor");
    var scoop = FindInLoaded(IntegrationPath, "LadleScoopPose");
    var pour = potGo.transform.Find("LadlePourPose");
    if (hold != null) SetRef(lso, "holdAnchor", hold);
    if (scoop != null) SetRef(lso, "scoopPoseAnchor", scoop);
    if (pour != null) SetRef(lso, "pourPoseAnchor", pour);
    lso.ApplyModifiedPropertiesWithoutUndo();
    sb.AppendLine("rebound ladle controller/anchors");
}

foreach (var meat in meatGo.GetComponentsInChildren<BrothMeatChoiceInteractable>(true))
{
    var mso = new SerializedObject(meat);
    var meatProp = mso.FindProperty("meat");
    var meatType = meatProp != null ? (BrothMeatType)meatProp.enumValueIndex : BrothMeatType.Beef;
    var nameProp = mso.FindProperty("displayName");
    var dname = nameProp != null ? nameProp.stringValue : meat.gameObject.name;
    meat.Configure(brothCtrl, meatType, dname);
}
foreach (var pack in seasoningGo.GetComponentsInChildren<BrothSeasoningPackInteractable>(true))
{
    var pso = new SerializedObject(pack);
    var flavorProp = pso.FindProperty("flavor");
    var flavor = flavorProp != null ? (BrothFlavorType)flavorProp.enumValueIndex : BrothFlavorType.Original;
    var nameProp = pso.FindProperty("displayName");
    var dname = nameProp != null ? nameProp.stringValue : pack.gameObject.name;
    pack.Configure(brothCtrl, flavor, dname);
}
foreach (var top in toppingsGo.GetComponentsInChildren<BrothSharedToppingsInteractable>(true))
{
    var tso = new SerializedObject(top);
    SetRef(tso, "controller", brothCtrl);
    tso.ApplyModifiedPropertiesWithoutUndo();
}
foreach (var pour in potGo.GetComponentsInChildren<BrothPotPourInteractable>(true))
{
    pour.Configure(brothCtrl, ladle);
}
foreach (var ind in potGo.GetComponentsInChildren<BrothInductionInteractable>(true))
{
    var iso = new SerializedObject(ind);
    SetRef(iso, "controller", brothCtrl);
    iso.ApplyModifiedPropertiesWithoutUndo();
}
var scoopIx = Object.FindObjectsByType<BrothStockScoopInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
    .FirstOrDefault(c => c.gameObject.scene.path == IntegrationPath);
if (scoopIx != null) scoopIx.Configure(brothCtrl, ladle);

// Ensure BrothFlowAutoTest exists on integration for testing
var auto = Object.FindObjectsByType<BrothFlowAutoTest>(FindObjectsInactive.Include, FindObjectsSortMode.None)
    .FirstOrDefault(c => c.gameObject.scene.path == IntegrationPath);
if (auto == null)
{
    var host = brothCtrl.gameObject;
    auto = host.AddComponent<BrothFlowAutoTest>();
    sb.AppendLine("added BrothFlowAutoTest on broth controller GO");
}

EditorSceneManager.MarkSceneDirty(integ);
EditorSceneManager.SaveScene(integ);
AssetDatabase.SaveAssets();

sb.AppendLine("VERIFY ladle=" + (ladle != null)
    + " potVisual=" + (potVisual != null)
    + " meats=" + meatGo.GetComponentsInChildren<BrothMeatChoiceInteractable>(true).Length
    + " packs=" + seasoningGo.GetComponentsInChildren<BrothSeasoningPackInteractable>(true).Length
    + " toppings=" + toppingsGo.GetComponentsInChildren<BrothSharedToppingsInteractable>(true).Length);

System.IO.File.WriteAllText(@"G:\RestaurantVirtualTraining_Art\Analysis\BrothIngredients_v01\integration_clone_log.txt", sb.ToString());
return sb.ToString();
