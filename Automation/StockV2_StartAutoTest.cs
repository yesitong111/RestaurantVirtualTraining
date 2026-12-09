var t = UnityEngine.Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.ChickenStock.ChickenStockFlowAutoTestV2>();
if (t == null) return "NO_TEST";
t.StartCoroutine(t.RunFlow());
return "STARTED";
