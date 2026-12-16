// Roslyn script_eval entry — dump protected equipment snapshot JSON
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

var roots = new[] {
  "NoodleBoiler_AxisCorrected_TEST",
  "ServingBowl_Root",
  "ChickenBrothMachine",
  "BrothPot_Station",
  "BrothLadle_Station",
  "SeasoningPacks",
  "SharedToppingsStation",
  "MeatChoices",
  "WorkflowIntegration_Skeleton",
  "ChickenStock_GateSkeleton"
};

GameObject Find(string n)
{
    foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        if (t.name == n) return t.gameObject;
    return null;
}

string PathOf(Transform t)
{
    var p = t.name;
    while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
    return p;
}

string F(float v) => v.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
string V3(Vector3 v) => "[" + F(v.x) + "," + F(v.y) + "," + F(v.z) + "]";

var items = new List<string>();
var unionMin = new Vector3(999, 999, 999);
var unionMax = new Vector3(-999, -999, -999);
bool anyBound = false;

foreach (var name in roots)
{
    var go = Find(name);
    if (go == null)
    {
        items.Add("{\"name\":\"" + name + "\",\"status\":\"MISSING\",\"locked\":true}");
        continue;
    }
    var t = go.transform;
    var rends = go.GetComponentsInChildren<Renderer>(true);
    var cols = go.GetComponentsInChildren<Collider>(true);
    Bounds b = new Bounds(t.position, Vector3.zero);
    bool has = false;
    foreach (var r in rends) { if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
    foreach (var c in cols) { if (!has) { b = c.bounds; has = true; } else b.Encapsulate(c.bounds); }
    if (has)
    {
        if (!anyBound) { unionMin = b.min; unionMax = b.max; anyBound = true; }
        else { unionMin = Vector3.Min(unionMin, b.min); unionMax = Vector3.Max(unionMax, b.max); }
    }
    string prefab = "";
    var nearest = PrefabUtility.GetNearestPrefabInstanceRoot(go);
    if (nearest != null)
    {
        var src = PrefabUtility.GetCorrespondingObjectFromSource(nearest);
        if (src != null) prefab = AssetDatabase.GetAssetPath(src);
    }
    else
    {
        var src = PrefabUtility.GetCorrespondingObjectFromSource(go);
        if (src != null) prefab = AssetDatabase.GetAssetPath(src);
    }
    var mats = string.Join(",", rends.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct().Take(12));
    var meshes = string.Join(",", go.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh != null).Select(m => m.sharedMesh.name).Distinct().Take(12));
    var scripts = string.Join(",", go.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null).Select(c => c.GetType().Name).Distinct().Take(20));
    var colDesc = string.Join(";", cols.Take(8).Select(c => c.GetType().Name + "|en=" + c.enabled + "|trig=" + c.isTrigger));

    var sb = new StringBuilder();
    sb.Append("{");
    sb.Append("\"name\":\"" + name + "\",");
    sb.Append("\"hierarchy\":\"" + PathOf(t).Replace("\\", "/") + "\",");
    sb.Append("\"prefab\":\"" + prefab.Replace("\\", "/") + "\",");
    sb.Append("\"localPosition\":" + V3(t.localPosition) + ",");
    sb.Append("\"localEuler\":" + V3(t.localEulerAngles) + ",");
    sb.Append("\"localScale\":" + V3(t.localScale) + ",");
    sb.Append("\"worldPosition\":" + V3(t.position) + ",");
    sb.Append("\"worldEuler\":" + V3(t.eulerAngles) + ",");
    sb.Append("\"lossyScale\":" + V3(t.lossyScale) + ",");
    sb.Append("\"boundsCenter\":" + (has ? V3(b.center) : "null") + ",");
    sb.Append("\"boundsSize\":" + (has ? V3(b.size) : "null") + ",");
    sb.Append("\"boundsMin\":" + (has ? V3(b.min) : "null") + ",");
    sb.Append("\"boundsMax\":" + (has ? V3(b.max) : "null") + ",");
    sb.Append("\"meshes\":\"" + meshes.Replace("\"", "'") + "\",");
    sb.Append("\"materials\":\"" + mats.Replace("\"", "'") + "\",");
    sb.Append("\"colliders\":\"" + colDesc.Replace("\"", "'") + "\",");
    sb.Append("\"scripts\":\"" + scripts.Replace("\"", "'") + "\",");
    sb.Append("\"locked\":true,");
    sb.Append("\"lockPolicy\":\"no_world_trs_mesh_parent_collider_anchor_fsm_prefab_source\"");
    sb.Append("}");
    items.Add(sb.ToString());
}

var json = new StringBuilder();
json.AppendLine("{");
json.AppendLine("  \"snapshotId\": \"ProtectedEquipment_PreSpatialRemaster_20261214\",");
json.AppendLine("  \"unityVersion\": \"" + Application.unityVersion + "\",");
json.AppendLine("  \"scene\": \"" + SceneManager.GetActiveScene().path.Replace("\\", "/") + "\",");
json.AppendLine("  \"branch\": \"cursor/store-p0-shell-remaster-f844\",");
json.AppendLine("  \"capturedUtc\": \"" + DateTime.UtcNow.ToString("o") + "\",");
json.AppendLine("  \"unionBoundsMin\": " + (anyBound ? V3(unionMin) : "null") + ",");
json.AppendLine("  \"unionBoundsMax\": " + (anyBound ? V3(unionMax) : "null") + ",");
json.AppendLine("  \"unionBoundsSize\": " + (anyBound ? V3(unionMax - unionMin) : "null") + ",");
json.AppendLine("  \"equipment\": [");
for (int i = 0; i < items.Count; i++)
{
    json.Append("    " + items[i] + (i < items.Count - 1 ? "," : ""));
    json.AppendLine();
}
json.AppendLine("  ]");
json.AppendLine("}");

var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectManagement/Git/SceneSnapshots"));
Directory.CreateDirectory(dir);
var path = Path.Combine(dir, "ProtectedEquipment_PreSpatialRemaster_20261214.json");
File.WriteAllText(path, json.ToString(), new UTF8Encoding(false));
return path + "\nunionMin=" + (anyBound ? unionMin.ToString("F3") : "?") + "\nunionMax=" + (anyBound ? unionMax.ToString("F3") : "?") + "\nsize=" + (anyBound ? (unionMax - unionMin).ToString("F3") : "?");
