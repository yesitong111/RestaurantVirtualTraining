using System.Text;
using UnityEngine;

Physics.SyncTransforms();
var sb = new StringBuilder();
string[] names = {
    "FOH_Table_1", "FOH_Table_3", "BOH_S2_InductionCabinet",
    "BOH_S3_PrepTable", "BOH_S4_Sink", "StoreRestore_Root", "Player"
};
foreach (var t in names)
{
    GameObject go = null;
    foreach (var x in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
    {
        if (x.name == t) { go = x.gameObject; break; }
    }
    if (go == null) { sb.AppendLine("MISS " + t); continue; }
    var c = go.GetComponent<Collider>();
    string cc = c != null ? c.bounds.center.ToString("F2") : "n/a";
    string parent = go.transform.parent != null ? go.transform.parent.name : "null";
    sb.AppendLine($"{t} pos={go.transform.position} local={go.transform.localPosition} col={cc} parent={parent}");
}
return sb.ToString();
