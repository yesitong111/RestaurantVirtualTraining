using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

public static class ChickenBroth_TextYawTest
{
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        var machine = GameObject.Find("ChickenBrothMachine");
        var mb = BoundsOf(machine);
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");

        // Hide workflow for clean test
        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board != null) board.SetActive(false);

        // Clean prior test
        var old = GameObject.Find("_TEMP_YawTest");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var root = new GameObject("_TEMP_YawTest");
        root.transform.SetParent(temp.transform, false);

        void Make(string name, float yaw, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = name + " READABLE?";
            tmp.fontSize = 2.4f;
            tmp.color = Color.yellow;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(4f, 0.2f);
        }

        float z = mb.min.z - 0.35f;
        float x = mb.center.x;
        Make("YAW_0", 0f, new Vector3(x, 1.55f, z));
        Make("YAW_180", 180f, new Vector3(x, 1.35f, z));
        Make("YAW_0_NEGX", 0f, new Vector3(x, 1.15f, z));
        var neg = root.transform.Find("YAW_0_NEGX");
        neg.localScale = new Vector3(-1f, 1f, 1f);

        // Camera from front (player side)
        var camGo = new GameObject("_TEMP_YawCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 40f;
        cam.fieldOfView = 35f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
        cam.transform.position = new Vector3(x, 1.35f, mb.min.z - 1.6f);
        cam.transform.LookAt(new Vector3(x, 1.35f, z));
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        Directory.CreateDirectory(ShotDir);
        File.WriteAllBytes(Path.Combine(ShotDir, "25_YawTest_FromFront.png"), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(camGo);

        if (board != null) board.SetActive(true);
        return "wrote 25_YawTest_FromFront.png";
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
