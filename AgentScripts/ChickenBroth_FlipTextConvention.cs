using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_FlipTextConvention
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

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
        // Common TMP billboard: LookAt then yaw 180
        board.transform.LookAt(playerEye);
        board.transform.Rotate(0f, 180f, 0f);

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
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = steps[i];
            tmp.fontSize = 1.55f;
            tmp.color = new Color(1f, 0.93f, 0.45f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(2.4f, 0.05f);
        }

        // Wall labels: fixed yaw 180 (was readable as LTR "BROTH PREPARATION" before LookAt)
        var labelsRoot = GameObject.Find("_TempStationLabels");
        if (labelsRoot != null)
        {
            foreach (var tm in labelsRoot.GetComponentsInChildren<TextMesh>(true))
            {
                var e = tm.transform.eulerAngles;
                tm.transform.rotation = Quaternion.Euler(e.x, 180f, e.z);
                var ls = tm.transform.localScale;
                if (ls.x < 0f) tm.transform.localScale = new Vector3(Mathf.Abs(ls.x), ls.y, ls.z);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.pivot = mb.center + new Vector3(0f, 0.45f, 0f);
            view.rotation = Quaternion.LookRotation((mb.center + new Vector3(0f, 0.45f, 0f)) - playerEye, Vector3.up);
            view.size = 1.3f;
            view.Repaint();
        }

        // Capture from player eye
        var camGo = new GameObject("_TEMP_VerifyCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 40f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.14f, 0.16f, 0.19f);
        cam.transform.position = playerEye;
        cam.transform.LookAt(mb.center + new Vector3(0f, 0.5f, 0f));
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        System.IO.Directory.CreateDirectory(ShotDir);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(ShotDir, "30_TextLookAtPlus180.png"), tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        UnityEngine.Object.DestroyImmediate(camGo);

        // Broth-only closeup
        var boardGo = board;
        boardGo.SetActive(false);
        var vol = GameObject.Find("ChickenBrothVolume_Blockout");
        var vb = vol.GetComponent<Renderer>().bounds;
        camGo = new GameObject("_TEMP_VerifyCam2");
        cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 32f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.14f, 0.16f, 0.19f);
        cam.transform.position = new Vector3(vb.center.x, 1.2f, mb.min.z - 0.9f);
        cam.transform.LookAt(vb.center);
        rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(ShotDir, "31_BrothClose_NoText.png"), tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        UnityEngine.Object.DestroyImmediate(camGo);
        boardGo.SetActive(true);

        var step1 = board.transform.Find("Step_1");
        return "{\"forward\":[" + step1.forward.x + "," + step1.forward.y + "," + step1.forward.z
            + "],\"dotToPlayer\":" + Vector3.Dot(step1.forward, (playerEye - step1.position).normalized)
            + ",\"vol\":[" + vb.min.z + ".." + vb.max.z + "]}";
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
