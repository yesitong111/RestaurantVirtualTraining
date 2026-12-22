using TMPro;
using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 把 HUD 上的枚举状态收成中文。不改流程控制器的数据来源。
    /// </summary>
    public class UiHudCopyV2 : MonoBehaviour
    {
        [SerializeField] private TMP_Text taskText;
        [SerializeField] private TMP_Text stepText;
        [SerializeField] private TMP_Text promptText;

        private void LateUpdate()
        {
            Rewrite(taskText);
            Rewrite(stepText);
            Rewrite(promptText);
        }

        private static void Rewrite(TMP_Text text)
        {
            if (text == null || string.IsNullOrEmpty(text.text)) return;
            string next = text.text;
            next = ReplaceToken(next, "AromaticsPrepared", "香料已备");
            next = ReplaceToken(next, "AromaticsPlaced", "香料篮已入槽");
            next = ReplaceToken(next, "SimmerModeSelected", "已选文火");
            next = ReplaceToken(next, "ChickenLoaded", "已装鸡");
            next = ReplaceToken(next, "WaterFilled", "已注水");
            next = ReplaceToken(next, "StockReady", "鸡汤就绪");
            next = ReplaceToken(next, "PowerOn", "已通电");
            next = ReplaceToken(next, "Cooking", "加工中");
            next = ReplaceToken(next, "Soaked", "已泡发");
            next = ReplaceToken(next, "Cooked", "已煮熟");
            next = ReplaceToken(next, "Empty", "待开始");
            next = next.Replace("OrderCompleted", "已完成");
            if (next != text.text) text.text = next;
        }

        private static string ReplaceToken(string source, string token, string chinese)
        {
            return source.Replace(token, chinese);
        }
    }
}
