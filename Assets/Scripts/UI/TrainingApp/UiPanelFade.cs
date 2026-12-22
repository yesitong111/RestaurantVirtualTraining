using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>面板启用时短渐入。使用 unscaledDeltaTime，不冻结培训时间。</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UiPanelFade : MonoBehaviour
    {
        [SerializeField] private float duration = 0.18f;
        private CanvasGroup _group;
        private float _t;

        private void Awake() => _group = GetComponent<CanvasGroup>();

        private void OnEnable()
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();
            _t = 0f;
            if (_group != null) _group.alpha = 0f;
        }

        private void Update()
        {
            if (_group == null || _t >= duration) return;
            _t += Time.unscaledDeltaTime;
            _group.alpha = Mathf.Clamp01(_t / duration);
        }
    }
}
