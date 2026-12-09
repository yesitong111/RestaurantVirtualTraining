// 接线番茄切配站：SharedToppingsStation 下挂 Controller / 锚点 / Interactable，并绑定 BrothPreparationController。
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RestaurantVirtualTraining.Training.BrothPreparation;

var report = new StringBuilder();
string[] scenePaths =
{
    "Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity",
    "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity"
};

foreach (var path in scenePaths)
{
    report.AppendLine("=== " + path + " ===");
    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    report.AppendLine(WireScene(scene));
    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
}

AssetDatabase.SaveAssets();
return report.ToString();

string WireScene(Scene scene)
{
    var sb = new StringBuilder();
    var broth = Object.FindAnyObjectByType<BrothPreparationController>();
    if (broth == null)
    {
        sb.AppendLine("FAIL no BrothPreparationController");
        return sb.ToString();
    }

    var station = FindDeep("SharedToppingsStation");
    if (station == null)
    {
        sb.AppendLine("FAIL no SharedToppingsStation");
        return sb.ToString();
    }

    var tray = station.Find("SharedToppings_Visual") ?? station;
    var whole = FindChildContains(tray, "TomatoWhole") ?? FindChildContains(station, "TomatoWhole");
    var diced = FindChildContains(tray, "TomatoDiced") ?? FindChildContains(station, "TomatoDiced");
    if (whole == null || diced == null)
    {
        sb.AppendLine("FAIL missing TomatoWhole/TomatoDiced visuals whole=" + (whole != null) + " diced=" + (diced != null));
        return sb.ToString();
    }

    // 根
    var root = station.Find("TomatoDicing_Station");
    if (root == null)
    {
        var go = new GameObject("TomatoDicing_Station");
        go.transform.SetParent(station, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        root = go.transform;
    }

    var controller = root.GetComponent<TomatoDicingController>();
    if (controller == null) controller = root.gameObject.AddComponent<TomatoDicingController>();

    Transform EnsureAnchor(string name, Vector3 localPos)
    {
        var t = root.Find(name);
        if (t == null)
        {
            var go = new GameObject(name);
            t = go.transform;
            t.SetParent(root, false);
        }
        t.localPosition = localPos;
        t.localRotation = Quaternion.identity;
        return t;
    }

    var rest = EnsureAnchor("Tomato_RestAnchor", whole.localPosition);
    // 若 whole 不在 root 下，用世界位置对齐 rest
    rest.position = whole.position;
    rest.rotation = whole.rotation;

    var workbench = EnsureAnchor("Tomato_WorkbenchAnchor", new Vector3(0.25f, 0.05f, 0.1f));
    workbench.position = station.position + station.TransformVector(new Vector3(0.28f, 0.08f, 0.12f));

    var garnish = EnsureAnchor("Tomato_GarnishContainerAnchor", new Vector3(-0.12f, 0.06f, 0.05f));
    garnish.position = tray.position + tray.TransformVector(new Vector3(-0.08f, 0.05f, 0.04f));

    // Hold：复用汤勺 HoldAnchor，否则建临时
    Transform hold = null;
    var ladle = Object.FindAnyObjectByType<BrothLadleController>();
    if (ladle != null)
    {
        var so = new SerializedObject(ladle);
        var holdProp = so.FindProperty("holdAnchor");
        if (holdProp != null) hold = holdProp.objectReferenceValue as Transform;
    }
    if (hold == null)
    {
        hold = EnsureAnchor("Tomato_HoldAnchor", new Vector3(0f, 1.2f, 0.4f));
        var cam = Camera.main;
        if (cam != null)
        {
            hold.position = cam.transform.position + cam.transform.forward * 0.45f + cam.transform.right * 0.12f + Vector3.down * 0.1f;
            hold.rotation = cam.transform.rotation;
        }
    }

    // 可视化操作台占位（半透明板，便于瞄准）
    var board = root.Find("Tomato_WorkbenchBoard");
    if (board == null)
    {
        var boardGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        boardGo.name = "Tomato_WorkbenchBoard";
        board = boardGo.transform;
        board.SetParent(root, false);
        Object.DestroyImmediate(boardGo.GetComponent<Collider>());
        var col = boardGo.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(1f, 0.2f, 1f);
        board.localScale = new Vector3(0.28f, 0.02f, 0.22f);
        var r = boardGo.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            r.sharedMaterial.color = new Color(0.75f, 0.7f, 0.62f, 1f);
        }
    }
    board.position = workbench.position;
    board.rotation = workbench.rotation;

    var containerVis = root.Find("Tomato_GarnishContainer");
    if (containerVis == null)
    {
        var cGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cGo.name = "Tomato_GarnishContainer";
        containerVis = cGo.transform;
        containerVis.SetParent(root, false);
        Object.DestroyImmediate(cGo.GetComponent<Collider>());
        var col = cGo.AddComponent<BoxCollider>();
        col.isTrigger = true;
        containerVis.localScale = new Vector3(0.12f, 0.04f, 0.12f);
        var r = cGo.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            r.sharedMaterial.color = new Color(0.55f, 0.35f, 0.25f, 1f);
        }
    }
    containerVis.position = garnish.position;
    containerVis.rotation = garnish.rotation;

    // whole/diced 放到 rest 下便于重置
    whole.SetParent(rest, true);
    diced.SetParent(rest, true);
    whole.gameObject.SetActive(true);
    diced.gameObject.SetActive(false);

    controller.Configure(whole.gameObject, diced.gameObject, rest, hold, workbench, garnish, broth);

    // Interactables
    EnsureInteractable(whole.gameObject, controller, broth, TomatoDicingInteractable.StationRole.WholeTomato, "完整番茄");
    EnsureInteractable(board.gameObject, controller, broth, TomatoDicingInteractable.StationRole.Workbench, "切配操作台");
    EnsureInteractable(containerVis.gameObject, controller, broth, TomatoDicingInteractable.StationRole.GarnishContainer, "配菜容器");

    // Layer Interactable if exists
    int interactableLayer = LayerMask.NameToLayer("Interactable");
    if (interactableLayer >= 0)
    {
        SetLayerRecursive(whole.gameObject, interactableLayer);
        SetLayerRecursive(board.gameObject, interactableLayer);
        SetLayerRecursive(containerVis.gameObject, interactableLayer);
    }

    // 确保 Collider
    EnsureTriggerCollider(whole.gameObject);
    EnsureTriggerCollider(board.gameObject);
    EnsureTriggerCollider(containerVis.gameObject);

    // 绑定 BrothPreparationController.tomatoDicing
    var brothSo = new SerializedObject(broth);
    brothSo.FindProperty("tomatoDicing").objectReferenceValue = controller;
    brothSo.FindProperty("requireTomatoDicedForToppings").boolValue = true;
    brothSo.ApplyModifiedPropertiesWithoutUndo();

    // AutoTest 组件
    var auto = Object.FindAnyObjectByType<TomatoDicingFlowAutoTest>();
    if (auto == null)
    {
        var autoGo = new GameObject("TomatoDicingFlowAutoTest");
        autoGo.transform.SetParent(broth.transform.root, false);
        auto = autoGo.AddComponent<TomatoDicingFlowAutoTest>();
    }
    var autoSo = new SerializedObject(auto);
    autoSo.FindProperty("brothController").objectReferenceValue = broth;
    autoSo.FindProperty("tomatoDicing").objectReferenceValue = controller;
    autoSo.FindProperty("runOnStart").boolValue = false;
    autoSo.FindProperty("stopPlayModeWhenDone").boolValue = false;
    autoSo.ApplyModifiedPropertiesWithoutUndo();

    // 初始化视觉
    controller.ResetDicing();

    sb.AppendLine("OK wired TomatoDicing_Station");
    sb.AppendLine("  whole=" + whole.name + " diced=" + diced.name);
    sb.AppendLine("  broth.tomatoDicing bound, require=true");
    sb.AppendLine("  AutoTest=" + auto.name);
    return sb.ToString();
}

