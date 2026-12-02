using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBrothMachine_CloseupTank
{
    public static string Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tests/ChickenBrothMachine_Import_Test.unity", OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        Transform FindDeep(Transform t, string token)
        {
            if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindDeep(t.GetChild(i), token);
                if (f != null) return f;
            }
            return null;
        }

        var basket = FindDeep(machine.transform, "AromaticsBasket_Mesh");
        var tray = FindDeep(machine.transform, "part_10");
        var look = basket != null ? basket.position : new Vector3(0, 0.6f, 0.1f);

        var cam = GameObject.Find("CloseupCamera");
        cam.transform.position = look + new Vector3(0.25f, 0.55f, 0.35f);
        cam.transform.LookAt(look);

        var sv = SceneView.lastActiveSceneView;
        if (sv != null)
        {
            sv.pivot = look;
            sv.size = 0.45f;
            sv.rotation = Quaternion.Euler(55f, -35f, 0f);
            sv.Repaint();
        }

        // UV / material detail for basket & tray
        var basketMf = basket != null ? basket.GetComponent<MeshFilter>() : null;
        var trayMf = tray != null ? tray.GetComponent<MeshFilter>() : null;
        var basketR = basket != null ? basket.GetComponent<Renderer>() : null;
        var trayR = tray != null ? tray.GetComponent<Renderer>() : null;

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();

        return "{"
            + "\"basketWorld\":[" + string.Join(",", V3(basket.position)) + "],"
            + "\"basketHasUV\":" + (basketMf != null && basketMf.sharedMesh.uv.Length > 0).ToString().ToLower() + ","
            + "\"basketMats\":[" + string.Join(",", basketR.sharedMaterials.Select(m => "\"" + m.name + "\"")) + "],"
            + "\"trayHasUV\":" + (trayMf != null && trayMf.sharedMesh.uv.Length > 0).ToString().ToLower() + ","
            + "\"trayMats\":[" + string.Join(",", trayR.sharedMaterials.Select(m => "\"" + m.name + "\"")) + "],"
            + "\"traySubMeshes\":" + (trayMf != null ? trayMf.sharedMesh.subMeshCount : 0)
            + "}";
    }

    static float[] V3(Vector3 v) => new[] {
        (float)Math.Round(v.x, 5), (float)Math.Round(v.y, 5), (float)Math.Round(v.z, 5)
    };
}
