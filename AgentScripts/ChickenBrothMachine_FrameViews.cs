using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChickenBrothMachine_FrameViews
{
    const string ScenePath = "Assets/Scenes/Tests/ChickenBrothMachine_Import_Test.unity";

    public static string Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var machine = GameObject.Find("ChickenBrothMachine");
        if (machine == null) return "{\"error\":\"no machine\"}";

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

        var outlet = FindDeep(machine.transform, "WaterOutletAnchor");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var panel = FindDeep(machine.transform, "ControlPanel");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");

        // Operator-side look: from +Z looking at tank/faucet area
        var cam = GameObject.Find("CloseupCamera");
        if (cam == null)
        {
            cam = new GameObject("CloseupCamera");
            cam.AddComponent<Camera>();
            cam.tag = "MainCamera";
        }
        var look = surface != null ? surface.position : new Vector3(0f, 0.6f, 0f);
        cam.transform.position = look + new Vector3(0.55f, 0.45f, 0.85f);
        cam.transform.LookAt(look + new Vector3(0f, 0.05f, 0f));

        // Frame Scene View similarly
        var sv = SceneView.lastActiveSceneView;
        if (sv != null)
        {
            sv.pivot = look;
            sv.rotation = Quaternion.LookRotation((look - (look + new Vector3(0.7f, 0.55f, 0.9f))).normalized, Vector3.up);
            sv.size = 0.85f;
            sv.Repaint();
        }

        // Orientation sanity checklist
        var rs = machine.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);

        var faucetMesh = FindDeep(machine.transform, "part_0");
        var lidMesh = FindDeep(machine.transform, "part_21");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return Json(new Dictionary<string, object>
        {
            ["cameraPos"] = V3(cam.transform.position),
            ["lookAt"] = V3(look),
            ["feetOnGround"] = Math.Abs(b.min.y) < 0.01f,
            ["upright"] = b.size.y > b.size.x && b.size.y > b.size.z,
            ["outlet"] = outlet != null ? V3(outlet.position) : null,
            ["surface"] = surface != null ? V3(surface.position) : null,
            ["panel"] = panel != null ? V3(panel.position) : null,
            ["basket"] = basket != null ? V3(basket.position) : null,
            ["faucetMesh"] = faucetMesh != null,
            ["lidMesh"] = lidMesh != null,
            ["bounds"] = V3(b.size),
        });
    }

    static float[] V3(Vector3 v) => new[] {
        (float)Math.Round(v.x, 5), (float)Math.Round(v.y, 5), (float)Math.Round(v.z, 5)
    };

    static string Json(object obj)
    {
        if (obj == null) return "null";
        if (obj is string s) return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        if (obj is bool b) return b ? "true" : "false";
        if (obj is int or long or float or double)
            return Convert.ToString(obj, System.Globalization.CultureInfo.InvariantCulture);
        if (obj is float[] fa)
            return "[" + string.Join(",", fa.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";
        if (obj is IDictionary<string, object> dict)
            return "{" + string.Join(",", dict.Select(kv => "\"" + kv.Key + "\":" + Json(kv.Value))) + "}";
        return "\"" + obj + "\"";
    }
}
