// STORE-004: create URP materials + ceiling lamp Prefab (not applied to integration scene).
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

string matDir = "Assets/Art/Materials/Store/Environment";
if (!AssetDatabase.IsValidFolder("Assets/Art/Materials/Store"))
    AssetDatabase.CreateFolder("Assets/Art/Materials", "Store");
if (!AssetDatabase.IsValidFolder(matDir))
    AssetDatabase.CreateFolder("Assets/Art/Materials/Store", "Environment");

Shader urp = Shader.Find("Universal Render Pipeline/Lit");
if (urp == null) throw new System.Exception("URP Lit missing");

void EnsureNormal(string path)
{
    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
    if (ti == null) return;
    if (ti.textureType != TextureImporterType.NormalMap)
    {
        ti.textureType = TextureImporterType.NormalMap;
        ti.SaveAndReimport();
    }
}

Material Make(string name, string albedo, string normal, string mask, float tiling)
{
    string path = matDir + "/" + name + ".mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (mat == null)
    {
        mat = new Material(urp);
        AssetDatabase.CreateAsset(mat, path);
    }
    else mat.shader = urp;

    if (!string.IsNullOrEmpty(normal) && File.Exists(Path.Combine(Application.dataPath, normal.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar))))
        EnsureNormal(normal);

    Texture2D a = string.IsNullOrEmpty(albedo) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(albedo);
    Texture2D n = string.IsNullOrEmpty(normal) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
    Texture2D m = string.IsNullOrEmpty(mask) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(mask);
    if (a) mat.SetTexture("_BaseMap", a);
    mat.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
    if (n)
    {
        mat.SetTexture("_BumpMap", n);
        mat.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
        mat.EnableKeyword("_NORMALMAP");
    }
    if (m)
    {
        mat.SetTexture("_MetallicGlossMap", m);
        mat.SetTextureScale("_MetallicGlossMap", new Vector2(tiling, tiling));
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.SetFloat("_Metallic", 1f);
        mat.SetFloat("_Smoothness", 1f);
    }
    else
    {
        mat.SetFloat("_Metallic", 0.05f);
        mat.SetFloat("_Smoothness", 0.45f);
    }
    EditorUtility.SetDirty(mat);
    return mat;
}

string T(string folder, string file) => "Assets/Art/Textures/Store/Environment/" + folder + "/" + file;

var created = new System.Collections.Generic.List<string>();

void Add(string label, Material mat) { created.Add(label + " => " + AssetDatabase.GetAssetPath(mat)); }

Add("FOH_Floor", Make("M_Store_Floor_LightTiles",
    T("Floor_Tiles08", "floor_tiles_08_Diffuse_2k.jpg"),
    T("Floor_Tiles08", "floor_tiles_08_nor_gl_2k.jpg"),
    null, 2f));

Add("BOH_Floor", Make("M_Store_Floor_GreyTiles",
    T("Floor_Tiles06", "floor_tiles_06_Diffuse_2k.jpg"),
    T("Floor_Tiles06", "floor_tiles_06_nor_gl_2k.jpg"),
    null, 3f));

Add("BOH_Wall", Make("M_Store_Wall_WhiteTiles",
    T("Wall_RoundedSquareTiles", "rounded_square_tiled_wall_diff_2k.jpg"),
    T("Wall_RoundedSquareTiles", "rounded_square_tiled_wall_nor_gl_2k.jpg"),
    T("Wall_RoundedSquareTiles", "rounded_square_tiled_wall_arm_2k.jpg"), 4f));

Add("Alt_Wall", Make("M_Store_Wall_LongWhiteTiles",
    T("Wall_LongWhiteTiles", "long_white_tiles_diff_2k.jpg"),
    T("Wall_LongWhiteTiles", "long_white_tiles_nor_gl_2k.jpg"),
    T("Wall_LongWhiteTiles", "long_white_tiles_arm_2k.jpg"), 3f));

Add("Wainscot", Make("M_Store_Wall_WoodPlank",
    T("Wall_WoodPlank", "wood_plank_wall_diff_2k.jpg"),
    T("Wall_WoodPlank", "wood_plank_wall_nor_gl_2k.jpg"),
    T("Wall_WoodPlank", "wood_plank_wall_arm_2k.jpg"), 1.5f));

Add("Ceiling", Make("M_Store_Ceiling_Interior",
    T("Ceiling_Interior", "ceiling_interior_diff_2k.jpg"),
    T("Ceiling_Interior", "ceiling_interior_nor_gl_2k.jpg"),
    T("Ceiling_Interior", "ceiling_interior_arm_2k.jpg"), 1f));

Add("Metal", Make("M_Store_Metal_Plate",
    T("Metal_Plate", "metal_plate_Diffuse_2k.jpg"),
    T("Metal_Plate", "metal_plate_nor_gl_2k.jpg"),
    T("Metal_Plate", "metal_plate_arm_2k.jpg"), 2f));

// Ceiling lamp prefab
string lampFbx = "Assets/Art/Models/Store/Lighting/StoreCeilingLamp_Modern.fbx";
string lampPrefab = "Assets/Art/Models/Store/Lighting/StoreCeilingLamp_Modern.prefab";
if (!AssetDatabase.IsValidFolder("Assets/Art/Models/Store/Lighting"))
    AssetDatabase.CreateFolder("Assets/Art/Models/Store", "Lighting");
AssetDatabase.ImportAsset(lampFbx, ImportAssetOptions.ForceUpdate);
var lampModel = AssetDatabase.LoadAssetAtPath<GameObject>(lampFbx);
if (lampModel == null) throw new System.Exception("lamp fbx missing");
var root = new GameObject("StoreCeilingLamp_Modern");
var inst = (GameObject)PrefabUtility.InstantiatePrefab(lampModel);
inst.name = "Model";
inst.transform.SetParent(root.transform, false);
var lightGo = new GameObject("PointLight");
lightGo.transform.SetParent(root.transform, false);
lightGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
var pl = lightGo.AddComponent<Light>();
pl.type = LightType.Point;
pl.range = 4f;
pl.intensity = 2.5f;
pl.color = new Color(1f, 0.95f, 0.88f);
PrefabUtility.SaveAsPrefabAsset(root, lampPrefab);
Object.DestroyImmediate(root);
created.Add("LampPrefab => " + lampPrefab);

AssetDatabase.SaveAssets();
string msg = "STORE004_IMPORT_OK\n" + string.Join("\n", created);
Debug.Log(msg);
return msg;
