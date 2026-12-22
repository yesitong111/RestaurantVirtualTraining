using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>按钮悬停与按下的轻微缩放，不改业务点击。</summary>
    public class UiButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.03f;
        [SerializeField] private float pressScale = 0.97f;
        [SerializeField] private float speed = 14f;

        private Vector3 _base = Vector3.one;
        private float _target = 1f;
        private Button _button;

        private void Awake()
        {
            _base = transform.localScale;
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _target = 1f;
            transform.localScale = _base;
        }

        private void Update()
        {
            float current = transform.localScale.x / Mathf.Max(0.001f, _base.x);
            float next = Mathf.Lerp(current, _target, Time.unscaledDeltaTime * speed);
            transform.localScale = _base * next;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _target = hoverScale;
        }

        public void OnPointerExit(PointerEventData eventData) => _target = 1f;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _target = pressScale;
        }

        public void OnPointerUp(PointerEventData eventData) => _target = hoverScale;
    }
}
