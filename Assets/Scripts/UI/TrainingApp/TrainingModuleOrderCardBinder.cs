using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.Training.BrothPreparation;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 将模块/订单 ScriptableObject 数据填入选择卡片文案（不改导航绑定）。
    /// </summary>
    public class TrainingModuleOrderCardBinder : MonoBehaviour
    {
        [System.Serializable]
        public class ModuleCardRefs
        {
            public TrainingModuleDefinition definition;
            public Button button;
            public TMP_Text title;
            public TMP_Text summary;
            public TMP_Text badge;
            public Image accent;
            public Image cardBackground;
        }

        [System.Serializable]
        public class OrderCardRefs
        {
            public Button button;
            public TMP_Text title;
            public TMP_Text meta;
            public TMP_Text summary;
            public Image accent;
            public Image cardBackground;
        }

        [SerializeField] private TrainingAppFlowController flow;
        [SerializeField] private ModuleCardRefs[] moduleCards;
        [SerializeField] private OrderCardRefs[] orderCards;
        [SerializeField] private TMP_Text orderPanelHint;

        private void Awake()
        {
            if (flow == null) flow = GetComponentInParent<TrainingAppFlowController>();
        }

        private void OnEnable()
        {
            if (flow != null)
            {
                flow.OnScreenChanged -= HandleScreen;
                flow.OnScreenChanged += HandleScreen;
            }
            RefreshAll();
        }

        private void OnDisable()
        {
            if (flow != null)
                flow.OnScreenChanged -= HandleScreen;
        }

        private void HandleScreen(TrainingUiScreen screen)
        {
            if (screen == TrainingUiScreen.ModuleSelect || screen == TrainingUiScreen.OrderSelect)
                RefreshAll();
        }

        public void Configure(TrainingAppFlowController appFlow, ModuleCardRefs[] modules, OrderCardRefs[] orders, TMP_Text hint)
        {
            flow = appFlow;
            moduleCards = modules;
            orderCards = orders;
            orderPanelHint = hint;
            RefreshAll();
        }

        public void RefreshAll()
        {
            RefreshModules();
            RefreshOrders();
        }

        public void RefreshModules()
        {
            if (moduleCards == null) return;
            foreach (var card in moduleCards)
            {
                if (card == null || card.definition == null) continue;
                var def = card.definition;
                if (card.title != null) card.title.text = def.DisplayName;
                if (card.summary != null) card.summary.text = def.Summary;
                if (card.badge != null) card.badge.text = def.Badge;
                if (card.accent != null) card.accent.color = def.AccentColor;
                if (card.cardBackground != null)
                {
                    var c = card.cardBackground.color;
                    card.cardBackground.color = new Color(0.16f, 0.14f, 0.12f, c.a > 0.1f ? c.a : 1f);
                }
            }
        }

        public void RefreshOrders()
        {
            var orders = flow != null ? flow.AvailableOrders : null;
            if (orderCards == null) return;

            for (int i = 0; i < orderCards.Length; i++)
            {
                var card = orderCards[i];
                if (card == null) continue;
                BrothOrderDefinition def = null;
                if (orders != null && i < orders.Length) def = orders[i];

                if (def == null)
                {
                    if (card.title != null) card.title.text = $"订单 {i + 1}";
                    if (card.meta != null) card.meta.text = string.Empty;
                    if (card.summary != null) card.summary.text = "未配置订单数据";
                    continue;
                }

                if (card.title != null) card.title.text = def.DisplayName;
                if (card.meta != null) card.meta.text = $"{def.FlavorLabel} · {def.MeatLabel}";
                if (card.summary != null) card.summary.text = def.InstructionText;
                if (card.cardBackground != null)
                {
                    var c = card.cardBackground.color;
                    card.cardBackground.color = new Color(0.16f, 0.14f, 0.12f, c.a > 0.1f ? c.a : 1f);
                }
            }

            if (orderPanelHint != null)
            {
                orderPanelHint.text = orders != null && orders.Length > 0
                    ? "三份标准订单来自 ScriptableObject，口味与肉类已关联，请按卡片说明完成汤底与装碗。"
                    : "尚未配置可用订单。";
            }
        }
    }
}
