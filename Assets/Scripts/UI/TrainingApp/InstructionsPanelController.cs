using UnityEngine;
using TMPro;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>操作说明面板：写入中文操作指引，可从主菜单进入。</summary>
    public class InstructionsPanelController : MonoBehaviour
    {
        [SerializeField] private TMP_Text bodyText;

        private const string Workflow =
            "<b>后厨制作</b>\n" +
            "鸡汤机注水后放入整鸡，装好姜、蒜和大葱，盖好香料盒并浸入汤槽，再开火熬汤。\n\n" +
            "<b>接单与配餐</b>\n" +
            "在桌码或收银屏按 E 点单，后厨取票挂单。按单舀汤、加料包和配菜，放入肉类后加热。番茄需先切两片放入配菜容器。\n" +
            "补水装篮，煮好米线后提篮。对准出餐碗按 E 装米线，再按 E 浇汤和配菜。\n\n" +
            "<b>前厅服务</b>\n" +
            "核对碗下的后厨联与吧台前台联。配齐筷勺后送到对应餐桌。顾客离开后收碗、回收餐具并擦桌。\n\n" +
            "<b>限时考核</b>\n" +
            "核单送餐与错票处置从出餐开始计时。错票先退回，更换后重新核对。提前结束不会自动通过。";

        public const string InstructionsZh =
            "WASD 移动    鼠标转动视角    E 交互    H 切换指引    Esc 暂停\n\n" + Workflow;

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
                bodyText.text = bodyText.transform.parent.Find("Keys") ? Workflow : InstructionsZh;
                bodyText.enableWordWrapping = true;
                bodyText.overflowMode = TextOverflowModes.Overflow;
            }
        }
    }
}
