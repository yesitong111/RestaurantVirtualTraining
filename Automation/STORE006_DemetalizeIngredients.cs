// STORE-006: demetalize greens/tomato/wood ear/meat materials (organic look).
// Wood ear must remain thin curled sheets — not mushroom topology.
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

var report = new StringBuilder();
report.AppendLine("STORE006_DEMETAL");

void Demetal(Material m, float metallic, float smoothness, bool clearMetalMap)
{
    if (m == null) return;
    Undo.RecordObject(m, "STORE-006 demetalize " + m.name);
    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
    if (clearMetalMap && m.HasProperty("_MetallicGlossMap"))
    {
        m.SetTexture("_MetallicGlossMap", null);
        m.DisableKeyword("_METALLICSPECGLOSSMAP");
        // Keep smoothness from scalar, not map.
        if (m.HasProperty("_SmoothnessTextureChannel"))
            m.SetFloat("_SmoothnessTextureChannel", 0f);
    }
    EditorUtility.SetDirty(m);
    report.AppendLine($"FIXED {AssetDatabase.GetAssetPath(m)} met={metallic:F2} sm={smoothness:F2} clearMap={clearMetalMap}");
}

// Remaster assets that were imported with Metallic=1 / Smoothness=1
var greensRemaster = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Food/Ingredients_Remaster/M_Greens_BokChoy_Mint.mat");
var tomatoRemaster = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Food/Ingredients_Remaster/M_TomatoWhole_Grab3D.mat");
Demetal(greensRemaster, 0f, 0.28f, clearMetalMap: true);
Demetal(tomatoRemaster, 0f, 0.35f, clearMetalMap: true);

// Older / BrothPrep / embedded mats — ensure metallic 0 and organic smoothness
string[] ensurePaths = {
    "Assets/Art/Materials/Kitchen/BrothPrep/M_Topping_Greens.mat",
    "Assets/Art/Materials/Kitchen/BrothPrep/M_Topping_Tomato.mat",
    "Assets/Art/Materials/Kitchen/BrothPrep/M_Topping_WoodEar.mat",
    "Assets/Art/Materials/Kitchen/BrothPrep/M_Meat_Beef.mat",
    "Assets/Art/Materials/Kitchen/BrothPrep/M_Meat_Pork.mat",
    "Assets/Art/Materials/Kitchen/BrothPrep/M_Meat_Chicken.mat",
};
foreach (var p in ensurePaths)
{
    var m = AssetDatabase.LoadAssetAtPath<Material>(p);
    if (m == null) { report.AppendLine("MISSING " + p); continue; }
    float met = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
    float sm = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.3f;
    float targetSm = sm;
    if (p.Contains("WoodEar")) targetSm = Mathf.Min(sm, 0.22f);
    else if (p.Contains("Meat")) targetSm = Mathf.Min(sm, 0.28f);
    else if (p.Contains("Tomato")) targetSm = Mathf.Min(sm, 0.32f);
    else targetSm = Mathf.Min(sm, 0.28f);
    if (met > 0.001f || Mathf.Abs(sm - targetSm) > 0.001f)
        Demetal(m, 0f, targetSm, clearMetalMap: false);
    else
        report.AppendLine($"OK {p} met={met:F2} sm={sm:F2}");
}

// Prefab-embedded materials (Mat_*) — demetal / soften if needed
string[] prefabs = {
    "Assets/Art/Models/Food/Ingredients/Greens_BokChoy_Mint.prefab",
    "Assets/Art/Models/Food/Ingredients/TomatoWhole_Grab3D.prefab",
    "Assets/Art/Models/Food/Ingredients/Greens.prefab",
    "Assets/Art/Models/Food/Ingredients/TomatoWhole.prefab",
    "Assets/Art/Models/Food/Ingredients/TomatoDiced.prefab",
    "Assets/Art/Models/Food/Ingredients/WoodEar.prefab",
    "Assets/Art/Models/Food/Ingredients/MeatSlice_Beef.prefab",
    "Assets/Art/Models/Food/Ingredients/MeatSlice_Pork.prefab",
    "Assets/Art/Models/Food/Ingredients/MeatSlice_Chicken.prefab",
};

