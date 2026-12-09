var t = UnityEngine.Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothFlowAutoTest>();
if (t == null) return "NO_TEST";
if (string.IsNullOrEmpty(t.LastReport)) return "RUNNING";
return (t.LastPassed ? "PASSED\n" : "FAILED\n") + t.LastReport;
