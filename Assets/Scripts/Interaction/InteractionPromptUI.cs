using UnityEngine;
using TMPro;

namespace RestaurantVirtualTraining.Interaction
{
    /// <summary>
    /// 控制 HUD 中的交互提示面板（显示目标名称与操作提示，未瞄准或暂停时隐藏）。
    /// </summary>
    public class InteractionPromptUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text targetNameText;
        [SerializeField] private TMP_Text promptActionText;

        private void Awake()
        {
            Hide();
        }

        /// <summary>显示交互提示。</summary>
        public void Show(string targetName, string actionPrompt)
        {
            if (promptRoot != null && !promptRoot.activeSelf)
            {
                promptRoot.SetActive(true);
            }

            if (targetNameText != null)
            {
                targetNameText.text = targetName;
            }

            if (promptActionText != null)
            {
                promptActionText.text = actionPrompt;
            }
        }

        /// <summary>隐藏交互提示。</summary>
        public void Hide()
        {
            if (promptRoot != null && promptRoot.activeSelf)
            {
                promptRoot.SetActive(false);
            }
        }
    }
}
