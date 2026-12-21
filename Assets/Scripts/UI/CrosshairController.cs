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
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private Color outlineColor = new Color(0.02f, 0.02f, 0.02f, 1f);

        private RectTransform _crosshairRoot;
        private bool _built;
        private static Sprite _whiteSprite;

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
            _crosshairRoot.sizeDelta = new Vector2(96f, 96f);
            crosshairImage.color = new Color(1f, 1f, 1f, 0f);
            crosshairImage.raycastTarget = false;
            crosshairImage.enabled = false;

            // 1920 参考分辨率下也要够粗，Game View 缩到 1280 后仍能看清十字。
            CreateBar("OutlineL", new Vector2(30f, 12f), new Vector2(-27f, 0f), outlineColor);
            CreateBar("OutlineR", new Vector2(30f, 12f), new Vector2(27f, 0f), outlineColor);
            CreateBar("OutlineU", new Vector2(12f, 30f), new Vector2(0f, 27f), outlineColor);
            CreateBar("OutlineD", new Vector2(12f, 30f), new Vector2(0f, -27f), outlineColor);
            CreateBar("ArmL", new Vector2(26f, 6f), new Vector2(-27f, 0f), normalColor);
            CreateBar("ArmR", new Vector2(26f, 6f), new Vector2(27f, 0f), normalColor);
            CreateBar("ArmU", new Vector2(6f, 26f), new Vector2(0f, 27f), normalColor);
            CreateBar("ArmD", new Vector2(6f, 26f), new Vector2(0f, -27f), normalColor);
            CreateBar("DotOutline", new Vector2(12f, 12f), Vector2.zero, outlineColor);
            CreateBar("Dot", new Vector2(6f, 6f), Vector2.zero, normalColor);
            _built = true;
        }

        private void CreateBar(string name, Vector2 size, Vector2 anchoredPos, Color color)
        {
            Transform existing = _crosshairRoot.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = _crosshairRoot.gameObject.layer;
            go.SetActive(true);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(_crosshairRoot, false);
            rt.SetAsLastSibling();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;

            Image image = go.GetComponent<Image>();
            image.sprite = WhiteSprite();
            image.type = Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            image.maskable = false;

            CanvasRenderer renderer = go.GetComponent<CanvasRenderer>();
            if (renderer != null)
            {
                renderer.cullTransparentMesh = false;
            }
        }

        private static Sprite WhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;

            Texture2D tex = Texture2D.whiteTexture;
            _whiteSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);
            _whiteSprite.name = "CrosshairWhite";
            return _whiteSprite;
        }
    }
}
