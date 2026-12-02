using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_Prep_CaptureAll
{
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Blockout";
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparationPrototype.unity";

    public static string All()
    {
        Directory.CreateDirectory(ShotDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var machine = GameObject.Find("ChickenBrothMachine");
        var mb = BoundsOf(machine);
        var tankCenter = new Vector3(mb.center.x + 0.04f, 0.58f, mb.center.z + 0.05f);
        var dim = FindInc("TankInterior_DimBox");
        var c1 = FindInc("WholeChicken_Blockout_01");
        var c2 = FindInc("WholeChicken_Blockout_02");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var player = GameObject.Find("Player");
        Vector3 playerOrig = player != null ? player.transform.position : Vector3.zero;
        Quaternion playerOrigRot = player != null ? player.transform.rotation : Quaternion.identity;

        if (c1 != null) c1.SetActive(true);
        if (c2 != null) c2.SetActive(false); // honest: two do not fit

        // Ensure chicken2 object still exists for hierarchy clarity
        if (c2 == null)
        {
            // recreate disabled placeholder marker under chickens root
            var root = GameObject.Find("WholeChickens_Blockout");
            if (root != null)
            {
                c2 = new GameObject("WholeChicken_Blockout_02");
                c2.transform.SetParent(root.transform, false);
                c2.SetActive(false);
            }
        }

        var camGo = new GameObject("_TEMP_ShotCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 50f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 50f;
        cam.enabled = false;

        void Shot(string file, Vector3 pos, Vector3 look, Action prep = null)
        {
            prep?.Invoke();
            cam.transform.position = pos;
            cam.transform.LookAt(look);
            Render(cam, Path.Combine(ShotDir, file), 1600, 900);
        }

        // 01 kitchen
        Shot("01_ChickenBrothMachine_InKitchen.png",
            new Vector3(mb.center.x - 1.2f, 1.55f, mb.min.z - 1.8f),
            mb.center + Vector3.up * 0.4f,
            () => { SetBroth(true); if (dim) dim.SetActive(false); });

        // 02 dimensions
        Shot("02_TankInterior_Dimensions.png",
            tankCenter + new Vector3(0.55f, 0.55f, 0.6f),
            tankCenter,
            () => { SetBroth(false); if (dim) dim.SetActive(true); });

        // 03 one chicken
        var c1c = c1 != null ? BoundsOf(c1).center : tankCenter;
        Shot("03_OneChicken_Blockout.png",
            c1c + new Vector3(0.32f, 0.28f, 0.32f),
            c1c,
            () => { SetBroth(false); if (dim) dim.SetActive(false); if (c2) c2.SetActive(false); });

        // 04 two chicken attempt (only one present — document empty side)
        Shot("04_TwoChicken_Blockout.png",
            tankCenter + new Vector3(0.4f, 0.4f, 0.45f),
            tankCenter,
            () => { SetBroth(false); if (dim) dim.SetActive(false); if (c2) c2.SetActive(false); });

        // 05 aromatics
        Shot("05_AromaticsBasket_Ingredients.png",
            basket.position + new Vector3(0.22f, 0.25f, 0.18f),
            basket.position + Vector3.up * 0.02f,
            () => { SetBroth(false); });

        // 06 broth
        Shot("06_GoldenChickenBroth_Surface.png",
            tankCenter + new Vector3(0.42f, 0.48f, 0.35f),
            tankCenter + Vector3.up * 0.04f,
            () => { SetBroth(true); if (dim) dim.SetActive(false); });

        // 07 first person via player camera if possible
        SetBroth(true);
        if (dim) dim.SetActive(false);
        if (player != null)
        {
            player.transform.position = new Vector3(mb.center.x, 0.02f, mb.min.z - 0.95f);
            var fps = player.GetComponentInChildren<Camera>();
            if (fps != null)
            {
                fps.transform.position = player.transform.position + Vector3.up * 1.6f;
                fps.transform.LookAt(new Vector3(mb.center.x, 0.68f, mb.center.z));
                Render(fps, Path.Combine(ShotDir, "07_FirstPerson_Workflow.png"), 1600, 900);
            }
            else
            {
                Shot("07_FirstPerson_Workflow.png",
                    new Vector3(mb.center.x, 1.55f, mb.min.z - 0.95f),
                    new Vector3(mb.center.x, 0.7f, mb.center.z));
            }
            player.transform.position = playerOrig;
            player.transform.rotation = playerOrigRot;
        }
        else
        {
            Shot("07_FirstPerson_Workflow.png",
                new Vector3(mb.center.x, 1.55f, mb.min.z - 0.95f),
                new Vector3(mb.center.x, 0.7f, mb.center.z));
        }

        // restore visibility
        SetBroth(true);
        if (dim) dim.SetActive(false);
        if (c1) c1.SetActive(true);
        if (c2) c2.SetActive(false);

        UnityEngine.Object.DestroyImmediate(camGo);
        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();

        var files = Directory.GetFiles(ShotDir, "*.png");
        var info = new List<string>();
        foreach (var f in files) info.Add(Path.GetFileName(f) + "=" + new FileInfo(f).Length);
        return string.Join("\n", info);
    }

    static void Render(Camera cam, string path, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prevT = cam.targetTexture;
        var prevActive = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, ImageConversion.EncodeToPNG(tex));
        cam.targetTexture = prevT;
        RenderTexture.active = prevActive;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
    }

    static void SetBroth(bool on)
    {
        foreach (var n in new[] { "ChickenBrothVolume_Blockout", "ChickenBrothSurface_Blockout", "BrothFatSpots_Blockout" })
        {
            var go = FindInc(n);
            if (go != null) go.SetActive(on);
        }
    }

    static GameObject FindInc(string name)
    {
        foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == name) return t.gameObject;
        return null;
    }

    static Transform FindDeep(Transform t, string token)
    {
        if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var f = FindDeep(t.GetChild(i), token);
            if (f != null) return f;
        }
        return null;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
