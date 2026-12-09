using UnityEngine;
using TMPro;
using RestaurantVirtualTraining.Environment.Water;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;

namespace RestaurantVirtualTraining.UI
{
    /// <summary>
    /// 右上角当前步骤轻引导提示（中文）：联动补水、装米线、煮制计时与装碗。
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
                cookingController = FindAnyObjectByType<NoodleBasketCookingController>();
            if (servingController == null)
                servingController = FindAnyObjectByType<NoodleServingController>();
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
                stepHintText.text = "正在将熟米线倒入装碗区…";
                return;
            }

            bool waterReady = waterFillController != null &&
                              waterFillController.CurrentState == WaterFillController.WaterState.Ready;
            bool waterFilling = waterFillController != null &&
                                waterFillController.CurrentState == WaterFillController.WaterState.Filling;

            if (cookingController == null)
            {
                if (waterFilling) stepHintText.text = "热水箱注水中…";
                else if (!waterReady) stepHintText.text = "引导：对准水龙头按 [E] 注入热水";
                else stepHintText.text = "热水已就绪 ｜ 对准提篮把手按 [E] 提起/放下";
                return;
            }

            switch (cookingController.CookState)
            {
                case NoodleBasketCookingController.NoodleCookState.Empty:
                    if (waterFilling)
                        stepHintText.text = "热水箱注水中…";
                    else if (!waterReady)
                        stepHintText.text = "步骤 1：对准水龙头按 [E] 注满热水";
                    else if (cookingController.Basket != null &&
                             cookingController.Basket.CurrentState == NoodleBasketInteractable.BasketState.Lowered)
                    {
                        stepHintText.text = servingController != null && servingController.HasServedInBowl
                            ? "已装碗！对准 1 号提篮按 [E] 提起，准备下一份"
                            : "步骤 2：对准 1 号提篮按 [E] 提起";
                    }
                    else
                    {
                        stepHintText.text = servingController != null && servingController.HasServedInBowl
                            ? "已装碗！对准 1 号提篮按 [E] 装入下一份浸泡米线"
                            : "步骤 2：对准 1 号提篮按 [E] 装入浸泡米线";
                    }
                    break;

                case NoodleBasketCookingController.NoodleCookState.Soaked:
                    stepHintText.text = !waterReady
                        ? "请先在水龙头按 [E] 注满热水"
                        : "步骤 3：对准 1 号提篮按 [E] 放入热水煮制";
                    break;

                case NoodleBasketCookingController.NoodleCookState.Cooking:
                    int sec = Mathf.FloorToInt(cookingController.CookElapsed);
                    int total = Mathf.RoundToInt(cookingController.CookDuration);
                    stepHintText.text = $"米线煮制中：{sec} / {total} 秒";
                    break;

                case NoodleBasketCookingController.NoodleCookState.Cooked:
                    if (cookingController.Basket != null &&
                        cookingController.Basket.CurrentState == NoodleBasketInteractable.BasketState.Lowered)
                        stepHintText.text = "米线已熟！对准 1 号提篮按 [E] 提起";
                    else
                        stepHintText.text = servingController != null
                            ? "步骤 4：对准装碗区按 [E] 倒入米线"
                            : "米线已熟并提起，可进行下一步";
                    break;
            }
        }
    }
}
