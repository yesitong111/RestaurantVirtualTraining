using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_ConfirmFinal
{
    public static object All()
    {
        var root = GameObject.Find("_TempStationLabels");
        if (root != null)
        {
            foreach (var tm in root.GetComponentsInChildren<TextMesh>(true))
            {
                var e = tm.transform.eulerAngles;
                tm.transform.rotation = Quaternion.Euler(e.x, 180f, e.z);
                var ls = tm.transform.localScale;
                if (ls.x < 0f) tm.transform.localScale = new Vector3(Mathf.Abs(ls.x), ls.y, ls.z);
            }
        }
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var vol = GameObject.Find("ChickenBrothVolume_Blockout");
        var vb = vol.GetComponent<Renderer>().bounds;
        var board = GameObject.Find("WorkflowSteps_Blockout");
        var step = board.transform.Find("Step_1");
        var label = root != null ? root.GetComponentInChildren<TextMesh>() : null;
        return new
        {
            scene = scene.path,
            volMin = new[] { vb.min.x, vb.min.y, vb.min.z },
            volMax = new[] { vb.max.x, vb.max.y, vb.max.z },
            volSize = new[] { vb.size.x, vb.size.y, vb.size.z },
            stepFwd = new[] { step.forward.x, step.forward.y, step.forward.z },
            labelYaw = label != null ? label.transform.eulerAngles.y : -1f,
            labelText = label != null ? label.text : null
        };
    }
}
