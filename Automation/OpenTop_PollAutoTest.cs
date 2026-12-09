var t = UnityEngine.Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.ChickenStock.ChickenStockFlowAutoTestOpenTop>();
if (t == null) return "NO_TEST";
if (string.IsNullOrEmpty(t.LastReport)) return "RUNNING";
return (t.LastPassed ? "PASSED\n" : "FAILED\n") + t.LastReport;
