using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

const string PrefabRoot = "Assets/Art/Models/Food/Ingredients";
var sb = new StringBuilder();
var report = new List<string>();

GameObject LoadPrefab(string name)
{
    var path = $"{PrefabRoot}/{name}.prefab";
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if (go == null) throw new System.Exception("Missing prefab: " + path);
    return go;
}

Transform FindNamed(string name)
{
    return Resources.FindObjectsOfTypeAll<Transform>()
        .FirstOrDefault(t => t != null && t.gameObject.scene.IsValid() && t.name == name);
}

void StripPrimitiveVisual(GameObject go)
{
    // Remove placeholder MeshFilter/MeshRenderer but keep colliders / scripts / TMP labels.
    var mf = go.GetComponent<MeshFilter>();
    var mr = go.GetComponent<MeshRenderer>();
    if (mf != null) Object.DestroyImmediate(mf);
    if (mr != null) Object.DestroyImmediate(mr);
}

GameObject AttachVisual(Transform parent, GameObject prefabAsset, string childName, Vector3 localPos, Vector3 localEuler, Vector3 localScale)
{
    // Remove previous swap child if re-running.
    var existing = parent.Find(childName);
    if (existing != null) Object.DestroyImmediate(existing.gameObject);

    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, parent);
    inst.name = childName;
    inst.transform.localPosition = localPos;
    inst.transform.localRotation = Quaternion.Euler(localEuler);
    inst.transform.localScale = localScale;

    // Prefab already has X90 on model child; neutralize nested double-rotation when parent expects upright.
    // Our ingredient prefabs wrap FBX with localEuler X=90. Keep that.

    // Ensure no leftover colliders on visual steal clicks from parent interactable.
    foreach (var col in inst.GetComponentsInChildren<Collider>(true))
        Object.DestroyImmediate(col);

    return inst;
}

void SwapMeatChoice(string goName, string prefabName)
{
    var t = FindNamed(goName);
    if (t == null || t.parent == null || t.parent.name != "MeatChoices")
    {
        // Prefer the interactable under MeatChoices, not pot visual duplicates.
        t = FindNamed("MeatChoices")?.Find(goName);
    }
    if (t == null) { report.Add($"MISS MeatChoices/{goName}"); return; }
    StripPrimitiveVisual(t.gameObject);
    // Parent already scaled ~0.1; place unit-ish visual with local scale so world size stays similar.
    AttachVisual(t, LoadPrefab(prefabName), "Visual_" + prefabName, Vector3.zero, Vector3.zero, new Vector3(1.2f, 1.2f, 1.2f));
    // Restore reasonable collider if missing
    var box = t.GetComponent<BoxCollider>();
    if (box == null) box = t.gameObject.AddComponent<BoxCollider>();
    box.size = new Vector3(1.2f, 0.8f, 1.0f);
    box.center = Vector3.zero;
    report.Add($"OK MeatChoices/{goName} <- {prefabName}");
}

void SwapSeasoning(string goName, string prefabName)
{
    var packs = FindNamed("SeasoningPacks");
    var t = packs?.Find(goName);
    if (t == null) { report.Add($"MISS SeasoningPacks/{goName}"); return; }
    StripPrimitiveVisual(t.gameObject);
    AttachVisual(t, LoadPrefab(prefabName), "Visual_" + prefabName, Vector3.zero, Vector3.zero, new Vector3(1.4f, 1.4f, 1.4f));
    var box = t.GetComponent<BoxCollider>();
    if (box == null) box = t.gameObject.AddComponent<BoxCollider>();
    box.size = new Vector3(1.1f, 1.3f, 1.0f);
    box.center = new Vector3(0f, 0.1f, 0f);
    report.Add($"OK SeasoningPacks/{goName} <- {prefabName}");
}

