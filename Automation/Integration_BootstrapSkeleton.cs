var scenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);

int playerCount = UnityEngine.Object.FindObjectsByType<RestaurantVirtualTraining.Player.FirstPersonController>(UnityEngine.FindObjectsInactive.Include).Length;
int eventSystems = UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(UnityEngine.FindObjectsInactive.Include).Length;
int cooking = UnityEngine.Object.FindObjectsByType<RestaurantVirtualTraining.Training.Noodles.NoodleBasketCookingController>(UnityEngine.FindObjectsInactive.Include).Length;
int serving = UnityEngine.Object.FindObjectsByType<RestaurantVirtualTraining.Training.Noodles.Serving.NoodleServingController>(UnityEngine.FindObjectsInactive.Include).Length;

var root = UnityEngine.GameObject.Find("WorkflowIntegration_Skeleton");
if (root == null)
{
    root = new UnityEngine.GameObject("WorkflowIntegration_Skeleton");
}

var stockGo = UnityEngine.GameObject.Find("WorkflowIntegration_Skeleton/ChickenStock_GateSkeleton");
if (stockGo == null)
{
    stockGo = new UnityEngine.GameObject("ChickenStock_GateSkeleton");
    stockGo.transform.SetParent(root.transform, false);
}
var stock = stockGo.GetComponent<RestaurantVirtualTraining.Training.ChickenStock.ChickenStockPreparationControllerV2>();
if (stock == null) stock = stockGo.AddComponent<RestaurantVirtualTraining.Training.ChickenStock.ChickenStockPreparationControllerV2>();

var brothGo = UnityEngine.GameObject.Find("WorkflowIntegration_Skeleton/BrothStation_Skeleton");
if (brothGo == null)
{
    brothGo = new UnityEngine.GameObject("BrothStation_Skeleton");
    brothGo.transform.SetParent(root.transform, false);
}
var broth = brothGo.GetComponent<RestaurantVirtualTraining.Training.BrothPreparation.BrothPreparationController>();
if (broth == null) broth = brothGo.AddComponent<RestaurantVirtualTraining.Training.BrothPreparation.BrothPreparationController>();

var beef = UnityEditor.AssetDatabase.LoadAssetAtPath<RestaurantVirtualTraining.Training.BrothPreparation.BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_OriginalBeef.asset");
var tomato = UnityEditor.AssetDatabase.LoadAssetAtPath<RestaurantVirtualTraining.Training.BrothPreparation.BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_TomatoPork.asset");
var spicy = UnityEditor.AssetDatabase.LoadAssetAtPath<RestaurantVirtualTraining.Training.BrothPreparation.BrothOrderDefinition>("Assets/ScriptableObjects/BrothPreparation/BrothOrder_SpicyChicken.asset");
broth.SetAvailableOrders(new[] { beef, tomato, spicy });
broth.SetStockController(stock);
broth.SetDebugStartWithStockReady(false);

var servingCtrl = UnityEngine.Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.Noodles.Serving.NoodleServingController>();
if (servingCtrl != null)
{
    servingCtrl.SetBrothController(broth);
    // 稳定骨架：默认不强制 BrothReady，避免缺少锅具交互时无法演示装碗
    servingCtrl.SetRequireBrothReady(false);
}

var testHost = UnityEngine.GameObject.Find("WorkflowIntegration_Skeleton/NoodleFlowAutoTestHost");
if (testHost == null)
{
    testHost = new UnityEngine.GameObject("NoodleFlowAutoTestHost");
    testHost.transform.SetParent(root.transform, false);
}
if (testHost.GetComponent<RestaurantVirtualTraining.Training.Noodles.NoodleFlowAutoTest>() == null)
    testHost.AddComponent<RestaurantVirtualTraining.Training.Noodles.NoodleFlowAutoTest>();

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);

return $"OK players={playerCount} eventSystems={eventSystems} cooking={cooking} serving={serving} orders={(beef!=null)}/{(tomato!=null)}/{(spicy!=null)} brothWired={(servingCtrl!=null)}";
