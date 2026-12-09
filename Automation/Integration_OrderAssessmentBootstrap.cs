// Create SharedOrderSession + AssessmentScoringRules assets and wire into TrainingUI_Canvas.
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RestaurantVirtualTraining.UI.TrainingApp;
using RestaurantVirtualTraining.Training.Orders;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;

const string IntegrationPath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
const string SessionPath = "Assets/ScriptableObjects/Orders/SharedOrderSession.asset";
const string RulesPath = "Assets/ScriptableObjects/Orders/AssessmentScoringRules_Default.asset";

var sb = new StringBuilder();
if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects/Orders"))
{
    if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects"))
        AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
    AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Orders");
}

SharedOrderSessionData session = AssetDatabase.LoadAssetAtPath<SharedOrderSessionData>(SessionPath);
if (session == null)
{
    session = ScriptableObject.CreateInstance<SharedOrderSessionData>();
    AssetDatabase.CreateAsset(session, SessionPath);
    sb.AppendLine("created SharedOrderSession");
}

AssessmentScoringRules rules = AssetDatabase.LoadAssetAtPath<AssessmentScoringRules>(RulesPath);
if (rules == null)
{
    rules = ScriptableObject.CreateInstance<AssessmentScoringRules>();
    AssetDatabase.CreateAsset(rules, RulesPath);
    sb.AppendLine("created AssessmentScoringRules_Default");
}

AssetDatabase.SaveAssets();

var scene = EditorSceneManager.OpenScene(IntegrationPath, OpenSceneMode.Single);
var canvas = GameObject.Find("TrainingUI_Canvas");
if (canvas == null) return "FAIL: TrainingUI_Canvas missing";

var flow = canvas.GetComponent<TrainingAppFlowController>();
if (flow == null) return "FAIL: TrainingAppFlowController missing";

var tracker = canvas.GetComponent<OrderCompletionTracker>();
if (tracker == null) tracker = canvas.AddComponent<OrderCompletionTracker>();

var stock = Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>();
var broth = Object.FindAnyObjectByType<BrothPreparationController>();
var cooking = Object.FindAnyObjectByType<NoodleBasketCookingController>();
var serving = Object.FindAnyObjectByType<NoodleServingController>();
tracker.Configure(session, rules, stock, broth, cooking, serving);
flow.ConfigureOrderSystem(session, rules);

// Host for OrderCompletionAutoTest
var skeleton = GameObject.Find("WorkflowIntegration_Skeleton");
if (skeleton == null) skeleton = canvas;
var testHost = GameObject.Find("WorkflowIntegration_Skeleton/OrderCompletionAutoTestHost");
if (testHost == null)
{
    testHost = new GameObject("OrderCompletionAutoTestHost");
    testHost.transform.SetParent(skeleton.transform, false);
}
var auto = testHost.GetComponent<OrderCompletionAutoTest>();
if (auto == null) auto = testHost.AddComponent<OrderCompletionAutoTest>();
var so = new SerializedObject(auto);
so.FindProperty("sessionData").objectReferenceValue = session;
so.FindProperty("rules").objectReferenceValue = rules;
so.FindProperty("tracker").objectReferenceValue = tracker;
so.FindProperty("broth").objectReferenceValue = broth;
so.FindProperty("stock").objectReferenceValue = stock;
so.FindProperty("cooking").objectReferenceValue = cooking;
so.FindProperty("serving").objectReferenceValue = serving;
so.FindProperty("runOnStart").boolValue = false;
so.FindProperty("stopPlayModeWhenDone").boolValue = false;
so.ApplyModifiedPropertiesWithoutUndo();

// Persist flow refs
var flowSo = new SerializedObject(flow);
flowSo.FindProperty("sharedOrderSession").objectReferenceValue = session;
flowSo.FindProperty("assessmentRules").objectReferenceValue = rules;
flowSo.FindProperty("orderTracker").objectReferenceValue = tracker;
flowSo.ApplyModifiedPropertiesWithoutUndo();

var trackerSo = new SerializedObject(tracker);
trackerSo.FindProperty("sessionData").objectReferenceValue = session;
trackerSo.FindProperty("scoringRules").objectReferenceValue = rules;
trackerSo.FindProperty("stockController").objectReferenceValue = stock;
trackerSo.FindProperty("brothController").objectReferenceValue = broth;
trackerSo.FindProperty("cookingController").objectReferenceValue = cooking;
trackerSo.FindProperty("servingController").objectReferenceValue = serving;
trackerSo.ApplyModifiedPropertiesWithoutUndo();

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
sb.AppendLine("wired session+rules+tracker+autoTestHost");
return sb.ToString();
