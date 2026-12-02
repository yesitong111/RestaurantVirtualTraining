using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_VerifyFixShot
{
    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity",
            OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        var mb = BoundsOf(machine);
        var camGo = new GameObject("_TEMP_VerifyCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 40f;
        cam.fieldOfView = 50f;
        // Similar to user screenshot: front-left three-quarter looking into tank
        cam.transform.position = new Vector3(mb.min.x - 0.35f, 1.55f, mb.min.z - 1.1f);
        cam.transform.LookAt(new Vector3(mb.center.x, 0.78f, mb.center.z));

        var dir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "08_BrothAndText_Fixed.png");

        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(camGo);

        // Also front view for text readability
        camGo = new GameObject("_TEMP_VerifyCam2");
        cam = camGo.AddComponent<Camera>();
        cam.enabled = false;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 40f;
        cam.fieldOfView = 45f;
        cam.transform.position = new Vector3(mb.center.x, 1.7f, mb.min.z - 1.5f);
        cam.transform.LookAt(new Vector3(mb.center.x, 1.1f, mb.center.z));
        rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        var path2 = Path.Combine(dir, "09_TextFacing_Check.png");
        File.WriteAllBytes(path2, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(camGo);

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
        return path + " | " + path2;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
