using System.Text;
using UnityEngine;

var sb = new StringBuilder();
var root = GameObject.Find("StoreRestore_Root");
if (root == null) return "NO_ROOT";
foreach (var c in root.GetComponentsInChildren<Collider>(true))
{
    if (!c.enabled) continue;
    var top = c.transform;
    while (top.parent != null &&
           top.parent.name != "Z_FOH_Dining" &&
           top.parent.name != "Z_BOH_Equip" &&
           top.parent.name != "Z_Lighting" &&
           top.parent.name != "StoreRestore_Root")
        top = top.parent;
    sb.AppendLine($"{top.name} size={c.bounds.size} center={c.bounds.center}");
}
return sb.ToString();
