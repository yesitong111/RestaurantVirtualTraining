using System.Linq;
using System.Text;
using UnityEngine;

Physics.SyncTransforms();
var sb = new StringBuilder();
var storeRoot = GameObject.Find("StoreRestore_Root");
if (storeRoot == null) return "NO_STORE_ROOT";

string[] stations = {
    "NoodleBoiler_AxisCorrected_TEST",
    "BrothPot_Station",
    "SharedToppingsStation",
    "RiceNoodle_Workstation",
    "ServingCounter",
    "ChickenBrothMachine",
    "MeatChoices",
    "SeasoningPacks",
    "BrothLadle_Station"
};

Bounds StationBounds(GameObject go)
{
    var cols = go.GetComponentsInChildren<Collider>(true).Where(c => c.enabled && !c.isTrigger).ToArray();
    if (cols.Length == 0)
    {
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.2f);
        var b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b;
    }
    var bb = cols[0].bounds;
    for (int i = 1; i < cols.Length; i++) bb.Encapsulate(cols[i].bounds);
    return bb;
}

int hard = 0;
foreach (var sn in stations)
{
    var st = GameObject.Find(sn);
    if (st == null) { sb.AppendLine("MISS " + sn); continue; }
    var sbounds = StationBounds(st);
    foreach (var sc in storeRoot.GetComponentsInChildren<Collider>(true))
    {
        if (!sc.enabled || sc.isTrigger) continue;
        // skip ceiling lamps
        if (sc.transform.root != storeRoot.transform && !sc.transform.IsChildOf(storeRoot.transform)) continue;
        if (sc.name.StartsWith("Lamp_") || sc.transform.parent && sc.transform.parent.name.Contains("Lighting")) continue;
        // climb to StoreRestore named object
        var named = sc.transform;
        while (named.parent != null && named.parent != storeRoot.transform && named.parent.parent != storeRoot.transform)
            named = named.parent;
        // true intersection of bounds with margin
        var a = sbounds;
        var b = sc.bounds;
        a.Expand(-0.05f); // shrink station slightly
        if (a.Intersects(b))
        {
            hard++;
            float gap = Vector3.Distance(a.center, b.center);
            sb.AppendLine($"INTERSECT {sn} vs {GetPath(sc.transform)} gapCenter={gap:F2} st={a.center} store={b.center} storeSize={b.size}");
        }
    }
}

// Player walk path samples: from spawn toward stations along z=-0.95 to z=-0.2 at x=0
var player = GameObject.Find("Player");
var cc = player ? player.GetComponent<CharacterController>() : null;
float radius = cc ? cc.radius : 0.3f;
sb.AppendLine($"PLAYER_RADIUS={radius:F2} spawn={(player ? player.transform.position.ToString() : "null")}");

int blocked = 0;
for (float z = -0.95f; z <= -0.15f; z += 0.1f)
{
    var p = new Vector3(0f, 0.9f, z);
    bool hit = false;
    foreach (var sc in storeRoot.GetComponentsInChildren<Collider>(true))
    {
        if (!sc.enabled || sc.isTrigger) continue;
        if (sc.bounds.SqrDistance(p) < radius * radius)
        {
            hit = true;
            sb.AppendLine($"PATH_BLOCK sample={p} by {GetPath(sc.transform)}");
            break;
        }
    }
    if (hit) blocked++;
}
sb.AppendLine($"PATH_BLOCK_SAMPLES={blocked}");
sb.AppendLine($"HARD_INTERSECT={hard}");
sb.AppendLine(hard == 0 && blocked == 0 ? "CLEARANCE_OK" : "CLEARANCE_NEEDS_FIX");

string GetPath(Transform t)
{
    var s = t.name;
    while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
    return s;
}
return sb.ToString();