void SwapPotIngredient(string goName, string prefabName, Vector3 scale)
{
    var potVisual = FindNamed("BrothPot_VisualRoot");
    var t = potVisual?.Find(goName);
    if (t == null) { report.Add($"MISS BrothPot_VisualRoot/{goName}"); return; }
    StripPrimitiveVisual(t.gameObject);
    AttachVisual(t, LoadPrefab(prefabName), "Visual_" + prefabName, Vector3.zero, Vector3.zero, scale);
    report.Add($"OK Pot/{goName} <- {prefabName}");
}

void SwapLadle()
{
    var visualRoot = FindNamed("LadleVisualRoot");
    if (visualRoot == null) { report.Add("MISS LadleVisualRoot"); return; }

    // Remove placeholder handle/bowl; keep LadleLiquid.
    foreach (var childName in new[] { "LadleHandle", "LadleBowl" })
    {
        var c = visualRoot.Find(childName);
        if (c != null) Object.DestroyImmediate(c.gameObject);
    }

    // Remove prior swap
    var old = visualRoot.Find("Visual_BrothLadle");
    if (old != null) Object.DestroyImmediate(old.gameObject);

    AttachVisual(visualRoot, LoadPrefab("BrothLadle"), "Visual_BrothLadle",
        new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.85f, 0.85f, 0.85f));

    // Keep liquid as sibling visual near bowl tip
    var liquid = visualRoot.Find("LadleLiquid");
    if (liquid != null)
    {
        liquid.localPosition = new Vector3(0f, 0.03f, 0.05f);
        liquid.localScale = new Vector3(0.05f, 0.02f, 0.05f);
    }

    report.Add("OK LadleVisualRoot <- BrothLadle");
}

void SwapSharedToppingsTray()
{
    var station = FindNamed("SharedToppingsStation");
    var tray = station?.Find("SharedToppings_Visual");
    if (tray == null) { report.Add("MISS SharedToppings_Visual"); return; }

    StripPrimitiveVisual(tray.gameObject);
    // Clear previous children except we rebuild arrangement
    var toDelete = new List<GameObject>();
    foreach (Transform c in tray) toDelete.Add(c.gameObject);
    foreach (var g in toDelete) Object.DestroyImmediate(g);

    // Arrange display toppings on tray
    AttachVisual(tray, LoadPrefab("Greens"), "Visual_Greens", new Vector3(-0.10f, 0.04f, 0.02f), Vector3.zero, new Vector3(0.55f, 0.55f, 0.55f));
    AttachVisual(tray, LoadPrefab("TomatoWhole"), "Visual_TomatoWhole", new Vector3(-0.02f, 0.035f, -0.03f), Vector3.zero, new Vector3(0.45f, 0.45f, 0.45f));
    AttachVisual(tray, LoadPrefab("TomatoDiced"), "Visual_TomatoDiced", new Vector3(0.05f, 0.03f, 0.03f), Vector3.zero, new Vector3(0.7f, 0.7f, 0.7f));
    AttachVisual(tray, LoadPrefab("WoodEar"), "Visual_WoodEar", new Vector3(0.10f, 0.03f, -0.02f), Vector3.zero, new Vector3(0.7f, 0.7f, 0.7f));
    AttachVisual(tray, LoadPrefab("QuailEgg"), "Visual_QuailEgg", new Vector3(0.00f, 0.03f, 0.05f), Vector3.zero, new Vector3(0.9f, 0.9f, 0.9f));

    // Keep trigger intact
    var trigger = station.Find("SharedToppings_Trigger");
    if (trigger == null) report.Add("WARN SharedToppings_Trigger missing");
    else report.Add("OK SharedToppings_Trigger kept");

    report.Add("OK SharedToppings_Visual <- Greens/TomatoWhole/TomatoDiced/WoodEar/QuailEgg");
}

