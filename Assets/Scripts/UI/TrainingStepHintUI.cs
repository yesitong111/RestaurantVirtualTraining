using UnityEngine;
using TMPro;
using RestaurantVirtualTraining.Environment.Water;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Training.Noodles;

namespace RestaurantVirtualTraining.UI
{
    /// <summary>
    /// 餐厅模拟/虚拟培训风格的右上角当前步骤轻引导提示：
    /// 复用原有 StepGuidePanel，自动联动水系统与第一只网篮的完整煮制流程及倒计时进度。
    /// </summary>
    public class TrainingStepHintUI : MonoBehaviour
    {
        [SerializeField] private WaterFillController waterFillController;
        [SerializeField] private NoodleBasketCookingController cookingController;
        [SerializeField] private TMP_Text stepHintText;

        private void Awake()
        {
            if (cookingController == null)
            {
                cookingController = FindAnyObjectByType<NoodleBasketCookingController>();
            }
        }

        private void Update()
        {
            RefreshHint();
        }

        private void RefreshHint()
        {
            if (stepHintText == null) return;

            bool waterReady = waterFillController != null &&
                              waterFillController.CurrentState == WaterFillController.WaterState.Ready;
            bool waterFilling = waterFillController != null &&
                                waterFillController.CurrentState == WaterFillController.WaterState.Filling;

            if (cookingController == null)
            {
                if (waterFilling) stepHintText.text = "Filling hot water tank...";
                else if (!waterReady) stepHintText.text = "Guide: Aim at the Faucet [E] to fill hot water";
                else stepHintText.text = "Hot Water Ready  |  Aim at basket handles [E] to lift / lower";
                return;
            }

            switch (cookingController.CookState)
            {
                case NoodleBasketCookingController.NoodleCookState.Empty:
                    if (waterFilling)
                    {
                        stepHintText.text = "Filling hot water tank...";
                    }
                    else if (!waterReady)
                    {
                        stepHintText.text = "Step 1: Aim at Faucet [E] to fill hot water";
                    }
                    else if (cookingController.Basket != null &&
                             cookingController.Basket.CurrentState == NoodleBasketInteractable.BasketState.Lowered)
                    {
                        stepHintText.text = "Step 2: Aim at Basket 01 [E] to lift basket";
                    }
                    else
                    {
                        stepHintText.text = "Step 2: Aim at Basket 01 [E] to load soaked noodles";
                    }
                    break;

                case NoodleBasketCookingController.NoodleCookState.Soaked:
                    if (!waterReady)
                    {
                        stepHintText.text = "Please fill hot water at Faucet [E] first";
                    }
                    else
                    {
                        stepHintText.text = "Step 3: Aim at Basket 01 [E] to lower into hot water";
                    }
                    break;

                case NoodleBasketCookingController.NoodleCookState.Cooking:
                    int sec = Mathf.FloorToInt(cookingController.CookElapsed);
                    int total = Mathf.RoundToInt(cookingController.CookDuration);
                    stepHintText.text = $"Cooking Noodles: {sec} / {total}s";
                    break;

                case NoodleBasketCookingController.NoodleCookState.Cooked:
                    if (cookingController.Basket != null &&
                        cookingController.Basket.CurrentState == NoodleBasketInteractable.BasketState.Lowered)
                    {
                        stepHintText.text = "Noodles Cooked! Aim at Basket 01 [E] to lift";
                    }
                    else
                    {
                        stepHintText.text = "Noodles Cooked & Lifted! Ready for next step";
                    }
                    break;
            }
        }
    }
}
