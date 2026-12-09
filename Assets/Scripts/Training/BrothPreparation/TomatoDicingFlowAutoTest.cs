using System.Collections;
using System.Text;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 番茄切配状态切换自动化验收：拿起→放台→切配→入容器，并门控公共配菜。
    /// </summary>
    public class TomatoDicingFlowAutoTest : MonoBehaviour
    {
        [SerializeField] private BrothPreparationController brothController;
        [SerializeField] private TomatoDicingController tomatoDicing;
        [SerializeField] private bool runOnStart;
        [SerializeField] private bool stopPlayModeWhenDone;
        [SerializeField] private float stepTimeoutSeconds = 8f;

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

            if (brothController == null) brothController = FindAnyObjectByType<BrothPreparationController>();
            if (tomatoDicing == null) tomatoDicing = FindAnyObjectByType<TomatoDicingController>();

            Check("BrothControllerPresent", brothController != null);
            Check("TomatoDicingPresent", tomatoDicing != null);
            if (brothController == null || tomatoDicing == null)
            {
                Finish(sb, false);
                yield break;
            }

            brothController.SetTomatoDicing(tomatoDicing, requireReady: true);
            brothController.SetDebugStartWithStockReady(true);
            Check("SelectOrder", brothController.TrySelectOrderIndex(0));
            yield return null;

            tomatoDicing.ResetDicing();
            yield return null;
            Check("InitialWholeAvailable", tomatoDicing.State == TomatoDicingState.WholeAvailable);
            Check("InitialNotReady", !tomatoDicing.IsReadyForToppings);

            // 推进到 AwaitSharedToppings
            Check("PickupLadle", brothController.TryPickupLadle());
            Check("Scoop", brothController.TryScoopStock());
            Check("Pour", brothController.TryPourStock());
            var order = brothController.ActiveOrder;
            Check("OrderLoaded", order != null);
            Check("Seasoning", brothController.TrySelectSeasoning(order.RequiredFlavor));
            Check("StateAwaitToppings", brothController.State == BrothPreparationState.AwaitSharedToppings);

            // 未切配前应拒绝配菜
            bool earlyToppings = brothController.TryAddSharedToppings();
            Check("RejectToppingsBeforeDice", !earlyToppings && brothController.State == BrothPreparationState.AwaitSharedToppings);

            // 完整切配流程
            Check("PickupTomato", tomatoDicing.TryPickupWhole());
            yield return WaitUntilIdle(tomatoDicing);
            Check("StateHeld", tomatoDicing.State == TomatoDicingState.Held);

            Check("PlaceWorkbench", tomatoDicing.TryPlaceOnWorkbench());
            yield return WaitUntilIdle(tomatoDicing);
            Check("StateOnWorkbench", tomatoDicing.State == TomatoDicingState.OnWorkbench);

            Check("StartDice", tomatoDicing.TryStartDicing());
            yield return WaitUntilIdle(tomatoDicing);
            Check("StateDicedReady", tomatoDicing.State == TomatoDicingState.DicedReady);
            Check("WholeHidden", tomatoDicing.WholeVisual == null || !tomatoDicing.WholeVisual.activeInHierarchy);
            Check("DicedShown", tomatoDicing.DicedVisual != null && tomatoDicing.DicedVisual.activeInHierarchy);

            Check("ToGarnish", tomatoDicing.TryMoveDicedToGarnishContainer());
            yield return WaitUntilIdle(tomatoDicing);
            Check("StateInContainer", tomatoDicing.State == TomatoDicingState.InGarnishContainer);
            Check("ReadyForToppings", tomatoDicing.IsReadyForToppings);

            Check("AddToppings", brothController.TryAddSharedToppings());
            Check("StateAwaitMeat", brothController.State == BrothPreparationState.AwaitMeat);
            Check("ScoreTomatoReady", brothController.Score.dicedTomatoReady);
            Check("ScoreToppings", brothController.Score.addedSharedToppings);

            // 错误路径：未放台不能切
            tomatoDicing.ResetDicing();
            brothController.TrySelectOrderIndex(0);
            yield return null;
            brothController.TryPickupLadle();
            brothController.TryScoopStock();
            brothController.TryPourStock();
            brothController.TrySelectSeasoning(brothController.ActiveOrder.RequiredFlavor);
            Check("PickupAgain", tomatoDicing.TryPickupWhole());
            yield return WaitUntilIdle(tomatoDicing);
            bool diceWhileHeld = tomatoDicing.TryStartDicing();
            Check("RejectDiceWhileHeld", !diceWhileHeld && tomatoDicing.State == TomatoDicingState.Held);

            // DebugForceReady 旁路
            Check("DebugForceReady", tomatoDicing.DebugForceReady() && tomatoDicing.IsReadyForToppings);

            Finish(sb, passed);
            if (stopPlayModeWhenDone && Application.isEditor)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
            }
        }

        private IEnumerator WaitUntilIdle(TomatoDicingController dicing)
        {
            float deadline = Time.time + Mathf.Max(0.5f, stepTimeoutSeconds);
            while (dicing != null && dicing.IsBusy && Time.time < deadline)
                yield return null;
            // 再等一帧确保状态落稳
            yield return null;
        }

        private void Finish(StringBuilder sb, bool passed)
        {
            LastPassed = passed;
            LastReport = sb.ToString();
            if (passed) Debug.Log("TomatoDicingFlowAutoTest PASSED\n" + LastReport);
            else Debug.LogError("TomatoDicingFlowAutoTest FAILED\n" + LastReport);
        }
    }
}
