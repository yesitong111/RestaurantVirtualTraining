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
            bool showGuide = servingController.CanStartServing;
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

            if (servingController.IsServing)
            {
                return "Pouring Noodles...";
            }

            if (servingController.CanStartServing)
            {
                return "[E] Pour Cooked Noodles into Bowl";
            }

            if (servingController.HasServedInBowl)
            {
                return "Noodles Served  (Cook & Lift Basket 01 for Next)";
            }

            return "Cook & Lift Basket 01 First";
        }

        public bool CanInteract()
        {
            // 始终允许显示清晰状态提示，但仅在 CanStartServing 为 true 时执行倾倒
            return servingController != null && !servingController.IsServing;
        }

        public void Interact()
        {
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
