var t = UnityEngine.Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.Noodles.NoodleFlowAutoTest>();
if (t == null)
{
    var go = new UnityEngine.GameObject("NoodleFlowAutoTest_Runtime");
    t = go.AddComponent<RestaurantVirtualTraining.Training.Noodles.NoodleFlowAutoTest>();
}
t.StartCoroutine(t.RunAll());
return "STARTED";
