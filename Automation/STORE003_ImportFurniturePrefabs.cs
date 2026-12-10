// STORE-003: import furniture FBX and create Prefabs (not placed in integration scene).
using System.IO;
using UnityEditor;
using UnityEngine;

string dir = "Assets/Art/Models/Store/Furniture";
if (!AssetDatabase.IsValidFolder("Assets/Art/Models/Store"))
    AssetDatabase.CreateFolder("Assets/Art/Models", "Store");
if (!AssetDatabase.IsValidFolder(dir))
    AssetDatabase.CreateFolder("Assets/Art/Models/Store", "Furniture");

AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

string[] names = {
    "StoreTable_SquarePedestal",
    "StoreStool_WoodCushion",
    "StoreBanquette_WoodModule"
};

System.Collections.Generic.List<string> created = new System.Collections.Generic.List<string>();

foreach (var name in names)
{
    string fbxPath = dir + "/" + name + ".fbx";
    string prefabPath = dir + "/" + name + ".prefab";
    if (!File.Exists(Path.Combine(Application.dataPath, "Art/Models/Store/Furniture/" + name + ".fbx")))
        throw new System.Exception("Missing FBX: " + fbxPath);

    var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
    if (importer != null)
    {
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.SaveAndReimport();
    }

    var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
    if (model == null) throw new System.Exception("Load failed " + fbxPath);

    var root = new GameObject(name);
    var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
    instance.name = "Model";
    instance.transform.SetParent(root.transform, false);
    instance.transform.localPosition = Vector3.zero;
    instance.transform.localRotation = Quaternion.identity;
    instance.transform.localScale = Vector3.one;

    var renderers = root.GetComponentsInChildren<Renderer>(true);
    if (renderers.Length > 0)
    {
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        var box = root.AddComponent<BoxCollider>();
        box.center = root.transform.InverseTransformPoint(b.center);
        var lossy = root.transform.lossyScale;
        box.size = new Vector3(
            b.size.x / Mathf.Max(1e-5f, Mathf.Abs(lossy.x)),
            b.size.y / Mathf.Max(1e-5f, Mathf.Abs(lossy.y)),
            b.size.z / Mathf.Max(1e-5f, Mathf.Abs(lossy.z)));
    }

    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
    Object.DestroyImmediate(root);
    created.Add(prefabPath + " OK boundsRenderers=" + renderers.Length);
}

AssetDatabase.SaveAssets();
string msg = "STORE003_IMPORT_OK\n" + string.Join("\n", created);
Debug.Log(msg);
return msg;
