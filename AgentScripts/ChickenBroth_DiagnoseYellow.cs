using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChickenBroth_DiagnoseYellow
{
    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/Prototype/ChickenBrothPreparation_AdjustedPrototype.unity",
            OpenSceneMode.Single);

        var machine = GameObject.Find("ChickenBrothMachine");
        var mb = BoundsOf(machine);
        var lines = new List<string>();
        lines.Add($"machine bounds min={mb.min} max={mb.max}");

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            var mat = r.sharedMaterial;
            if (mat == null) continue;
            Color c = Color.black;
            if (mat.HasProperty("_BaseColor")) c = mat.GetColor("_BaseColor");
            else if (mat.HasProperty("_Color")) c = mat.color;
            // yellowish?
            bool yellow = c.r > 0.7f && c.g > 0.55f && c.b < 0.55f;
            bool nameHit = r.name.Contains("Broth") || r.name.Contains("Fat") || r.name.Contains("Volume") || r.name.Contains("Surface");
            if (!yellow && !nameHit) continue;
            var b = r.bounds;
            bool outside =
                b.min.x < mb.min.x - 0.01f || b.max.x > mb.max.x + 0.01f ||
                b.min.z < mb.min.z - 0.01f || b.max.z > mb.max.z + 0.01f;
            // specifically front punch: extends near front face
            bool nearFront = b.min.z < mb.min.z + 0.18f;
            lines.Add(
                $"{r.name} path={PathOf(r.transform)} mat={mat.name} color={c} " +
                $"bounds={b.min}->{b.max} size={b.size} outsideShell={outside} nearFront={nearFront} " +
                $"lossyScale={r.transform.lossyScale} rot={r.transform.rotation.eulerAngles}");
        }

        lines.Add("--- TMP ---");
        foreach (var tmp in Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include))
        {
            lines.Add(
                $"{tmp.name} text='{tmp.text}' pos={tmp.transform.position} euler={tmp.transform.eulerAngles} " +
                $"scale={tmp.transform.lossyScale} forward={tmp.transform.forward}");
        }

        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(
            Application.dataPath, "..", "AgentScripts/ChickenBroth_YellowDiag.txt"));
        System.IO.File.WriteAllText(path, string.Join("\n", lines));
        return path + "\n" + string.Join("\n", lines);
    }

    static string PathOf(Transform t)
    {
        var s = new Stack<string>();
        while (t != null) { s.Push(t.name); t = t.parent; }
        return string.Join("/", s);
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
