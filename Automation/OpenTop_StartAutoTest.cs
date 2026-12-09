var t = UnityEngine.Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.ChickenStock.ChickenStockFlowAutoTestOpenTop>();
if (t == null) return "NO_TEST";
t.StartCoroutine(t.RunFlow());
return "STARTED";
