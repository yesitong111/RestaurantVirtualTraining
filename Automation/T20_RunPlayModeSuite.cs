// 进入 PlayMode 后由后续 poll 脚本驱动各 AutoTest。
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

var path = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
if (!Application.isPlaying)
{
    if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != path)
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    EditorApplication.isPlaying = true;
    return "ENTERING_PLAY";
}
return "ALREADY_PLAYING";
