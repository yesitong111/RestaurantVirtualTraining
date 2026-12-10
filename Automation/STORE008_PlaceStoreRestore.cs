// STORE-008: place store furniture / env materials / kitchen equip into integration scene.
// Keeps existing training stations intact; adds StoreRestore_* under a dedicated root.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

const string ScenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
const string ShotDir = "ProjectManagement/Reports/Store008_Screenshots";
var report = new StringBuilder();
report.AppendLine("STORE008_PLACE");

if (SceneManager.GetActiveScene().path != ScenePath)
{
    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
}

// Remove previous STORE-008 root if re-running
var old = GameObject.Find("StoreRestore_Root");
if (old != null) Object.DestroyImmediate(old);

var root = new GameObject("StoreRestore_Root");
Undo.RegisterCreatedObjectUndo(root, "STORE-008 root");
var foh = new GameObject("Z_FOH_Dining");
var boh = new GameObject("Z_BOH_Equip");
var lights = new GameObject("Z_Lighting");
foh.transform.SetParent(root.transform, false);
boh.transform.SetParent(root.transform, false);
lights.transform.SetParent(root.transform, false);

GameObject LoadPrefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

Material floorGrey = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Store/Environment/M_Store_Floor_GreyTiles.mat");
Material floorLight = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Store/Environment/M_Store_Floor_LightTiles.mat");
Material wallWhite = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Store/Environment/M_Store_Wall_WhiteTiles.mat");
Material wallWood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Store/Environment/M_Store_Wall_WoodPlank.mat");
Material ceiling = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Store/Environment/M_Store_Ceiling_Interior.mat");
Material metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Store/Environment/M_Store_Metal_Plate.mat");

void AssignMat(string hierarchyPath, Material mat, Vector2? tiling = null)
{
    var go = GameObject.Find(hierarchyPath);
    if (go == null) { report.AppendLine("MISS_ENV " + hierarchyPath); return; }
    var r = go.GetComponent<Renderer>();
    if (r == null) { report.AppendLine("NO_RENDERER " + hierarchyPath); return; }
    Undo.RecordObject(r, "STORE-008 mat " + hierarchyPath);
    r.sharedMaterial = mat;
    if (tiling.HasValue && mat != null)
    {
        // Prefer material tiling via renderer property block for instance-safe scale
        var mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        // URP Lit uses _BaseMap_ST — set via material instance if needed
    }
    EditorUtility.SetDirty(r);
    report.AppendLine($"MAT {hierarchyPath} -> {(mat ? mat.name : "null")}");
}

// Environment materials: BOH grey floor; FOH-ish front strip remains same mesh — use grey for kitchen training box.
// Walls: white tiles (BOH); right wall wood plank (FOH wall-skirt signal); ceiling interior.
AssignMat("KitchenEnvironment/KitchenFloor", floorGrey ?? floorLight);
AssignMat("KitchenEnvironment/KitchenCeiling", ceiling);
AssignMat("KitchenEnvironment/Wall_Back", wallWhite);
AssignMat("KitchenEnvironment/Wall_Left", wallWhite);
AssignMat("KitchenEnvironment/Wall_Right", wallWood ?? wallWhite);
AssignMat("KitchenEnvironment/Wall_Front_Left", wallWood ?? wallWhite);
AssignMat("KitchenEnvironment/Wall_Front_Right", wallWood ?? wallWhite);
AssignMat("KitchenEnvironment/Wall_Front_DoorHeader", wallWhite);
// Baseboards → metal / wood accent
AssignMat("KitchenEnvironment/Baseboard_Back", metal ?? wallWhite);
AssignMat("KitchenEnvironment/Baseboard_Left", metal ?? wallWhite);
AssignMat("KitchenEnvironment/Baseboard_Right", wallWood ?? metal);

GameObject Spawn(string prefabPath, string name, Transform parent, Vector3 pos, Vector3 euler, float scale = 1f)
{
    var prefab = LoadPrefab(prefabPath);
    if (prefab == null)
    {
        report.AppendLine("MISS_PREFAB " + prefabPath);
        return null;
    }
    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    inst.name = name;
    inst.transform.SetParent(parent, false);
    inst.transform.localPosition = pos;
    inst.transform.localRotation = Quaternion.Euler(euler);
    if (Mathf.Abs(scale - 1f) > 1e-4f)
        inst.transform.localScale = Vector3.one * scale;
    Undo.RegisterCreatedObjectUndo(inst, "STORE-008 " + name);
    report.AppendLine($"SPAWN {name} @ {pos} rot={euler}");
    return inst;
}

