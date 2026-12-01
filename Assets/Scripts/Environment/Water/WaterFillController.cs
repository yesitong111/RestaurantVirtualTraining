using System;
using UnityEngine;

namespace RestaurantVirtualTraining.Environment.Water
{
    /// <summary>
    /// 统一控制六个独立煮制孔水体（WaterVolume_01~06）与凹陷水槽主水面（TankWaterSurface）的水位升降。
    /// 补水时先充满六个内胆孔，随后平稳漫过孔口平面并充满凹陷水槽至目标高度（略高于网篮孔口，不溢出槽壁）。
    /// 不使用真实流体物理模拟，不影响 CookingWell、BasketAnchor 或 NoodleBasket。
    /// </summary>
    public class WaterFillController : MonoBehaviour
    {
        public enum WaterState
        {
            Empty,
            Filling,
            Ready
        }

        [Header("Water Visual Elements (6 Independent Wells + Basin Tank)")]
        [SerializeField] private Transform[] waterVolumes = new Transform[6];
        [SerializeField] private Transform[] waterSurfaces = new Transform[6];

        [Tooltip("凹陷煮面水槽主水面（漫过孔口平面后充满整个凹槽）")]
        [SerializeField] private Transform tankWaterSurface;

        [Header("Water Level Settings (Inspector Adjustable)")]
        [Tooltip("六个内胆孔内水柱从孔底到孔口平面的高度 (m)")]
        [SerializeField] private float wellFillHeight = 0.155f;

        [Tooltip("漫过孔口平面后，凹陷水槽内继续上升的水位高度 (m，默认约 16mm)")]
        [SerializeField] private float tankOverDeckHeight = 0.016f;

        [Tooltip("空水时的最小视觉高度偏移 (m)")]
        [SerializeField] private float minWaterHeight = 0.002f;

        [Tooltip("补水动画持续时间 (秒，用于视觉演示)")]
        [SerializeField] private float fillDuration = 4.0f;

        [Tooltip("排水重置动画持续时间 (秒)")]
        [SerializeField] private float drainDuration = 2.0f;

        [Tooltip("水面圆盘相对于水柱顶部的微小高度偏移 (m)")]
        [SerializeField] private float surfaceTopOffset = 0.001f;

        private Vector3[] _volumeBaseLocalPositions;
        private Vector3[] _volumeBaseLocalScales;
        private Vector3[] _surfaceBaseLocalPositions;
        private Vector3 _tankBaseLocalPosition;
        private Vector3 _tankBaseLocalScale;

        private WaterState _currentState = WaterState.Empty;
        private float _fillProgress;
        private bool _isDraining;

        /// <summary>当前水位状态（Empty / Filling / Ready）。</summary>
        public WaterState CurrentState => _currentState;

        /// <summary>当前水位进度（0 = 空，1 = 到达目标水位）。</summary>
        public float FillProgress => _fillProgress;

        /// <summary>是否正在排水。</summary>
        public bool IsDraining => _isDraining;

        /// <summary>状态变化事件（供水龙头自动停水、热水视觉及步骤引导订阅）。</summary>
        public event Action<WaterState> OnWaterStateChanged;

        private void Awake()
        {
            CacheInitialTransforms();
            ApplyWaterLevel(0f);
            SetState(WaterState.Empty);
        }

        private void Update()
        {
            if (_currentState == WaterState.Filling)
            {
                float speed = 1f / Mathf.Max(0.1f, fillDuration);
                _fillProgress = Mathf.MoveTowards(_fillProgress, 1f, Time.deltaTime * speed);
                ApplyWaterLevel(_fillProgress);

                if (_fillProgress >= 0.9999f)
                {
                    _fillProgress = 1f;
                    ApplyWaterLevel(1f);
                    SetState(WaterState.Ready);
                }
            }
            else if (_isDraining)
            {
                float speed = 1f / Mathf.Max(0.1f, drainDuration);
                _fillProgress = Mathf.MoveTowards(_fillProgress, 0f, Time.deltaTime * speed);
                ApplyWaterLevel(_fillProgress);

                if (_fillProgress <= 0.0001f)
                {
                    _fillProgress = 0f;
                    _isDraining = false;
                    ApplyWaterLevel(0f);
                    SetState(WaterState.Empty);
                }
            }
        }

        public void StartFilling()
        {
            if (_currentState == WaterState.Ready && _fillProgress >= 0.999f) return;
            _isDraining = false;
            SetState(WaterState.Filling);
        }

        public void StopFilling()
        {
            if (_currentState == WaterState.Filling)
            {
                SetState(_fillProgress >= 0.999f ? WaterState.Ready : WaterState.Empty);
            }
        }

        public void StartDraining()
        {
            if (_fillProgress <= 0.0001f)
            {
                _isDraining = false;
                SetState(WaterState.Empty);
                return;
            }

            _isDraining = true;
            SetState(WaterState.Empty);
        }