bool VerifyRefs()
{
    var ok = true;
    var ladle = Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothLadleController>();
    var pot = Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothPotVisualController>();
    if (ladle == null) { report.Add("FAIL no BrothLadleController"); ok = false; }
    else
    {
        var so = new SerializedObject(ladle);
        foreach (var f in new[] { "ladleVisualRoot", "restAnchor", "holdAnchor", "scoopPoseAnchor", "pourPoseAnchor", "ladleLiquidVisual", "interactionCollider", "controller" })
        {
            var p = so.FindProperty(f);
            if (p == null || p.objectReferenceValue == null)
            {
                report.Add($"FAIL ladle.{f} null");
                ok = false;
            }
        }
    }

    if (pot == null) { report.Add("FAIL no BrothPotVisualController"); ok = false; }
    else
    {
        var so = new SerializedObject(pot);
        foreach (var f in new[] { "greensVisual", "tomatoVisual", "quailEggVisual", "woodEarVisual", "beefVisual", "porkVisual", "chickenVisual" })
        {
            var p = so.FindProperty(f);
            if (p == null || p.objectReferenceValue == null)
            {
                report.Add($"FAIL potVisual.{f} null");
                ok = false;
            }
        }
    }

    var meats = Object.FindObjectsByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothMeatChoiceInteractable>(FindObjectsSortMode.None);
    var packs = Object.FindObjectsByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothSeasoningPackInteractable>(FindObjectsSortMode.None);
    var toppings = Object.FindObjectsByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothSharedToppingsInteractable>(FindObjectsSortMode.None);
    report.Add($"counts meats={meats.Length} packs={packs.Length} toppingsInteract={toppings.Length}");
    if (meats.Length < 3) { report.Add("FAIL meat interactables < 3"); ok = false; }
    if (packs.Length < 3) { report.Add("FAIL seasoning packs < 3"); ok = false; }
    if (toppings.Length < 1) { report.Add("FAIL toppings interactable missing"); ok = false; }
    return ok;
}

void SwapScene(string scenePath)
{
    report.Add("==== SCENE " + scenePath + " ====");
    EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

    SwapLadle();
    SwapMeatChoice("Meat_Beef", "MeatSlice_Beef");
    SwapMeatChoice("Meat_Pork", "MeatSlice_Pork");
    SwapMeatChoice("Meat_Chicken", "MeatSlice_Chicken");
    SwapSeasoning("SeasoningPack_Original", "SeasoningPack_Original");
    SwapSeasoning("SeasoningPack_Tomato", "SeasoningPack_Tomato");
    SwapSeasoning("SeasoningPack_Spicy", "SeasoningPack_Spicy");
    SwapSharedToppingsTray();
    SwapPotIngredient("Topping_Greens", "Greens", new Vector3(0.35f, 0.35f, 0.35f));
    SwapPotIngredient("Topping_Tomato", "TomatoDiced", new Vector3(0.55f, 0.55f, 0.55f));
    SwapPotIngredient("Topping_QuailEgg", "QuailEgg", new Vector3(0.7f, 0.7f, 0.7f));
    SwapPotIngredient("Topping_WoodEar", "WoodEar", new Vector3(0.55f, 0.55f, 0.55f));
    SwapPotIngredient("Meat_Beef", "MeatSlice_Beef", new Vector3(0.45f, 0.45f, 0.45f));
    SwapPotIngredient("Meat_Pork", "MeatSlice_Pork", new Vector3(0.45f, 0.45f, 0.45f));
    SwapPotIngredient("Meat_Chicken", "MeatSlice_Chicken", new Vector3(0.45f, 0.45f, 0.45f));

    var ok = VerifyRefs();
    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    EditorSceneManager.SaveOpenScenes();
    report.Add(ok ? "VERIFY_OK" : "VERIFY_FAIL");
}

SwapScene("Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity");
SwapScene("Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity");

foreach (var line in report) sb.AppendLine(line);
var outPath = @"G:\RestaurantVirtualTraining_Art\Analysis\BrothIngredients_v01\prefab_swap_log.txt";
System.IO.File.WriteAllText(outPath, sb.ToString());
AssetDatabase.SaveAssets();
return sb.ToString();
