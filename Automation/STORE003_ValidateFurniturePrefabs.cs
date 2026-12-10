using System.Text;
using UnityEditor;
using UnityEngine;

var paths = new[] {
  "Assets/Art/Models/Store/Furniture/StoreTable_SquarePedestal.prefab",
  "Assets/Art/Models/Store/Furniture/StoreStool_WoodCushion.prefab",
  "Assets/Art/Models/Store/Furniture/StoreBanquette_WoodModule.prefab"
};
var sb = new StringBuilder();
foreach (var p in paths)
{
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
    if (prefab == null) throw new System.Exception("missing " + p);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    var rends = go.GetComponentsInChildren<Renderer>(true);
    var col = go.GetComponent<BoxCollider>();
    Bounds b = rends[0].bounds;
    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
    sb.AppendLine(go.name + " size=" + b.size + " collider=" + (col != null) + " rends=" + rends.Length);
    Object.DestroyImmediate(go);
}
string msg = sb.ToString();
Debug.Log(msg);
return msg;
