using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RestaurantVirtualTraining.UI.TrainingApp;

var path = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

GameObject FindInactive(string name)
{
    var all = Resources.FindObjectsOfTypeAll<Transform>();
    foreach (var t in all)
    {
        if (t == null || t.name != name) continue;
        if (!t.gameObject.scene.IsValid()) continue;
        if (t.gameObject.scene.path != path) continue;
        return t.gameObject;
    }
    return null;
}

var knowledge = FindInactive("Panel_IngredientKnowledge");
var instructions = FindInactive("Panel_Instructions");
var flowGo = Object.FindAnyObjectByType<TrainingAppFlowController>(FindObjectsInactive.Include);

string msg = "knowledge=" + (knowledge != null) + " instructions=" + (instructions != null);
if (knowledge != null)
{
    if (knowledge.GetComponent<CognitionPanelController>() == null)
        knowledge.AddComponent<CognitionPanelController>();
    msg += " knowledgeCtrl=True";
}
if (instructions != null)
{
    if (instructions.GetComponent<InstructionsPanelController>() == null)
        instructions.AddComponent<InstructionsPanelController>();
    msg += " instructionsCtrl=True";
}
if (flowGo != null && flowGo.GetComponent<TrainingUiPanelBootstrap>() == null)
    flowGo.gameObject.AddComponent<TrainingUiPanelBootstrap>();

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
AssetDatabase.SaveAssets();
return msg;
