using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 产品化按钮状态：Normal / Hover / Pressed / Selected / Disabled / Focused。
    /// 只改视觉，不改点击业务。
    /// </summary>
    public class UiButtonStateV2 : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField] private float hoverScale = 1.02f;
        [SerializeField] private float pressScale = 0.98f;
        [SerializeField] private float hoverLift = 2f;
        [SerializeField] private float speed = 16f;

        private Button _button;
        private Image _image;
        private RectTransform _rect;
        private RectTransform _icon;
        private Outline _outline;
        private Vector2 _basePos;
        private Vector3 _baseScale = Vector3.one;
        private Color _baseColor = Color.white;
        private bool _hover;
        private bool _pressed;
        private bool _focused;
        private float _scale = 1f;
        private float _lift;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _image = GetComponent<Image>();
            _rect = transform as RectTransform;
            _outline = GetComponent<Outline>();
            var icon = transform.Find("Icon");
            _icon = icon as RectTransform;
            if (_image != null) _baseColor = _image.color;
            if (_rect != null) _basePos = _rect.anchoredPosition;
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            _hover = false;
            _pressed = false;
            _focused = false;
            _scale = 1f;
            _lift = 0f;
            if (_rect != null) _rect.anchoredPosition = _basePos;
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            bool disabled = _button != null && !_button.interactable;
            float targetScale = 1f;
            float targetLift = 0f;
            Color target = _baseColor;

            if (disabled)
            {
                target.a = _baseColor.a * 0.45f;
            }
            else if (_pressed)
            {
                targetScale = pressScale;
                targetLift = -1f;
                target = Color.Lerp(_baseColor, Color.black, 0.12f);
                target.a = _baseColor.a;
            }
            else if (_hover)
            {
                targetScale = hoverScale;
                targetLift = hoverLift;
                target = Color.Lerp(_baseColor, Color.white, 0.12f);
                target.a = _baseColor.a;
            }

            float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
            _scale = Mathf.Lerp(_scale, targetScale, t);
            _lift = Mathf.Lerp(_lift, targetLift, t);
            transform.localScale = _baseScale * _scale;
            if (_rect != null)
                _rect.anchoredPosition = _basePos + new Vector2(0f, _lift);
            if (_image != null)
                _image.color = Color.Lerp(_image.color, target, t);
            if (_icon != null)
            {
                float iconScale = (!disabled && _hover && !_pressed) ? 1.06f : 1f;
                _icon.localScale = Vector3.Lerp(_icon.localScale, Vector3.one * iconScale, t);
            }

            bool showFocus = !disabled && (_focused || (_button != null && EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject == gameObject));
            if (_outline != null)
                _outline.enabled = showFocus;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _hover = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            _pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData) => _pressed = false;

        public void OnSelect(BaseEventData eventData) => _focused = true;

        public void OnDeselect(BaseEventData eventData) => _focused = false;
    }
}
