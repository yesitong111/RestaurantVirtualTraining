using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Environment.Water
{
    /// <summary>
    /// 煮面炉水龙头交互组件，实现通用 IInteractable。
    /// 具备餐厅模拟游戏风格的世界空间引导提示标（空水时轻柔呼吸引导，聚焦时放大高亮，水满后自动隐藏）。
    /// </summary>
    public class FaucetWaterInteractable : MonoBehaviour, IInteractable
    {
        [Header("Identity")]
        [SerializeField] private string displayName = "煮面炉水龙头";

        [Header("References")]
        [SerializeField] private WaterFillController waterFillController;

        [Tooltip("水流视觉对象（FaucetWaterStream）")]
        [SerializeField] private GameObject faucetWaterStream;

        [Tooltip("可选：水流粒子系统")]
        [SerializeField] private ParticleSystem streamParticles;

        [Header("Game-Style Interaction Cue")]
        [Tooltip("水龙头旁的世界空间引导/聚焦提示标（空水时轻柔呼吸提示玩家操作，聚焦时高亮放大）")]
        [SerializeField] private Transform guideMarker;

        [SerializeField] private float idlePulseSpeed = 2.6f;
        [SerializeField] private float idlePulseAmp = 0.14f;
        [SerializeField] private float focusedScaleMultiplier = 1.35f;

        private bool _isFaucetOpen;
        private bool _isFocused;
        private Vector3 _markerBaseScale = Vector3.one;

        /// <summary>水龙头当前是否处于出水状态。</summary>
        public bool IsFaucetOpen => _isFaucetOpen;

        private void Awake()
        {
            SetStreamVisual(false);
            if (guideMarker != null)
            {
                _markerBaseScale = guideMarker.localScale;
            }
        }

        private void OnEnable()
        {
            if (waterFillController != null)
            {
                waterFillController.OnWaterStateChanged += HandleWaterStateChanged;
                HandleWaterStateChanged(waterFillController.CurrentState);
            }
        }

        private void OnDisable()
        {
            if (waterFillController != null)
            {
                waterFillController.OnWaterStateChanged -= HandleWaterStateChanged;
                waterFillController.StopFilling();
                CloseFaucetVisualOnly();
            }
        }

        private void Update()
        {
            UpdateGuideMarkerVisual();
        }

        private void UpdateGuideMarkerVisual()
        {
            if (guideMarker == null) return;

            bool needsFill = waterFillController == null ||
                             (waterFillController.CurrentState == WaterFillController.WaterState.Empty && !waterFillController.IsDraining);

            // 空水待操作时显示柔和引导标；或玩家准星聚焦到水龙头时显示高亮反馈；水满且未聚焦时隐藏
            bool showMarker = needsFill || _isFocused;
            if (guideMarker.gameObject.activeSelf != showMarker)
            {
                guideMarker.gameObject.SetActive(showMarker);
            }

            if (showMarker)
            {
                // 面向主摄像机（Billboard 效果，类似餐厅模拟游戏的世界空间操作提示标）
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    guideMarker.rotation = Quaternion.LookRotation(guideMarker.position - mainCam.transform.position);
                }

                float pulse = 1f + Mathf.Sin(Time.time * idlePulseSpeed) * idlePulseAmp;
                float focusMul = _isFocused ? focusedScaleMultiplier : 1f;
                guideMarker.localScale = _markerBaseScale * (pulse * focusMul);
            }
        }

        private void HandleWaterStateChanged(WaterFillController.WaterState state)
        {
            _isFaucetOpen = state == WaterFillController.WaterState.Filling;
            SetStreamVisual(_isFaucetOpen);
        }

        public string GetTargetName()
        {
            return displayName;
        }

        public string GetInteractionPrompt()
        {
            if (waterFillController == null)
            {
                return _isFaucetOpen ? "[E] 关闭水龙头" : "[E] 打开水龙头";
            }

            if (_isFaucetOpen || waterFillController.CurrentState == WaterFillController.WaterState.Filling)
            {
                return "[E] 关闭水龙头";
            }

            if (waterFillController.CurrentState == WaterFillController.WaterState.Ready)
            {
                return "水位已满，已自动关水";
            }

            return "[E] 打开水龙头补水";
        }

        public bool CanInteract()
        {
            if (waterFillController != null && waterFillController.IsDraining)
            {
                return false;
            }
            return true;
        }

        public void Interact()
        {
            if (!CanInteract()) return;

            if (waterFillController == null)
            {
                _isFaucetOpen = !_isFaucetOpen;
                SetStreamVisual(_isFaucetOpen);
                return;
            }

            if (_isFaucetOpen || waterFillController.CurrentState == WaterFillController.WaterState.Filling)
            {
                _isFaucetOpen = false;
                SetStreamVisual(false);
                waterFillController.StopFilling();
                return;
            }

            if (waterFillController.CurrentState == WaterFillController.WaterState.Ready)
            {
                _isFaucetOpen = false;
                SetStreamVisual(false);
                // 排水由训练重置或排水阀负责，满水后不能用进水龙头排空。
                return;
            }

            _isFaucetOpen = true;
            SetStreamVisual(true);
            waterFillController.StartFilling();
        }

        public void OnFocusEnter()
        {
            _isFocused = true;
        }

        public void OnFocusExit()
        {
            _isFocused = false;
        }

        private void CloseFaucetVisualOnly()
        {
            _isFaucetOpen = false;
            SetStreamVisual(false);
        }

        private void SetStreamVisual(bool active)
        {
            if (faucetWaterStream != null)
            {
                faucetWaterStream.SetActive(active);
            }

            if (streamParticles != null)
            {
                if (active) streamParticles.Play();
                else streamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
