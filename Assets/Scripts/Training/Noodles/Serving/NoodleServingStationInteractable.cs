using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.Noodles.Serving
{
    /// <summary>
    /// 出餐碗交互入口，复用项目通用 IInteractable。
    /// 当第一只网篮煮熟并提起时，对准出餐碗按 E 触发完整转移与倾倒装碗动画。
    /// </summary>
    public class NoodleServingStationInteractable : MonoBehaviour, IInteractable
    {
        [Header("Identity")]
        [SerializeField] private string displayName = "Serving Bowl";

        [Header("References")]
        [SerializeField] private NoodleServingController servingController;

        [Header("Optional Guide Marker")]
        [SerializeField] private Transform guideMarker;
        [SerializeField] private float pulseSpeed = 2.8f;
        [SerializeField] private float pulseAmp = 0.14f;

        private bool _isFocused;
        private Vector3 _markerBaseScale = Vector3.one;

        private void Awake()
        {
            if (servingController == null)
            {
                servingController = GetComponentInParent<NoodleServingController>();
            }

            if (guideMarker != null)
            {
                _markerBaseScale = guideMarker.localScale;
                guideMarker.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (guideMarker == null || servingController == null) return;

            // 仅在第一只网篮已煮熟并提起、等待倾倒装碗时亮起柔和引导标
            bool showGuide = servingController.CanStartServing || servingController.CanPourSoup;
            if (guideMarker.gameObject.activeSelf != showGuide)
            {
                guideMarker.gameObject.SetActive(showGuide);
            }

            if (showGuide)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    guideMarker.rotation = Quaternion.LookRotation(guideMarker.position - mainCam.transform.position);
                }
                float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmp;
                float focusMul = _isFocused ? 1.3f : 1f;
                guideMarker.localScale = _markerBaseScale * (pulse * focusMul);
            }
        }

        public string GetTargetName()
        {
            return displayName;
        }

        public string GetInteractionPrompt()
        {
            if (servingController == null) return string.Empty;

            if (servingController.CanPourSoup) return "[E] 将左炉汤底和配菜倒入米线碗";
            if (servingController.PouringSoup) return "正在浇汤…";
            if (servingController.IsServing)
            {
                return "米线装碗中…";
            }

            if (servingController.CanStartServing)
            {
                return "[E] 熟米线装碗";
            }

            if (servingController.HasServedInBowl)
            {
                return "装碗完成";
            }

            return "请先煮熟米线并提篮";
        }

        public bool CanInteract()
        {
            // 始终允许显示清晰状态提示，但仅在 CanStartServing 为 true 时执行倾倒
            return servingController != null && !servingController.IsServing;
        }

        public void Interact()
        {
            if (servingController && servingController.PourSoup()) return;
            if (servingController != null && servingController.CanStartServing)
            {
                servingController.StartServing();
            }
        }

        public void OnFocusEnter()
        {
            _isFocused = true;
        }

        public void OnFocusExit()
        {
            _isFocused = false;
        }
    }
}
