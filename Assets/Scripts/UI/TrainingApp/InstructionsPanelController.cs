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
            "• H 显示或隐藏训练指引　　暂停：Esc　　主菜单：结束训练或关闭说明后返回\n\n" +
            "【推荐流程（全流程联训 / 岗位考核）】\n" +
            "1. 鸡汤机：注水 → 放整鸡 → 香料盒装姜、蒜、大葱 → 合盖浸入 → 开火熬汤\n" +
            "2. 桌码或收银屏按 E 点单 → 后厨取票挂单。汤底工位：用汤勺取鸡汤 → 撕包倒料 → 切番茄、放配菜 → 放对应肉类 → 加热\n" +
            "3. 米线：补水装篮煮制 → 提篮 → 对准出餐碗按 E 装米线 → 再按 E 浇汤和配菜\n" +
            "4. 前厅服务：读碗下后厨联 → 比对吧台前台联 → 取筷勺 → 配餐送桌 → 顾客离店后收碗 → 回收餐具 → 擦桌\n\n" +
            "【番茄切配】\n" +
            "拿起完整番茄 → 放到切配台 → 切出两片→ 放入配菜容器。\n" +
            "未完成切配时，公共配菜不可加入。\n\n" +
            "【考核提示】\n" +
            "核单送餐与错票处置从出餐起计时。错票先退回，重新核对两联后再送餐。\n" +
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
