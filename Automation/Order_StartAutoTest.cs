var t = UnityEngine.Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.Orders.OrderCompletionAutoTest>();
if (t == null) return "NO_TEST";
t.StartCoroutine(t.RunAll());
return "STARTED";