// Floor: center (1.2,-0.05,-0.70), size ~7.44 x 4.84 → x[-2.5,4.9] z[-3.1,1.7]
// Training cluster ~ x[0,3] z[-0.6,0.2]. Place FOH dining in front (z≈-2.4) keeping aisle ≥1.0 m.

// --- FOH dining (Z-FOH-B) along front / right ---
string tableP = "Assets/Art/Models/Store/Furniture/StoreTable_SquarePedestal.prefab";
string stoolP = "Assets/Art/Models/Store/Furniture/StoreStool_WoodCushion.prefab";
string banqP = "Assets/Art/Models/Store/Furniture/StoreBanquette_WoodModule.prefab";

float zDining = -2.35f;
float[] tableXs = { -1.4f, -0.35f, 0.7f, 1.75f, 2.8f };
for (int i = 0; i < tableXs.Length; i++)
{
    float x = tableXs[i];
    Spawn(tableP, $"FOH_Table_{i + 1}", foh.transform, new Vector3(x, 0f, zDining), Vector3.zero);
    // stools: aisle side (toward +z / stations) and wall side (toward -z)
    Spawn(stoolP, $"FOH_Stool_{i + 1}A", foh.transform, new Vector3(x, 0f, zDining + 0.55f), new Vector3(0, 180, 0));
    Spawn(stoolP, $"FOH_Stool_{i + 1}B", foh.transform, new Vector3(x, 0f, zDining - 0.55f), Vector3.zero);
}

// Banquette modules along Wall_Front (z≈-3.0) — 4 modules
for (int i = 0; i < 4; i++)
{
    float x = -1.2f + i * 0.65f;
    Spawn(banqP, $"FOH_Banquette_{i + 1}", foh.transform, new Vector3(x, 0f, -2.95f), new Vector3(0, 0, 0));
}

// --- BOH equipment (do not replace NoodleBoiler / BrothPot) ---
string dualHob = "Assets/Art/Models/Store/KitchenEquip/StoreInduction_DualHob.prefab";
string rangeCab = "Assets/Art/Models/Store/KitchenEquip/StoreInductionRange_Cabinet.prefab";
string boilVat = "Assets/Art/Models/Store/KitchenEquip/StoreBoilVat_CounterInsert.prefab";
string prep = "Assets/Art/Models/Store/KitchenEquip/StorePrepTable_Stainless.prefab";
string sauce = "Assets/Art/Models/Store/KitchenEquip/StoreSaucepan.prefab";
string stock = "Assets/Art/Models/Store/KitchenEquip/StoreStockPot.prefab";
string sink = "Assets/Art/Models/Store/KitchenEquip/StoreSink_Double.prefab";
string crateR = "Assets/Art/Models/Store/KitchenEquip/StoreCrate_Red.prefab";
string crateB = "Assets/Art/Models/Store/KitchenEquip/StoreCrate_Blue.prefab";
string shelf = "Assets/Art/Models/Store/KitchenEquip/StoreShelf_Steel.prefab";
string lamp = "Assets/Art/Models/Store/Lighting/StoreCeilingLamp_Modern.prefab";

// S2 induction island — left of BrothPot, clear of player aisle (z≈0.55 toward back wall)
var cab = Spawn(rangeCab, "BOH_S2_InductionCabinet", boh.transform, new Vector3(-1.55f, 0f, 0.55f), new Vector3(0, 90, 0));
Spawn(dualHob, "BOH_S2_DualHob", boh.transform, new Vector3(-1.55f, 0.92f, 0.55f), new Vector3(0, 90, 0));
Spawn(sauce, "BOH_S2_Saucepan", boh.transform, new Vector3(-1.35f, 0.95f, 0.35f), Vector3.zero, 0.85f);

// Visual boil-vat prop near serving counter (functional NoodleBoiler stays)
Spawn(boilVat, "BOH_S1_BoilVat_Visual", boh.transform, new Vector3(-0.55f, 0.82f, -0.05f), Vector3.zero, 0.9f);

