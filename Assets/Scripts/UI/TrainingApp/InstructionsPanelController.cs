using UnityEngine;
using TMPro;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>操作说明面板：写入中文操作指引，可从主菜单进入。</summary>
    public class InstructionsPanelController : MonoBehaviour
    {
        [SerializeField] private TMP_Text bodyText;

        public const string InstructionsZh =
            "【操作总览】\n" +
            "• 移动：WASD　　视角：鼠标　　交互：对准高亮物体按 [E]\n" +
            "• 暂停：Esc　　主菜单：结束训练或关闭说明后返回\n\n" +
            "【推荐流程（全流程联训 / 岗位考核）】\n" +
            "1. 鸡汤机：投放整鸡与香料篮 → 加水 → 开火熬制 → StockReady\n" +
            "2. 汤底工位：用汤勺取鸡汤 → 选料包与肉类 → 番茄切配后加入公共配菜 → BrothReady\n" +
            "3. 米线：补水装篮煮制 → 升起网篮（NoodleReady）→ 对准出餐碗装碗（Served）\n" +
            "4. 订单完成：汤底 + 米线 + 装碗齐套后自动 OrderCompleted，再结算成绩\n\n" +
            "【番茄切配】\n" +
            "拿起完整番茄 → 放到切配台 → 切配（Prefab 切换为切丁）→ 放入配菜容器。\n" +
            "未完成切配时，公共配菜不可加入。\n\n" +
            "【考核提示】\n" +
            "不能仅点「结束」伪造完成；错误次数与流程正确性计入评分。\n" +
            "可先在「食材与设备认知」查看现有 Prefab 与工位说明，再开始实训。";

        private void Awake()
        {
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        public void Apply()
        {
            if (bodyText == null)
            {
                var card = transform.Find("InstructionsCard");
                if (card == null && transform.name == "Panel_Instructions")
                    card = transform.Find("InstructionsCard");
                if (card == null)
                {
                    var panel = GameObject.Find("Panel_Instructions");
                    if (panel != null) card = panel.transform.Find("InstructionsCard");
                }

                if (card != null)
                    bodyText = card.Find("Body")?.GetComponent<TMP_Text>();
                if (bodyText == null)
                    bodyText = GetComponentInChildren<TMP_Text>(true);
            }

            if (bodyText != null)
            {
                bodyText.text = InstructionsZh;
                bodyText.enableWordWrapping = true;
                bodyText.overflowMode = TextOverflowModes.Overflow;
            }
        }
    }
}
