using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;

if (EditorApplication.isPlaying)
{
    EditorApplication.isPlaying = false;
    return "STOPPING_PLAY";
}

var path = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
var tomato = Object.FindAnyObjectByType<TomatoDicingController>(FindObjectsInactive.Include);
var broth = Object.FindAnyObjectByType<BrothPreparationController>(FindObjectsInactive.Include);
var auto = Object.FindAnyObjectByType<TomatoDicingFlowAutoTest>(FindObjectsInactive.Include);
if (auto == null)
{
    var go = new GameObject("TomatoDicingFlowAutoTest");
    auto = go.AddComponent<TomatoDicingFlowAutoTest>();
}
var so = new SerializedObject(auto);
so.FindProperty("brothController").objectReferenceValue = broth;
so.FindProperty("tomatoDicing").objectReferenceValue = tomato;
so.FindProperty("runOnStart").boolValue = false;
so.FindProperty("stopPlayModeWhenDone").boolValue = false;
so.ApplyModifiedPropertiesWithoutUndo();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return "tomatoAuto=" + (auto != null) + " tomato=" + (tomato != null) + " broth=" + (broth != null);
