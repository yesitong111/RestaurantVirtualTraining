using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Read-only measurement of ChickenBrothMachine tank interior + kitchen neighbors.
/// Does not modify the ChickenBrothMachine prefab asset.
/// </summary>
public static class ChickenBroth_PrepBlockout_Measure
{
    const string PrefabPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab";
    const string ScenePath = "Assets/Scenes/Prototype/ChickenBrothPreparationPrototype.unity";

    public static string InspectPrefabAndKitchen()
    {
        AssetDatabase.Refresh();
        var sb = new StringBuilder();

        // Prefab contents (temporary, unloaded)
        var prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            sb.AppendLine("=== PREFAB HIERARCHY (CookingTank subtree) ===");
            var tank = FindDeep(prefabRoot.transform, "CookingTank");
            if (tank != null) Dump(tank, 0, 3, sb);
            else sb.AppendLine("CookingTank NOT FOUND");

            sb.AppendLine("=== ANCHORS (prefab local from root) ===");
            foreach (var name in new[]
            {
                "BasketRestAnchor","BasketLiftTarget","WaterSurfaceAnchor","WaterFlowTarget",
                "WaterOutletAnchor","LidPivot_Anchor","Faucet_RotationPivot","AromaticsBasket_Root",
                "AromaticsBasket_Mesh","PerforatedTray","DetachableHook"
            })
            {
                var t = FindDeep(prefabRoot.transform, name);
                if (t == null) { sb.AppendLine(name + ": MISSING"); continue; }
                var local = prefabRoot.transform.InverseTransformPoint(t.position);
                sb.AppendLine($"{name}: world={F3(t.position)} localFromRoot={F3(local)} path={PathOf(t, prefabRoot.transform)}");
            }

            sb.AppendLine("=== COOKING TANK RENDERERS ===");
            if (tank != null)
            {
                foreach (var r in tank.GetComponentsInChildren<Renderer>(true))
                {
                    var b = r.bounds;
                    sb.AppendLine($"{r.name}: size={F3(b.size)} center={F3(b.center)} min={F3(b.min)} max={F3(b.max)}");
                }
            }

            sb.AppendLine("=== BASKET BOUNDS ===");
            var basket = FindDeep(prefabRoot.transform, "AromaticsBasket_Root");
            if (basket != null)
            {
                var rb = BoundsOf(basket.gameObject);
                sb.AppendLine($"AromaticsBasket_Root: size={F3(rb.size)} center={F3(rb.center)} min={F3(rb.min)} max={F3(rb.max)}");
            }

            sb.AppendLine("=== FULL MACHINE BOUNDS ===");
            var mb = BoundsOf(prefabRoot);
            sb.AppendLine($"Machine: size={F3(mb.size)} center={F3(mb.center)} min={F3(mb.min)} max={F3(mb.max)}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        // Kitchen scene neighbors
        if (System.IO.File.Exists(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", ScenePath))))
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            sb.AppendLine("=== KITCHEN ROOT OBJECTS ===");
            foreach (var go in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (go.parent != null) continue;
                sb.AppendLine($"ROOT: {go.name} pos={F3(go.position)}");
            }

            // Try find broth station / labels
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("broth") || n.Contains("汤") || n.Contains("workstation") || n.Contains("noodleboiler")
                    || n.Contains("serving") || n.Contains("wall") || n.Contains("player"))
                {
                    var rs = t.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0 && t.childCount == 0) continue;
                    Bounds? b = null;
                    foreach (var r in rs)
                    {
                        if (b == null) b = r.bounds; else { var bb = b.Value; bb.Encapsulate(r.bounds); b = bb; }
                    }
                    if (b != null && (t.parent == null || n.Contains("broth") || n.Contains("workstation") || n.Contains("noodleboiler") || n.Contains("serving")))
                        sb.AppendLine($"OBJ {t.name}: pos={F3(t.position)} boundsSize={(b.HasValue ? F3(b.Value.size) : "?")} boundsMin={(b.HasValue ? F3(b.Value.min) : "?")} boundsMax={(b.HasValue ? F3(b.Value.max) : "?")}");
                }
            }
        }

        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "AgentScripts/ChickenBroth_Prep_Measure.txt"));
        System.IO.File.WriteAllText(path, sb.ToString());
        return path + "\n" + sb.ToString();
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

    static void Dump(Transform t, int depth, int max, StringBuilder sb)
    {
        if (depth > max) return;
        sb.AppendLine(new string(' ', depth * 2) + t.name);
        for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), depth + 1, max, sb);
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static string PathOf(Transform t, Transform root)
    {
        var stack = new Stack<string>();
        var c = t;
        while (c != null && c != root) { stack.Push(c.name); c = c.parent; }
        stack.Push(root.name);
        return string.Join("/", stack);
    }

    static string F3(Vector3 v) =>
        $"({v.x:F4},{v.y:F4},{v.z:F4})";
}