void EnsureInteractable(
    GameObject go,
    TomatoDicingController controller,
    BrothPreparationController broth,
    TomatoDicingInteractable.StationRole role,
    string displayName)
{
    var interactable = go.GetComponent<TomatoDicingInteractable>();
    if (interactable == null) interactable = go.AddComponent<TomatoDicingInteractable>();
    interactable.Configure(controller, broth, role, displayName);
}

void EnsureTriggerCollider(GameObject go)
{
    var cols = go.GetComponentsInChildren<Collider>(true);
    if (cols != null && cols.Length > 0)
    {
        foreach (var c in cols) c.isTrigger = true;
        return;
    }
    var box = go.AddComponent<BoxCollider>();
    box.isTrigger = true;
    box.size = Vector3.one * 0.2f;
}

void SetLayerRecursive(GameObject go, int layer)
{
    go.layer = layer;
    foreach (Transform child in go.transform)
        SetLayerRecursive(child.gameObject, layer);
}

Transform FindDeep(string name)
{
    var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    foreach (var t in all)
        if (t.name == name) return t;
    return null;
}

Transform FindChildContains(Transform root, string token)
{
    if (root == null) return null;
    if (root.name.Contains(token)) return root;
    foreach (Transform child in root)
    {
        var hit = FindChildContains(child, token);
        if (hit != null) return hit;
    }
    return null;
}
