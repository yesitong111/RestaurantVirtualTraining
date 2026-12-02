using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_ApplyMeshHoleShader
{
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity";
    const string MatPath = "Assets/Art/Materials/Kitchen/ChickenBrothMachine/M_ChickenBroth_BasketFineMesh.mat";
    const string ShotDir = @"G:\RestaurantVirtualTraining_Art\Analysis\ChickenBrothPreparation_Adjusted";

    public static string All()
    {
        AssetDatabase.ImportAsset("Assets/Art/Shaders/Kitchen/URP_Lit_ObjectSpaceMeshHoles.shader", ImportAssetOptions.ForceUpdate);
        var shader = Shader.Find("Restaurant/URP Lit ObjectSpace Mesh Holes");
        if (shader == null) return "{\"error\":\"shader not found\"}";

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        mat.shader = shader;
        mat.SetColor("_BaseColor", new Color(0.76f, 0.78f, 0.80f, 1f));
        mat.SetFloat("_Metallic", 0.88f);
        mat.SetFloat("_Smoothness", 0.5f);
        mat.SetFloat("_HoleScale", 55f);
        mat.SetFloat("_HoleRadius", 0.30f);
        mat.SetFloat("_Cutoff", 0.5f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var board = GameObject.Find("WorkflowSteps_Blockout");
        if (board != null) board.SetActive(false);

        var machine = GameObject.Find("ChickenBrothMachine");
        var basket = machine.GetComponentsInChildren<Transform>(true)
            .First(t => t.name == "AromaticsBasket_Mesh");
        var chain = machine.GetComponentsInChildren<Transform>(true)
            .First(t => t.name == "ChainAssembly");
        var vol = GameObject.Find("ChickenBrothVolume_Blockout");

        var bc = basket.GetComponent<Renderer>().bounds.center;
        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(bc, Quaternion.Euler(48f, 35f, 0f), 0.42f);
            view.Repaint();
        }

        Capture("37_MeshHoles.png", bc + new Vector3(0.2f, 0.35f, -0.28f), bc, 42f);
        Capture("38_ChainBridge.png",
            chain.GetComponent<Renderer>().bounds.center + new Vector3(0.12f, 0.08f, -0.18f),
            chain.GetComponent<Renderer>().bounds.center, 30f);
        Capture("39_BrothFillCheck.png",
            vol.GetComponent<Renderer>().bounds.center + new Vector3(-0.1f, 0.55f, -0.7f),
            vol.GetComponent<Renderer>().bounds.center, 38f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (board != null) board.SetActive(true);

        return "{\"shader\":\"" + shader.name + "\",\"holeScale\":55,\"saved\":true}";
    }

    static void Capture(string file, Vector3 pos, Vector3 look, float fov)
    {
        Directory.CreateDirectory(ShotDir);
        var camGo = new GameObject("_TEMP_VerifyCam");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = 0.02f; cam.farClipPlane = 40f; cam.fieldOfView = fov;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.14f, 0.16f);
        cam.transform.position = pos; cam.transform.LookAt(look);
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, file), tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        UnityEngine.Object.DestroyImmediate(camGo);
    }
}
