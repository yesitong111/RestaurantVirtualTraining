using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

var sb = new StringBuilder();
var lights = GameObject.Find("Z_Lighting");
if (lights == null)
{
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        if (t.name == "Z_Lighting") { lights = t.gameObject; break; }
}
if (lights == null) return "NO_LIGHTS";

int n = 0;
foreach (Transform c in lights.transform)
{
    Undo.RecordObject(c, "STORE-008 lamp y");
    var p = c.position;
    p.y = 2.55f; // under KitchenCeiling (~3.0)
    c.position = p;
    n++;
    sb.AppendLine($"LAMP {c.name} y=2.55");
}
Physics.SyncTransforms();
EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
sb.AppendLine($"FIXED_LAMPS={n}");
return sb.ToString();
