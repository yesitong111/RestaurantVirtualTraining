using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.UI.TrainingApp;

var path = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
var tomato = Object.FindAnyObjectByType<TomatoDicingController>(FindObjectsInactive.Include);
var broth = Object.FindAnyObjectByType<BrothPreparationController>(FindObjectsInactive.Include);
var flow = Object.FindAnyObjectByType<TrainingAppFlowController>(FindObjectsInactive.Include);
var knowledge = GameObject.Find("Panel_IngredientKnowledge");
if (knowledge != null && knowledge.GetComponent<CognitionPanelController>() == null)
    knowledge.AddComponent<CognitionPanelController>();
var instructions = GameObject.Find("Panel_Instructions");
if (instructions != null && instructions.GetComponent<InstructionsPanelController>() == null)
    instructions.AddComponent<InstructionsPanelController>();
if (flow != null && flow.GetComponent<TrainingUiPanelBootstrap>() == null)
    flow.gameObject.AddComponent<TrainingUiPanelBootstrap>();

if (tomato == null)
{
    return "NEED_TOMATO_WIRE broth=" + (broth != null)
           + " toppings=" + (GameObject.Find("SharedToppingsStation") != null);
}

if (broth != null)
{
    var so = new SerializedObject(broth);
    so.FindProperty("tomatoDicing").objectReferenceValue = tomato;
    so.FindProperty("requireTomatoDicedForToppings").boolValue = true;
    so.ApplyModifiedPropertiesWithoutUndo();
    tomato.BindBrothController(broth);
}

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);

EditorBuildSettings.scenes = new[]
{
    new EditorBuildSettingsScene(path, true)
};

return "tomato=" + tomato.name
       + " flow=" + (flow != null)
       + " knowledgeCtrl=" + (knowledge != null && knowledge.GetComponent<CognitionPanelController>() != null)
       + " instructionsCtrl=" + (instructions != null && instructions.GetComponent<InstructionsPanelController>() != null)
       + " buildScenes=" + EditorBuildSettings.scenes.Length;
