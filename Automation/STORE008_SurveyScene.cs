using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

var sb = new StringBuilder();
var scene = SceneManager.GetActiveScene();
sb.AppendLine("SCENE=" + scene.path);
sb.AppendLine("ROOTS=" + scene.rootCount);

foreach (var root in scene.GetRootGameObjects())
{
    sb.AppendLine($"ROOT {root.name} pos={root.transform.position} active={root.activeInHierarchy}");
}

// Key training / env objects
string[] keys = {
    "Player","FPSController","FirstPerson","Character","NoodleBoiler","BrothPot",
    "Workstation","RiceNoodle","ChickenBroth","Floor","Wall","Ceiling","Grey","Kitchen",
    "Station","Counter","Cutting","SharedTopping","MeatChoice","Seasoning","Integration"
};
foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    string n = t.name;
    if (keys.Any(k => n.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0) && t.parent == null ||
        keys.Any(k => n.Equals(k, System.StringComparison.OrdinalIgnoreCase)))
    {
        // skip noise - handled below
    }
}

var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
Bounds world = new Bounds(Vector3.zero, Vector3.zero);
bool init = false;
foreach (var r in rends)
{
    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
    if (!init) { world = r.bounds; init = true; }
    else world.Encapsulate(r.bounds);
}
sb.AppendLine($"WORLD_BOUNDS center={world.center} size={world.size} min={world.min} max={world.max}");

// Floors / walkable-ish planes
foreach (var col in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    if (!col.enabled) continue;
    var b = col.bounds;
    if (b.size.y < 0.35f && b.size.x > 2f && b.size.z > 2f)
        sb.AppendLine($"FLOORISH {GetPath(col.transform)} y={b.min.y:F2} size={b.size} center={b.center}");
}

// Training stations
foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    var tn = mb.GetType().Name;
    if (tn.Contains("Noodle") || tn.Contains("Broth") || tn.Contains("Workstation") ||
        tn.Contains("Tomato") || tn.Contains("Station") || tn.Contains("Player") ||
        tn.Contains("Controller") && (tn.Contains("First") || tn.Contains("Character") || tn.Contains("FPS")))
    {
        var p = mb.transform.position;
        sb.AppendLine($"SCRIPT {tn} on={GetPath(mb.transform)} pos=({p.x:F2},{p.y:F2},{p.z:F2})");
    }
}

// Existing store assets?
foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    if (t.name.StartsWith("Store") || t.name.Contains("StoreTable") || t.name.Contains("StoreInduction"))
        sb.AppendLine($"EXISTING_STORE {GetPath(t)} pos={t.position}");
}

string GetPath(Transform t)
{
    var s = t.name;
    while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
    return s;
}

return sb.ToString();
