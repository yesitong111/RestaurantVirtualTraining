using UnityEngine;
using TMPro;
using RestaurantVirtualTraining.Environment.Water;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;

namespace RestaurantVirtualTraining.UI
{
    /// <summary>
    /// 餐厅模拟/虚拟培训风格的右上角当前步骤轻引导提示：
    /// 复用原有 StepGuidePanel，自动联动补水、装米线、煮制计时与出餐倾倒装碗全流程。
    /// </summary>
    public class TrainingStepHintUI : MonoBehaviour
    {
        [SerializeField] private WaterFillController waterFillController;
        [SerializeField] private NoodleBasketCookingController cookingController;
        [SerializeField] private NoodleServingController servingController;
        [SerializeField] private TMP_Text stepHintText;

        private void Awake()
        {
            if (cookingController == null)
            {
                cookingController = FindAnyObjectByType<NoodleBasketCookingController>();
            }
            if (servingController == null)
            {
                servingController = FindAnyObjectByType<NoodleServingController>();
            }
        }

        private void Update()
        {
            RefreshHint();
        }

        private void RefreshHint()
        {
            if (stepHintText == null) return;

            if (servingController != null && servingController.IsServing)
            {
                stepHintText.text = "Pouring cooked noodles into serving bowl...";
                return;
            }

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
                        stepHintText.text = servingController != null && servingController.HasServedInBowl
                            ? "Served! Aim at Basket 01 [E] to lift for next portion"
                            : "Step 2: Aim at Basket 01 [E] to lift basket";
                    }
                    else
                    {
                        stepHintText.text = servingController != null && servingController.HasServedInBowl
                            ? "Served! Aim at Basket 01 [E] to load next soaked noodles"
                            : "Step 2: Aim at Basket 01 [E] to load soaked noodles";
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
                        stepHintText.text = servingController != null
                            ? "Step 4: Aim at Serving Bowl [E] to pour noodles"
                            : "Noodles Cooked & Lifted! Ready for next step";
                    }
                    break;
            }
        }
    }
}
