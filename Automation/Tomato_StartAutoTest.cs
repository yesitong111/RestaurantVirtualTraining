var t = UnityEngine.Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.TomatoDicingFlowAutoTest>();
if (t == null) return "NO_TEST";
t.StartCoroutine(t.RunAll());
return "STARTED";