bool woodEarOk = false;
bool mushroomNameHit = false;
var seenMats = new HashSet<int>();

foreach (var prefabPath in prefabs)
{
    var go = PrefabUtility.LoadPrefabContents(prefabPath);
    bool dirty = false;
    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
    {
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            var m = mats[i];
            if (m == null) continue;
            if (!seenMats.Add(m.GetInstanceID())) continue;
            string n = m.name.ToLowerInvariant();
            if (n.Contains("mushroom") || n.Contains("shiitake") || n.Contains("fungus") && !n.Contains("wood"))
                mushroomNameHit = true;

            float met = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float sm = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.3f;
            bool isMeat = n.Contains("meat");
            bool isTomato = n.Contains("tomato");
            bool isGreens = n.Contains("green") || n.Contains("lettuce") || n.Contains("bok");
            bool isWoodEar = n.Contains("wood") || n.Contains("ear");
            float targetSm = sm;
            if (isWoodEar) targetSm = Mathf.Clamp(Mathf.Min(sm, 0.22f), 0.12f, 0.28f);
            else if (isMeat) targetSm = Mathf.Clamp(Mathf.Min(sm, 0.28f), 0.15f, 0.35f);
            else if (isTomato) targetSm = Mathf.Clamp(Mathf.Min(sm, 0.38f), 0.2f, 0.4f);
            else if (isGreens) targetSm = Mathf.Clamp(Mathf.Min(sm, 0.28f), 0.15f, 0.35f);

            bool hasMetalMap = m.HasProperty("_MetallicGlossMap") && m.GetTexture("_MetallicGlossMap") != null;
            bool need = met > 0.001f || sm > targetSm + 0.001f || (hasMetalMap && (isGreens || isTomato || isWoodEar || isMeat));
            if (need)
            {
                Undo.RecordObject(m, "STORE-006 demetalize embedded " + m.name);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", targetSm);
                if (hasMetalMap && (isGreens || isTomato))
                {
                    m.SetTexture("_MetallicGlossMap", null);
                    m.DisableKeyword("_METALLICSPECGLOSSMAP");
                }
                EditorUtility.SetDirty(m);
                dirty = true;
                report.AppendLine($"PREFAB_MAT {prefabPath}::{m.name} met->0 sm->{targetSm:F2}");
            }
            else
            {
                report.AppendLine($"PREFAB_OK {prefabPath}::{m.name} met={met:F2} sm={sm:F2}");
            }
        }
    }

    if (prefabPath.Contains("WoodEar"))
    {
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = mf.sharedMesh;
            string meshName = mesh != null ? mesh.name : "null";
            int verts = mesh != null ? mesh.vertexCount : 0;
            bool nameBad = meshName.ToLowerInvariant().Contains("mushroom")
                           || meshName.ToLowerInvariant().Contains("shiitake");
            woodEarOk = !nameBad && verts > 100 && meshName.ToLowerInvariant().Contains("wood");
            report.AppendLine($"WOODEAR mesh={meshName} verts={verts} ok={woodEarOk}");
        }
        // Soft confirmation: bounds should be relatively flat (sheet-like), not a tall cap
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float flatness = b.size.y / Mathf.Max(1e-4f, Mathf.Max(b.size.x, b.size.z));
            report.AppendLine($"WOODEAR bounds={b.size} flatnessY={flatness:F2} (sheet-like if <~0.6)");
            if (flatness > 0.85f) woodEarOk = false;
        }
    }

    if (dirty)
        PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
    PrefabUtility.UnloadPrefabContents(go);
}

AssetDatabase.SaveAssets();

if (mushroomNameHit)
    report.AppendLine("WARN mushroom-named material detected");
report.AppendLine(woodEarOk ? "WOODEAR_PASS thin-sheet (not mushroom)" : "WOODEAR_FAIL check topology");
report.AppendLine("STORE006_DEMETAL_OK");
string msg = report.ToString();
Debug.Log(msg);
return msg;
