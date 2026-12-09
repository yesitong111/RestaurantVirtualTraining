using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 订单显示与三个测试订单切换。数据来自 BrothOrderDefinition，不在按钮里硬编码业务判断。
    /// </summary>
    public class BrothOrderPanelUI : MonoBehaviour
    {
        [SerializeField] private BrothPreparationController controller;
        [SerializeField] private TMP_Text orderTitleText;
        [SerializeField] private TMP_Text orderDetailText;
        [SerializeField] private Button[] orderButtons;

        public void Configure(BrothPreparationController prep, TMP_Text title, TMP_Text detail, Button[] buttons)
        {
            controller = prep;
            orderTitleText = title;
            orderDetailText = detail;
            orderButtons = buttons;
            WireButtons();
            Refresh();
        }

        private void OnEnable()
        {
            if (controller == null) controller = FindAnyObjectByType<BrothPreparationController>();
            if (controller != null)
            {
                controller.OnOrderChanged += Refresh;
                controller.OnTrainingReset += Refresh;
                controller.OnStateChanged += _ => Refresh();
            }

            WireButtons();
            Refresh();
        }

        private void OnDisable()
        {
            if (controller == null) return;
            controller.OnOrderChanged -= Refresh;
            controller.OnTrainingReset -= Refresh;
        }

        private void WireButtons()
        {
            if (orderButtons == null) return;
            for (int i = 0; i < orderButtons.Length; i++)
            {
                int index = i;
                var btn = orderButtons[i];
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    controller?.TrySelectOrderIndex(index);
                    Refresh();
                });
            }
        }

        private void Refresh()
        {
            if (controller == null || controller.ActiveOrder == null) return;
            var order = controller.ActiveOrder;
            if (orderTitleText != null) orderTitleText.text = $"订单：{order.DisplayName}";
            if (orderDetailText != null)
            {
                orderDetailText.text =
                    $"{order.InstructionText}\n要求：{order.FlavorLabel}料包 + 公共配菜 + {order.MeatLabel}";
            }
        }
    }
}
