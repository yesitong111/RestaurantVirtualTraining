using UnityEngine;
using UnityEngine.UI;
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
        [SerializeField] private Image crosshairImage;
        [SerializeField] private GameObject pauseHintPanel;

        [Header("Visual Settings")]
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.95f);
        [SerializeField] private Color outlineColor = new Color(0.05f, 0.06f, 0.07f, 0.92f);

        private RectTransform _crosshairRoot;
        private bool _built;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<FirstPersonController>();
            }

            BuildVisibleCrosshair();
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
            if (_crosshairRoot != null)
            {
                _crosshairRoot.gameObject.SetActive(isLocked);
            }
            else if (crosshairImage != null)
            {
                crosshairImage.enabled = isLocked;
            }

            if (pauseHintPanel != null)
            {
                pauseHintPanel.SetActive(!isLocked);
            }
        }

        private void BuildVisibleCrosshair()
        {
            if (_built) return;
            if (crosshairImage == null) return;

            _crosshairRoot = crosshairImage.rectTransform;
            _crosshairRoot.sizeDelta = new Vector2(22f, 22f);
            crosshairImage.color = new Color(1f, 1f, 1f, 0f);
            crosshairImage.raycastTarget = false;
            crosshairImage.enabled = true;

            CreateBar("OutlineH", new Vector2(18f, 4f), outlineColor);
            CreateBar("OutlineV", new Vector2(4f, 18f), outlineColor);
            CreateBar("ArmH", new Vector2(16f, 2f), normalColor);
            CreateBar("ArmV", new Vector2(2f, 16f), normalColor);
            CreateBar("Dot", new Vector2(3f, 3f), normalColor);
            _built = true;
        }

        private void CreateBar(string name, Vector2 size, Color color)
        {
            Transform existing = _crosshairRoot.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = _crosshairRoot.gameObject.layer;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(_crosshairRoot, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;

            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.sprite = null;
        }
    }
}
