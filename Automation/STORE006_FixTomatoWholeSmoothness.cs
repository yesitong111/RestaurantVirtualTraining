using UnityEditor;
using UnityEngine;

var go = PrefabUtility.LoadPrefabContents("Assets/Art/Models/Food/Ingredients/TomatoWhole.prefab");
var lines = new System.Collections.Generic.List<string>();
foreach (var r in go.GetComponentsInChildren<Renderer>(true))
{
    foreach (var m in r.sharedMaterials)
    {
        if (m == null) continue;
        Undo.RecordObject(m, "STORE-006 tomato whole soft");
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(m);
        lines.Add($"{m.name} met=0 sm=0.35 path={AssetDatabase.GetAssetPath(m)}");
    }
}
PrefabUtility.SaveAsPrefabAsset(go, "Assets/Art/Models/Food/Ingredients/TomatoWhole.prefab");
PrefabUtility.UnloadPrefabContents(go);
AssetDatabase.SaveAssets();
return "STORE006_TOMATO_WHOLE_OK\n" + string.Join("\n", lines);
