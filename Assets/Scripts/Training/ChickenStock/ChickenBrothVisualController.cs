using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 鸡汤视觉渐变：清水 → 加热浅黄 → 浅金黄鸡汤 + 油花/气泡/蒸汽。
    /// 仅通过 MaterialPropertyBlock 与轻量粒子驱动，不修改设备 Prefab Mesh。
    /// CookingProgress 由 PreparationControllerV2 统一提供。
    /// </summary>
    public class ChickenBrothVisualController : MonoBehaviour
    {
        public enum BrothVisualPhase
        {
            Hidden,
            FreshWater,
            Heating,
            StockDeveloping,
            StockReady
        }

        [Header("Broth Renderers")]
        [SerializeField] private Renderer brothVolumeRenderer;
        [SerializeField] private Renderer brothSurfaceRenderer;

        [Header("Colors (Inspector Tunable)")]
        [SerializeField] private Color freshWaterColor = new Color(0.78f, 0.86f, 0.90f, 1f);
        [SerializeField] private Color developingBrothColor = new Color(0.92f, 0.82f, 0.48f, 1f);
        [SerializeField] private Color readyBrothColor = new Color(0.86f, 0.72f, 0.35f, 1f);

        [SerializeField, Range(0.05f, 0.85f)] private float freshWaterAlpha = 0.28f;
        [SerializeField, Range(0.1f, 0.95f)] private float readyBrothAlpha = 0.55f;

        [Header("Oil Droplets")]
        [SerializeField] private Transform oilDropletRoot;
        [SerializeField] private int oilDropletCount = 10;
        [SerializeField] private float oilSpawnRadius = 0.16f;
        [SerializeField] private Color oilColor = new Color(0.95f, 0.78f, 0.28f, 0.65f);
        [SerializeField] private float oilScaleMin = 0.012f;
        [SerializeField] private float oilScaleMax = 0.028f;

        [Header("Motion / VFX")]
        [SerializeField] private float rippleIntensity = 0.0012f;
        [SerializeField] private float rippleSpeed = 4.2f;
        [SerializeField] private ParticleSystem bubbleParticles;
        [SerializeField] private ParticleSystem steamParticles;
        [SerializeField] private float bubbleRate = 14f;
        [SerializeField] private float steamRate = 6f;

        [Header("Progress Thresholds")]
        [SerializeField, Range(0f, 1f)] private float heatingEndProgress = 0.35f;
        [SerializeField, Range(0f, 1f)] private float developingEndProgress = 0.85f;

        private MaterialPropertyBlock _mpb;
        private Transform[] _oilDroplets;
        private Vector3[] _oilLocalOffsets;
        private float _surfaceBaseLocalY;
        private bool _hasSurfaceBase;
        private BrothVisualPhase _phase = BrothVisualPhase.Hidden;
        private float _cookingProgress;
        private bool _waterVisible;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public BrothVisualPhase Phase => _phase;
        public float CookingProgress => _cookingProgress;

        public Color FreshWaterColor => freshWaterColor;
        public Color ReadyBrothColor => readyBrothColor;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (brothSurfaceRenderer != null)
            {
                _surfaceBaseLocalY = brothSurfaceRenderer.transform.localPosition.y;
                _hasSurfaceBase = true;
            }

            EnsureOilDroplets();
            SetOilVisibleCount(0);
            ApplyPhase(BrothVisualPhase.Hidden, 0f);
        }

        public void ConfigureRenderers(Renderer volume, Renderer surface)
        {
            brothVolumeRenderer = volume;
            brothSurfaceRenderer = surface;
            if (brothSurfaceRenderer != null)
            {
                _surfaceBaseLocalY = brothSurfaceRenderer.transform.localPosition.y;
                _hasSurfaceBase = true;
            }
        }

        public void ConfigureParticles(ParticleSystem bubbles, ParticleSystem steam)
        {
            bubbleParticles = bubbles;
            steamParticles = steam;
        }

        public void SetWaterVisible(bool visible)
        {
            _waterVisible = visible;
            if (brothVolumeRenderer != null)
            {
                brothVolumeRenderer.gameObject.SetActive(visible);
            }

            if (brothSurfaceRenderer != null)
            {
                brothSurfaceRenderer.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                ApplyPhase(BrothVisualPhase.Hidden, 0f);
            }
        }

        /// <summary>清水阶段（加水完成至开始熬制前）。</summary>
        public void ApplyFreshWater()
        {
            if (!_waterVisible) SetWaterVisible(true);
            ApplyPhase(BrothVisualPhase.FreshWater, 0f);
        }

        /// <summary>由统一 CookingProgress(0~1) 驱动颜色/油花/气泡/蒸汽。</summary>
        public void ApplyCookingProgress(float progress01)
        {
            _cookingProgress = Mathf.Clamp01(progress01);
            if (!_waterVisible) SetWaterVisible(true);

            BrothVisualPhase phase;
            if (_cookingProgress <= 0.001f)
            {
                phase = BrothVisualPhase.FreshWater;
            }
            else if (_cookingProgress < heatingEndProgress)
            {
                phase = BrothVisualPhase.Heating;
            }
            else if (_cookingProgress < developingEndProgress)
            {
                phase = BrothVisualPhase.StockDeveloping;
            }
            else
            {
                phase = BrothVisualPhase.StockReady;
            }

            ApplyPhase(phase, _cookingProgress);
        }

        public void ApplyStockReady()
        {
            ApplyCookingProgress(1f);
            ApplyPhase(BrothVisualPhase.StockReady, 1f);
        }

        public void ResetVisuals()
        {
            _cookingProgress = 0f;
            SetOilVisibleCount(0);
            SetParticleRate(bubbleParticles, 0f, false);
            SetParticleRate(steamParticles, 0f, false);
            SetWaterVisible(false);
            ApplyPhase(BrothVisualPhase.Hidden, 0f);
        }

        private void LateUpdate()
        {
            if (!_waterVisible || brothSurfaceRenderer == null || !_hasSurfaceBase) return;
            if (_phase == BrothVisualPhase.Hidden || _phase == BrothVisualPhase.FreshWater) return;

            float amp = rippleIntensity * (_phase == BrothVisualPhase.StockReady ? 0.45f : 1f);
            float y = _surfaceBaseLocalY + Mathf.Sin(Time.time * rippleSpeed) * amp;
            Vector3 p = brothSurfaceRenderer.transform.localPosition;
            brothSurfaceRenderer.transform.localPosition = new Vector3(p.x, y, p.z);

            // 油花跟随液面高度
            if (oilDropletRoot != null)
            {
                Vector3 root = oilDropletRoot.localPosition;
                oilDropletRoot.localPosition = new Vector3(root.x, y + 0.0015f, root.z);
            }
        }

        private void ApplyPhase(BrothVisualPhase phase, float progress01)
        {
            _phase = phase;
            progress01 = Mathf.Clamp01(progress01);

            Color color;
            float alpha;
            float oilT;
            float bubbleT;
            float steamT;

            switch (phase)
            {
                case BrothVisualPhase.FreshWater:
                    color = freshWaterColor;
                    alpha = freshWaterAlpha;
                    oilT = 0f;
                    bubbleT = 0f;
                    steamT = 0f;
                    break;
                case BrothVisualPhase.Heating:
                {
                    float t = Mathf.InverseLerp(0f, heatingEndProgress, progress01);
                    color = Color.Lerp(freshWaterColor, developingBrothColor, t);
                    alpha = Mathf.Lerp(freshWaterAlpha, Mathf.Lerp(freshWaterAlpha, readyBrothAlpha, 0.45f), t);
                    oilT = t * 0.25f;
                    bubbleT = 0.25f + t * 0.35f;
                    steamT = 0.15f + t * 0.35f;
                    break;
                }
                case BrothVisualPhase.StockDeveloping:
                {
                    float t = Mathf.InverseLerp(heatingEndProgress, developingEndProgress, progress01);
                    color = Color.Lerp(developingBrothColor, readyBrothColor, t);
                    alpha = Mathf.Lerp(Mathf.Lerp(freshWaterAlpha, readyBrothAlpha, 0.45f), readyBrothAlpha, t);
                    oilT = 0.25f + t * 0.55f;
                    bubbleT = 0.6f + t * 0.3f;
                    steamT = 0.5f + t * 0.35f;
                    break;
                }
                case BrothVisualPhase.StockReady:
                    color = readyBrothColor;
                    alpha = readyBrothAlpha;
                    oilT = 1f;
                    bubbleT = 0.35f;
                    steamT = 0.4f;
                    break;
                default:
                    color = freshWaterColor;
                    alpha = 0f;
                    oilT = 0f;
                    bubbleT = 0f;
                    steamT = 0f;
                    break;
            }

            color.a = alpha;
            ApplyColor(brothVolumeRenderer, color);
            ApplyColor(brothSurfaceRenderer, color);

            int oilCount = Mathf.RoundToInt(oilDropletCount * oilT);
            SetOilVisibleCount(oilCount);
            SetParticleRate(bubbleParticles, bubbleRate * bubbleT, bubbleT > 0.05f);
            SetParticleRate(steamParticles, steamRate * steamT, steamT > 0.05f);
        }

        private void ApplyColor(Renderer rend, Color color)
        {
            if (rend == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            rend.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetColor(ColorId, color);
            rend.SetPropertyBlock(_mpb);
        }

        private void EnsureOilDroplets()
        {
            if (oilDropletRoot == null)
            {
                var go = new GameObject("OilDropletRoot");
                go.transform.SetParent(transform, false);
                if (brothSurfaceRenderer != null)
                {
                    go.transform.position = brothSurfaceRenderer.transform.position + Vector3.up * 0.002f;
                }

                oilDropletRoot = go.transform;
            }

            if (_oilDroplets != null && _oilDroplets.Length == oilDropletCount) return;

            // 清理旧油花
            for (int i = oilDropletRoot.childCount - 1; i >= 0; i--)
            {
                var child = oilDropletRoot.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            _oilDroplets = new Transform[oilDropletCount];
            _oilLocalOffsets = new Vector3[oilDropletCount];
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            for (int i = 0; i < oilDropletCount; i++)
            {
                var droplet = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                droplet.name = $"OilDroplet_{i:00}";
                Object.DestroyImmediate(droplet.GetComponent<Collider>());
                droplet.transform.SetParent(oilDropletRoot, false);

                float ang = (i / (float)Mathf.Max(1, oilDropletCount)) * Mathf.PI * 2f;
                float rad = oilSpawnRadius * (0.35f + (i % 5) * 0.12f);
                Vector3 offset = new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad * 0.75f);
                // 轻微抖动避免规则圆环
                offset += new Vector3(((i * 37) % 10) * 0.002f, 0f, ((i * 53) % 10) * 0.002f);
                _oilLocalOffsets[i] = offset;
                droplet.transform.localPosition = offset;
                float s = Mathf.Lerp(oilScaleMin, oilScaleMax, (i % 4) / 3f);
                droplet.transform.localScale = new Vector3(s, 0.0012f, s);

                var rend = droplet.GetComponent<Renderer>();
                if (rend != null && shader != null)
                {
                    var mat = new Material(shader);
                    mat.SetColor(BaseColorId, oilColor);
                    mat.SetFloat("_Surface", 1f);
                    rend.sharedMaterial = mat;
                }

                droplet.SetActive(false);
                _oilDroplets[i] = droplet.transform;
            }
        }

        private void SetOilVisibleCount(int count)
        {
            if (_oilDroplets == null) return;
            count = Mathf.Clamp(count, 0, _oilDroplets.Length);
            for (int i = 0; i < _oilDroplets.Length; i++)
            {
                if (_oilDroplets[i] == null) continue;
                bool on = i < count;
                if (_oilDroplets[i].gameObject.activeSelf != on)
                {
                    _oilDroplets[i].gameObject.SetActive(on);
                }
            }
        }

        private void SetParticleRate(ParticleSystem ps, float rate, bool play)
        {
            if (ps == null) return;
            var emission = ps.emission;
            emission.rateOverTime = Mathf.Max(0f, rate);
            if (play)
            {
                if (!ps.isPlaying) ps.Play();
            }
            else if (ps.isPlaying)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
