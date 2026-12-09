var t = UnityEngine.Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothFlowAutoTest>();
if (t == null) return "NO_TEST";
t.StartCoroutine(t.RunAll());
return "STARTED";
