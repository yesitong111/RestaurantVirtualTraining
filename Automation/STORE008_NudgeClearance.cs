// Nudge STORE-008 props that sit too close to training stations / player aisle.
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

Physics.SyncTransforms();
var sb = new StringBuilder();
sb.AppendLine("STORE008_NUDGE");

GameObject FindNamed(string name)
{
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        if (t.name == name) return t.gameObject;
    return null;
}

void Move(string name, Vector3 worldPos, Vector3? euler = null)
{
    var go = FindNamed(name);
    if (go == null) { sb.AppendLine("MISS " + name); return; }
    Undo.RecordObject(go.transform, "STORE-008 nudge " + name);
    go.transform.position = worldPos;
    if (euler.HasValue) go.transform.rotation = Quaternion.Euler(euler.Value);
    sb.AppendLine($"MOVE {name} -> {worldPos}");
}

// Keep aisle on x≈0 clear: induction island further left/back
Move("BOH_S2_InductionCabinet", new Vector3(-2.15f, 0f, 0.85f), new Vector3(0, 90, 0));
Move("BOH_S2_DualHob", new Vector3(-2.15f, 0.92f, 0.85f), new Vector3(0, 90, 0));
Move("BOH_S2_Saucepan", new Vector3(-1.95f, 0.95f, 0.65f));
Move("BOH_Prop_StockPot", new Vector3(-2.15f, 0.95f, 1.05f));

// Boil vat visual — shift left of serving, not into NoodleBoiler
Move("BOH_S1_BoilVat_Visual", new Vector3(-0.85f, 0.82f, 0.35f));

// Prep / crates — further +X away from SharedToppings
Move("BOH_S3_PrepTable", new Vector3(4.15f, 0f, -0.35f), new Vector3(0, -90, 0));
Move("BOH_S3_CrateRed", new Vector3(3.75f, 0f, -1.15f));
Move("BOH_S3_CrateBlue", new Vector3(4.15f, 0f, -1.15f));

// Sink further into back-left corner
Move("BOH_S4_Sink", new Vector3(-2.25f, 0f, 1.35f), new Vector3(0, 180, 0));

// Shelf stay back-right but inside floor (max x≈4.9)
Move("BOH_I_Shelf", new Vector3(4.35f, 0f, 1.35f), new Vector3(0, 180, 0));
Move("BOH_I_CrateBlue2", new Vector3(3.65f, 0f, 1.25f), new Vector3(0, 15, 0));

// Dining: pull aisle-side stools slightly further from stations (more -z)
for (int i = 1; i <= 5; i++)
{
    var stool = FindNamed($"FOH_Stool_{i}A");
    if (stool != null)
    {
        var p = stool.transform.position;
        p.z = -1.95f; // was -1.80; widen aisle
        Undo.RecordObject(stool.transform, "nudge stool");
        stool.transform.position = p;
        sb.AppendLine($"MOVE FOH_Stool_{i}A z={p.z}");
    }
}

Physics.SyncTransforms();
EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
sb.AppendLine("STORE008_NUDGE_OK");
return sb.ToString();
