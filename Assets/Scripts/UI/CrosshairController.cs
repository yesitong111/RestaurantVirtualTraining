using UnityEngine;
using RestaurantVirtualTraining.Player;

namespace RestaurantVirtualTraining.UI
{
    /// <summary>
    /// 控制第一人称中央准星与 ESC 鼠标释放提示面板的显示状态。
    /// </summary>
    public class CrosshairController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private UnityEngine.UI.Image crosshairImage;
        [SerializeField] private GameObject pauseHintPanel;

        [Header("Visual Settings")]
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.85f);

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<FirstPersonController>();
            }

            if (crosshairImage != null)
            {
                crosshairImage.color = normalColor;
            }
        }

        private void OnEnable()
        {
            if (playerController != null)
            {
                playerController.OnCursorLockChanged += HandleCursorLockChanged;
                HandleCursorLockChanged(playerController.IsCursorLocked);
            }
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.OnCursorLockChanged -= HandleCursorLockChanged;
            }
        }

        private void HandleCursorLockChanged(bool isLocked)
        {
            if (crosshairImage != null)
            {
                crosshairImage.enabled = isLocked;
            }

            if (pauseHintPanel != null)
            {
                pauseHintPanel.SetActive(!isLocked);
            }
        }
    }
}
