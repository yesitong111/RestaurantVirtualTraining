using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

var paths = new[]
{
    "Assets/Art/Models/Food/Ingredients/Greens_BokChoy_Mint.prefab",
    "Assets/Art/Models/Food/Ingredients/TomatoWhole_Grab3D.prefab",
    "Assets/Art/Models/Food/Ingredients/Greens.prefab",
    "Assets/Art/Models/Food/Ingredients/TomatoWhole.prefab",
    "Assets/Art/Models/Food/Ingredients/TomatoDiced.prefab",
    "Assets/Art/Models/Food/Ingredients/WoodEar.prefab",
    "Assets/Art/Models/Food/Ingredients/MeatSlice_Beef.prefab",
    "Assets/Art/Models/Food/Ingredients/MeatSlice_Pork.prefab",
    "Assets/Art/Models/Food/Ingredients/MeatSlice_Chicken.prefab"
};
var lines = new List<string>();
foreach (var p in paths)
{
    var go = PrefabUtility.LoadPrefabContents(p);
    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
    {
        foreach (var m in r.sharedMaterials)
        {
            if (m == null)
            {
                lines.Add(p + " | " + r.name + " | NULL");
                continue;
            }
            float met = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : -1f;
            float sm = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : -1f;
            var mmap = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;
            lines.Add($"{p} | {r.name} | mat={m.name} met={met:F2} sm={sm:F2} mmap={(mmap ? mmap.name : "none")}");
        }
    }
    if (p.Contains("WoodEar"))
    {
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            lines.Add($"WoodEar mesh={mf.sharedMesh?.name} verts={mf.sharedMesh?.vertexCount}");
    }
    PrefabUtility.UnloadPrefabContents(go);
}
return string.Join("\n", lines);