        public void SetWaterProgressImmediate(float progress01)
        {
            _isDraining = false;
            _fillProgress = Mathf.Clamp01(progress01);
            ApplyWaterLevel(_fillProgress);
            SetState(_fillProgress >= 0.999f ? WaterState.Ready : WaterState.Empty);
        }

        private void CacheInitialTransforms()
        {
            int count = Mathf.Max(waterVolumes != null ? waterVolumes.Length : 0,
                                  waterSurfaces != null ? waterSurfaces.Length : 0);

            _volumeBaseLocalPositions = new Vector3[count];
            _volumeBaseLocalScales = new Vector3[count];
            _surfaceBaseLocalPositions = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                if (waterVolumes != null && i < waterVolumes.Length && waterVolumes[i] != null)
                {
                    _volumeBaseLocalPositions[i] = waterVolumes[i].localPosition;
                    _volumeBaseLocalScales[i] = waterVolumes[i].localScale;
                }

                if (waterSurfaces != null && i < waterSurfaces.Length && waterSurfaces[i] != null)
                {
                    _surfaceBaseLocalPositions[i] = waterSurfaces[i].localPosition;
                }
            }

            if (tankWaterSurface != null)
            {
                _tankBaseLocalPosition = tankWaterSurface.localPosition;
                _tankBaseLocalScale = tankWaterSurface.localScale;
            }
        }

        private void ApplyWaterLevel(float progress)
        {
            if (_volumeBaseLocalPositions == null)
            {
                CacheInitialTransforms();
            }

            bool visible = progress > 0.002f;
            float totalRise = Mathf.Max(0.01f, wellFillHeight + tankOverDeckHeight);
            float wellPhaseEnd = wellFillHeight / totalRise; // ~0.90

            // 1. 六个内胆孔内水体高度（最多涨到孔口平面）
            float wellProgress = Mathf.Clamp01(progress / Mathf.Max(0.01f, wellPhaseEnd));
            float currentWellHeight = Mathf.Lerp(minWaterHeight, Mathf.Max(minWaterHeight, wellFillHeight), wellProgress);

            // 当主水槽水面已经漫过孔口时，隐藏单个孔的独立水面圆片避免双层透明重叠
            bool tankActive = progress > wellPhaseEnd + 0.005f;

            if (waterVolumes != null)
            {
                for (int i = 0; i < waterVolumes.Length; i++)
                {
                    Transform vol = waterVolumes[i];
                    if (vol == null) continue;

                    if (vol.gameObject.activeSelf != visible)
                    {
                        vol.gameObject.SetActive(visible);
                    }

                    Vector3 basePos = _volumeBaseLocalPositions[i];
                    Vector3 baseScale = _volumeBaseLocalScales[i];

                    vol.localPosition = new Vector3(basePos.x, basePos.y + currentWellHeight * 0.5f, basePos.z);
                    vol.localScale = new Vector3(baseScale.x, currentWellHeight * 0.5f, baseScale.z);
                }
            }

            if (waterSurfaces != null)
            {
                for (int i = 0; i < waterSurfaces.Length; i++)
                {
                    Transform surf = waterSurfaces[i];
                    if (surf == null) continue;

                    bool showWellSurface = visible && !tankActive;
                    if (surf.gameObject.activeSelf != showWellSurface)
                    {
                        surf.gameObject.SetActive(showWellSurface);
                    }

                    if (waterVolumes != null && i < waterVolumes.Length && surf.parent == waterVolumes[i])
                    {
                        surf.localPosition = new Vector3(0f, 1.0f + surfaceTopOffset / Mathf.Max(0.001f, currentWellHeight * 0.5f), 0f);
                    }
                    else
                    {
                        Vector3 basePos = _surfaceBaseLocalPositions[i];
                        surf.localPosition = new Vector3(basePos.x, basePos.y + currentWellHeight + surfaceTopOffset, basePos.z);
                    }
                }
            }

            // 2. 凹陷水槽主水面（漫过孔口平面后平滑升起，略高于网篮孔口、严格留在槽壁内）
            if (tankWaterSurface != null)
            {
                if (tankWaterSurface.gameObject.activeSelf != tankActive)
                {
                    tankWaterSurface.gameObject.SetActive(tankActive);
                }

                if (tankActive)
                {
                    float tankProgress = Mathf.Clamp01((progress - wellPhaseEnd) / Mathf.Max(0.01f, 1f - wellPhaseEnd));
                    float currentTankHeight = Mathf.Lerp(0.001f, tankOverDeckHeight, tankProgress);
                    tankWaterSurface.localPosition = new Vector3(
                        _tankBaseLocalPosition.x,
                        _tankBaseLocalPosition.y + currentTankHeight * 0.5f,
                        _tankBaseLocalPosition.z
                    );
                    tankWaterSurface.localScale = new Vector3(
                        _tankBaseLocalScale.x,
                        currentTankHeight,
                        _tankBaseLocalScale.z
                    );
                }
            }
        }

        private void SetState(WaterState newState)
        {
            if (_currentState == newState) return;
            _currentState = newState;
            OnWaterStateChanged?.Invoke(_currentState);
        }
    }
}
