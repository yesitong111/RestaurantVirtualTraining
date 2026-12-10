// STORE-006: extract FBX-embedded organic materials to durable .mat assets and rebind Prefabs.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

string outDir = "Assets/Art/Materials/Food/Ingredients_Organic";
if (!AssetDatabase.IsValidFolder("Assets/Art/Materials/Food"))
    AssetDatabase.CreateFolder("Assets/Art/Materials", "Food");
if (!AssetDatabase.IsValidFolder(outDir))
    AssetDatabase.CreateFolder("Assets/Art/Materials/Food", "Ingredients_Organic");

var map = new Dictionary<string, (string fbx, string matName, float sm)>
{
    ["M_Organic_Greens_LightGreen"] = ("Assets/Art/Models/Food/Ingredients/Greens.fbx", "LightGreen", 0.28f),
    ["M_Organic_TomatoWhole_Colormap"] = ("Assets/Art/Models/Food/Ingredients/TomatoWhole.fbx", "colormap", 0.35f),
    ["M_Organic_TomatoFlesh"] = ("Assets/Art/Models/Food/Ingredients/TomatoDiced.fbx", "Mat_TomatoFlesh", 0.38f),
    ["M_Organic_TomatoSkin"] = ("Assets/Art/Models/Food/Ingredients/TomatoDiced.fbx", "Mat_TomatoSkin", 0.38f),
    ["M_Organic_WoodEar"] = ("Assets/Art/Models/Food/Ingredients/WoodEar.fbx", "Mat_WoodEar", 0.22f),
    ["M_Organic_MeatSlice_Beef"] = ("Assets/Art/Models/Food/Ingredients/MeatSlice_Beef.fbx", "Mat_MeatSlice_Beef", 0.28f),
    ["M_Organic_MeatSlice_Pork"] = ("Assets/Art/Models/Food/Ingredients/MeatSlice_Pork.fbx", "Mat_MeatSlice_Pork", 0.28f),
    ["M_Organic_MeatSlice_Chicken"] = ("Assets/Art/Models/Food/Ingredients/MeatSlice_Chicken.fbx", "Mat_MeatSlice_Chicken", 0.28f),
};

var report = new StringBuilder();
report.AppendLine("STORE006_EXTRACT");

Material FindInFbx(string fbx, string matName)
{
    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
        if (o is Material m && m.name == matName) return m;
    return null;
}

var created = new Dictionary<string, Material>();
foreach (var kv in map)
{
    string matPath = outDir + "/" + kv.Key + ".mat";
    var src = FindInFbx(kv.Value.fbx, kv.Value.matName);
    if (src == null)
    {
        report.AppendLine("MISSING_SRC " + kv.Value.fbx + "::" + kv.Value.matName);
        continue;
    }

    Material dst;
    var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if (existing != null)
    {
        EditorUtility.CopySerialized(src, existing);
        dst = existing;
    }
    else
    {
        dst = new Material(src);
        dst.name = kv.Key;
        AssetDatabase.CreateAsset(dst, matPath);
    }

    if (dst.HasProperty("_Metallic")) dst.SetFloat("_Metallic", 0f);
    if (dst.HasProperty("_Smoothness")) dst.SetFloat("_Smoothness", kv.Value.sm);
    if (dst.HasProperty("_MetallicGlossMap") && dst.GetTexture("_MetallicGlossMap") != null)
    {
        dst.SetTexture("_MetallicGlossMap", null);
        dst.DisableKeyword("_METALLICSPECGLOSSMAP");
    }
    EditorUtility.SetDirty(dst);
    created[kv.Value.matName] = dst;
    report.AppendLine($"MAT {matPath} from {kv.Value.matName} sm={kv.Value.sm:F2}");
}

AssetDatabase.SaveAssets();

// Rebind Prefabs to extracted materials
var prefabBind = new Dictionary<string, string[]>
{
    ["Assets/Art/Models/Food/Ingredients/Greens.prefab"] = new[] { "LightGreen" },
    ["Assets/Art/Models/Food/Ingredients/TomatoWhole.prefab"] = new[] { "colormap" },
    ["Assets/Art/Models/Food/Ingredients/TomatoDiced.prefab"] = new[] { "Mat_TomatoFlesh", "Mat_TomatoSkin" },
    ["Assets/Art/Models/Food/Ingredients/WoodEar.prefab"] = new[] { "Mat_WoodEar" },
    ["Assets/Art/Models/Food/Ingredients/MeatSlice_Beef.prefab"] = new[] { "Mat_MeatSlice_Beef" },
    ["Assets/Art/Models/Food/Ingredients/MeatSlice_Pork.prefab"] = new[] { "Mat_MeatSlice_Pork" },
    ["Assets/Art/Models/Food/Ingredients/MeatSlice_Chicken.prefab"] = new[] { "Mat_MeatSlice_Chicken" },
};

foreach (var pb in prefabBind)
{
    var go = PrefabUtility.LoadPrefabContents(pb.Key);
    bool dirty = false;
    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
    {
        var mats = r.sharedMaterials;
        bool changed = false;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] == null) continue;
            if (created.TryGetValue(mats[i].name, out var repl))
            {
                mats[i] = repl;
                changed = true;
            }
            else
            {
                // Match by original FBX mat name even if already renamed copy
                foreach (var name in pb.Value)
                {
                    if (created.TryGetValue(name, out repl) &&
                        (mats[i].name == name || mats[i].name.Contains(name.Replace("Mat_", ""))))
                    {
                        mats[i] = repl;
                        changed = true;
                        break;
                    }
                }
            }
        }
        if (changed)
        {
            r.sharedMaterials = mats;
            dirty = true;
        }
    }
    if (dirty)
    {
        PrefabUtility.SaveAsPrefabAsset(go, pb.Key);
        report.AppendLine("PREFAB_BOUND " + pb.Key);
    }
    else report.AppendLine("PREFAB_UNCHANGED " + pb.Key);
    PrefabUtility.UnloadPrefabContents(go);
}

AssetDatabase.SaveAssets();
report.AppendLine("STORE006_EXTRACT_OK");
string msg = report.ToString();
Debug.Log(msg);
return msg;
