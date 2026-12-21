using UnityEngine;
using UnityEngine.UI;
using RestaurantVirtualTraining.Player;

namespace RestaurantVirtualTraining.UI
{
    /// <summary>
    /// 控制第一人称中央准星与 ESC 鼠标释放提示面板的显示状态。
    /// 准星单独挂在最前 Overlay Canvas 上，避免旧 HUD 缩放后在浅色玻璃上看不清。
    /// </summary>
    public class CrosshairController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Image crosshairImage;
        [SerializeField] private GameObject pauseHintPanel;

        private RectTransform _overlayRoot;
        private Canvas _overlayCanvas;
        private bool _built;
        private static Sprite _whiteSprite;

        private static readonly Color FillColor = new Color(0.12f, 1f, 0.08f, 1f);
        private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 1f);

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<FirstPersonController>();
            }

            HideLegacyCrosshair();
            BuildOverlayCrosshair();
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

        private void LateUpdate()
        {
            RefreshOverlayVisible();
        }

        private void HandleCursorLockChanged(bool isLocked)
        {
            RefreshOverlayVisible();

            if (pauseHintPanel != null)
            {
                bool gameplay = playerController == null || playerController.GameplayEnabled;
                pauseHintPanel.SetActive(!isLocked && gameplay);
            }
        }

        private void RefreshOverlayVisible()
        {
            if (_overlayRoot == null) return;

            bool locked = playerController != null && playerController.IsCursorLocked;
            bool gameplay = playerController == null || playerController.GameplayEnabled;
            bool legacyAllowed = crosshairImage == null || crosshairImage.gameObject.activeInHierarchy;
            _overlayRoot.gameObject.SetActive(locked && gameplay && legacyAllowed);
        }

        private void HideLegacyCrosshair()
        {
            if (crosshairImage == null) return;
            crosshairImage.enabled = false;
            crosshairImage.raycastTarget = false;
            for (int i = 0; i < crosshairImage.transform.childCount; i++)
            {
                crosshairImage.transform.GetChild(i).gameObject.SetActive(false);
            }
        }

        private void BuildOverlayCrosshair()
        {
            if (_built) return;

            GameObject canvasGo = new GameObject("CrosshairOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.layer = gameObject.layer;
            _overlayCanvas = canvasGo.GetComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 5000;
            _overlayCanvas.pixelPerfect = false;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            scaler.referencePixelsPerUnit = 100f;

            GameObject rootGo = new GameObject("VisibleCrosshair", typeof(RectTransform));
            rootGo.layer = canvasGo.layer;
            _overlayRoot = rootGo.GetComponent<RectTransform>();
            _overlayRoot.SetParent(canvasGo.transform, false);
            _overlayRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _overlayRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _overlayRoot.pivot = new Vector2(0.5f, 0.5f);
            _overlayRoot.anchoredPosition = Vector2.zero;
            _overlayRoot.sizeDelta = new Vector2(48f, 48f);
            _overlayRoot.localScale = Vector3.one;

            // 常见第一人称尺寸：细线、中间留空，黑边保证浅色玻璃上仍能看清，不挡工位。
            CreateBar("OutlineL", new Vector2(14f, 4f), new Vector2(-12f, 0f), OutlineColor);
            CreateBar("OutlineR", new Vector2(14f, 4f), new Vector2(12f, 0f), OutlineColor);
            CreateBar("OutlineU", new Vector2(4f, 14f), new Vector2(0f, 12f), OutlineColor);
            CreateBar("OutlineD", new Vector2(4f, 14f), new Vector2(0f, -12f), OutlineColor);
            CreateBar("ArmL", new Vector2(12f, 2f), new Vector2(-12f, 0f), FillColor);
            CreateBar("ArmR", new Vector2(12f, 2f), new Vector2(12f, 0f), FillColor);
            CreateBar("ArmU", new Vector2(2f, 12f), new Vector2(0f, 12f), FillColor);
            CreateBar("ArmD", new Vector2(2f, 12f), new Vector2(0f, -12f), FillColor);

            _built = true;
            RefreshOverlayVisible();
        }

        private void CreateBar(string name, Vector2 size, Vector2 anchoredPos, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = _overlayRoot.gameObject.layer;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(_overlayRoot, false);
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
