using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_CleanTextBoard
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        var mb = BoundsOf(machine);
        Vector3 playerEye = new Vector3(mb.center.x, 1.55f, mb.min.z - 1.8f);

        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                     .Where(t => t.name == "WorkflowSteps_Blockout").Select(t => t.gameObject).ToList())
            UnityEngine.Object.DestroyImmediate(t);

        var board = new GameObject("WorkflowSteps_Blockout");
        board.transform.SetParent(temp.transform, false);
        board.transform.position = new Vector3(mb.center.x, mb.max.y + 0.12f, mb.min.z - 0.25f);
        // One shared facing for all lines
        board.transform.rotation = Quaternion.LookRotation(playerEye - board.transform.position, Vector3.up);

        string[] steps =
        {
            "1. ADD 1-2 WHOLE CHICKENS",
            "2. ADD AROMATICS TO BASKET",
            "3. PLACE BASKET INTO STOCK",
            "4. ADD WATER (optional)",
            "5. CLOSE LID",
            "6. START SIMMERING",
            "7. CHICKEN STOCK READY",
        };
        for (int i = 0; i < steps.Length; i++)
        {
            var go = new GameObject("Step_" + (i + 1));
            go.transform.SetParent(board.transform, false);
            go.transform.localPosition = new Vector3(0f, -i * 0.05f, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 1.55f;
            tmp.color = new Color(1f, 0.93f, 0.45f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(2.4f, 0.05f);
        }

        // Frame Scene view from player eye looking at machine
        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(mb.center + new Vector3(0f, 0.35f, 0f),
                Quaternion.LookRotation((mb.center + new Vector3(0f, 0.35f, 0f)) - playerEye, Vector3.up),
                1.4f);
            view.pivot = mb.center + new Vector3(0f, 0.4f, 0f);
            view.rotation = Quaternion.LookRotation((mb.center + new Vector3(0f, 0.4f, 0f)) - playerEye, Vector3.up);
            view.size = 1.35f;
            view.Repaint();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var step1 = board.transform.Find("Step_1");
        return "{\"boardForward\":[" + board.transform.forward.x + "," + board.transform.forward.y + "," + board.transform.forward.z
            + "],\"stepForward\":[" + step1.forward.x + "," + step1.forward.y + "," + step1.forward.z
            + "],\"dot\":" + Vector3.Dot(step1.forward, (playerEye - step1.position).normalized) + "}";
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
