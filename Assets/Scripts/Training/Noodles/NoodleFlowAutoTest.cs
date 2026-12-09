using System.Collections;
using System.Text;
using UnityEngine;
using RestaurantVirtualTraining.Environment.Water;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Training.Noodles.Serving;

namespace RestaurantVirtualTraining.Training.Noodles
{
    /// <summary>
    /// 米线煮制→升起（NoodleReady）→装碗闭环自动化验收；可选 BrothReady 门控断言（默认关闭不影响单模块）。
    /// </summary>
    public class NoodleFlowAutoTest : MonoBehaviour
    {
        [SerializeField] private NoodleBasketCookingController cookingController;
        [SerializeField] private NoodleServingController servingController;
        [SerializeField] private WaterFillController waterFillController;
        [SerializeField] private bool runOnStart;
        [SerializeField] private bool stopPlayModeWhenDone;
        [SerializeField] private float cookDurationForTest = 0.35f;
        [SerializeField] private float stepTimeoutSeconds = 12f;

        public string LastReport { get; private set; } = string.Empty;
        public bool LastPassed { get; private set; }

        private void Start()
        {
            if (runOnStart) StartCoroutine(RunAll());
        }

        public IEnumerator RunAll()
        {
            var sb = new StringBuilder();
            bool passed = true;

            void Check(string name, bool ok, string detail = "")
            {
                if (!ok) passed = false;
                sb.AppendLine((ok ? "[PASS] " : "[FAIL] ") + name + (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
            }

            if (cookingController == null) cookingController = FindAnyObjectByType<NoodleBasketCookingController>();
            if (servingController == null) servingController = FindAnyObjectByType<NoodleServingController>();
            if (waterFillController == null) waterFillController = FindAnyObjectByType<WaterFillController>();

            Check("CookingControllerPresent", cookingController != null);
            Check("ServingControllerPresent", servingController != null);
            Check("WaterControllerPresent", waterFillController != null);
            if (cookingController == null || servingController == null || waterFillController == null)
            {
                Finish(sb, false);
                yield break;
            }

            var basket = cookingController.Basket;
            Check("BasketPresent", basket != null);
            if (basket == null)
            {
                Finish(sb, false);
                yield break;
            }

            // 默认门控关闭：单模块原型应可装碗
            servingController.SetRequireBrothReady(false);
            Check("GateOffAccepted", servingController.IsBrothReadyAccepted && !servingController.RequireBrothReady);

            // 门控开启且无 BrothReady：应拒绝装碗（即使之后 NoodleReady）
            servingController.SetRequireBrothReady(true);
            servingController.SetBrothController(null);
            Check("GateOnWithoutBrothBlocked", !servingController.IsBrothReadyAccepted);
            servingController.SetRequireBrothReady(false);

            cookingController.SetCookDuration(cookDurationForTest);
            waterFillController.SetWaterProgressImmediate(1f);
            yield return null;
            Check("WaterReady", cookingController.IsWaterReady());

            // 确保升起后装入浸泡米线
            if (basket.CurrentState == NoodleBasketInteractable.BasketState.Lowered)
            {
                cookingController.HandleCustomInteract();
                yield return WaitUntilOrTimeout(() => basket.IsStationary() &&
                    basket.CurrentState == NoodleBasketInteractable.BasketState.Raised, stepTimeoutSeconds);
            }

            Check("BasketRaisedForLoad", basket.CurrentState == NoodleBasketInteractable.BasketState.Raised);
            if (cookingController.CookState == NoodleBasketCookingController.NoodleCookState.Empty)
            {
                cookingController.HandleCustomInteract();
                yield return null;
            }
            Check("LoadedSoaked", cookingController.CookState == NoodleBasketCookingController.NoodleCookState.Soaked);

            bool noodleReadyFired = false;
            void OnReady() => noodleReadyFired = true;
            cookingController.OnNoodleReady += OnReady;

            cookingController.HandleCustomInteract();
            yield return WaitUntilOrTimeout(() => basket.IsStationary() &&
                basket.CurrentState == NoodleBasketInteractable.BasketState.Lowered, stepTimeoutSeconds);
            Check("BasketLoweredToCook", basket.CurrentState == NoodleBasketInteractable.BasketState.Lowered);

            yield return WaitUntilOrTimeout(() =>
                cookingController.CookState == NoodleBasketCookingController.NoodleCookState.Cooked, stepTimeoutSeconds);
            Check("Cooked", cookingController.CookState == NoodleBasketCookingController.NoodleCookState.Cooked);
            Check("NotNoodleReadyWhileLowered", !cookingController.IsNoodleReady);

            cookingController.HandleCustomInteract();
            yield return WaitUntilOrTimeout(() => cookingController.IsNoodleReady, stepTimeoutSeconds);
            Check("IsNoodleReady", cookingController.IsNoodleReady);
            Check("OnNoodleReadyFired", noodleReadyFired);
            cookingController.OnNoodleReady -= OnReady;

            Check("CanStartServing", servingController.CanStartServing);
            bool started = servingController.StartServing();
            Check("StartServing", started);

            yield return WaitUntilOrTimeout(() => servingController.HasServedInBowl && !servingController.IsServing, stepTimeoutSeconds + 8f);
            Check("ServedInBowl", servingController.HasServedInBowl && !servingController.IsServing);
            Check("ResetToEmpty", cookingController.CookState == NoodleBasketCookingController.NoodleCookState.Empty);

            Finish(sb, passed);
        }

        private static IEnumerator WaitUntilOrTimeout(System.Func<bool> predicate, float timeoutSeconds)
        {
            float t = Time.time + Mathf.Max(0.1f, timeoutSeconds);
            while (!predicate() && Time.time < t)
                yield return null;
        }

        private void Finish(StringBuilder sb, bool passed)
        {
            LastPassed = passed;
            LastReport = sb.ToString();
            Debug.Log($"[NoodleFlowAutoTest] {(passed ? "PASSED" : "FAILED")}\n{LastReport}");
            if (stopPlayModeWhenDone && Application.isPlaying)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
            }
        }
    }
}