// Prep table near toppings / tomato (S3/S4 adjacency) — offset toward +z back to avoid blocking
Spawn(prep, "BOH_S3_PrepTable", boh.transform, new Vector3(3.85f, 0f, -0.55f), new Vector3(0, -90, 0));
Spawn(crateR, "BOH_S3_CrateRed", boh.transform, new Vector3(3.55f, 0f, -1.05f), Vector3.zero, 0.7f);
Spawn(crateB, "BOH_S3_CrateBlue", boh.transform, new Vector3(3.95f, 0f, -1.05f), Vector3.zero, 0.7f);

// Sink + stock pot (S4 wash) against back-left
Spawn(sink, "BOH_S4_Sink", boh.transform, new Vector3(-2.05f, 0f, 1.15f), new Vector3(0, 180, 0), 0.85f);
Spawn(stock, "BOH_Prop_StockPot", boh.transform, new Vector3(-1.55f, 0.95f, 0.75f), Vector3.zero, 0.7f);

// Shelf storage (Z-BOH-I) against back wall
Spawn(shelf, "BOH_I_Shelf", boh.transform, new Vector3(4.2f, 0f, 1.25f), new Vector3(0, 180, 0), 0.55f);
Spawn(crateB, "BOH_I_CrateBlue2", boh.transform, new Vector3(3.5f, 0f, 1.15f), new Vector3(0, 15, 0), 0.65f);

// Ceiling lamps along aisle / dining
float[] lampXs = { -1.2f, 0.3f, 1.8f, 3.3f };
foreach (var lx in lampXs)
{
    Spawn(lamp, $"Lamp_FOH_{lx:F1}", lights.transform, new Vector3(lx, 2.85f, -2.1f), Vector3.zero);
}
float[] lampBohXs = { -1.5f, 0.5f, 2.2f, 3.8f };
foreach (var lx in lampBohXs)
{
    Spawn(lamp, $"Lamp_BOH_{lx:F1}", lights.transform, new Vector3(lx, 2.85f, 0.3f), Vector3.zero);
}

EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
report.AppendLine("SCENE_SAVED " + ScenePath);

// Quick clearance checks vs training interactables
var critical = new[]
{
    "NoodleBoiler_AxisCorrected_TEST",
    "BrothPot_Station",
    "SharedToppingsStation",
    "RiceNoodle_Workstation",
    "ServingCounter",
    "Player"
};
foreach (var name in critical)
{
    var go = GameObject.Find(name);
    if (go == null) { report.AppendLine("CRITICAL_MISS " + name); continue; }
    var cols = go.GetComponentsInChildren<Collider>(true);
    Bounds b = default;
    bool init = false;
    foreach (var c in cols)
    {
        if (!c.enabled) continue;
        if (!init) { b = c.bounds; init = true; }
        else b.Encapsulate(c.bounds);
    }
    report.AppendLine($"CRITICAL {name} pos={go.transform.position} bounds={(init ? b.ToString() : "none")}");
}

// Overlap heuristic: StoreRestore colliders vs critical station centers
var storeCols = root.GetComponentsInChildren<Collider>(true);
int overlaps = 0;
foreach (var name in critical)
{
    if (name == "Player") continue;
    var go = GameObject.Find(name);
    if (go == null) continue;
    var center = go.transform.position;
    foreach (var sc in storeCols)
    {
        if (!sc.enabled) continue;
        // ignore if store collider is far
        if ((sc.bounds.center - center).sqrMagnitude > 4f) continue;
        if (sc.bounds.Contains(center) || Vector3.Distance(sc.ClosestPoint(center), center) < 0.15f)
        {
            overlaps++;
            report.AppendLine($"OVERLAP_WARN station={name} vs {sc.name} dist={Vector3.Distance(sc.ClosestPoint(center), center):F3}");
        }
    }
}
report.AppendLine($"OVERLAP_WARN_COUNT={overlaps}");

// Aisle width sample: dining stools at zDining+0.55 vs stations at z≈-0.1
float aisle = (-0.1f) - (zDining + 0.55f);
report.AppendLine($"AISLE_ESTIMATE diningToStations≈{aisle:F2}m (target≥1.0)");

Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", ShotDir));
report.AppendLine("STORE008_PLACE_OK");
string msg = report.ToString();
Debug.Log(msg);
return msg;
