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
        [SerializeField] private Color freshWaterColor = new Color(0.62f, 0.82f, 0.94f, 1f);
        [SerializeField] private Color developingBrothColor = new Color(0.95f, 0.78f, 0.32f, 1f);
        [SerializeField] private Color readyBrothColor = new Color(0.90f, 0.68f, 0.22f, 1f);

        [SerializeField, Range(0.05f, 0.95f)] private float freshWaterAlpha = 0.78f;
        [SerializeField, Range(0.1f, 0.98f)] private float readyBrothAlpha = 0.88f;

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
        [SerializeField] private Material particleMaterial;
        [SerializeField] private Material oilDropletMaterial;
        [SerializeField] private float bubbleRate = 28f;
        [SerializeField] private float steamRate = 18f;

        [Header("Progress Thresholds")]
        [SerializeField, Range(0f, 1f)] private float heatingEndProgress = 0.22f;
        [SerializeField, Range(0f, 1f)] private float developingEndProgress = 0.7f;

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

            EnsureParticleMaterial(bubbleParticles, new Color(1f, 0.95f, 0.75f, 0.55f), 0.03f, 0.4f);
            EnsureParticleMaterial(steamParticles, new Color(0.95f, 0.97f, 1f, 0.35f), 0.14f, 1.4f);
            EnsureOilDroplets();
            SetOilVisibleCount(0);
            ApplyPhase(BrothVisualPhase.Hidden, 0f);
        }

        private void EnsureParticleMaterial(ParticleSystem ps, Color startColor, float startSize, float startLifetime)
        {
            if (ps == null) return;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                if (renderer.sharedMaterial == null)
                {
                    if (particleMaterial != null)
                    {
                        renderer.sharedMaterial = particleMaterial;
                    }
                    else
                    {
                        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
                        if (shader != null)
                        {
                            var mat = new Material(shader);
                            mat.SetColor("_BaseColor", Color.white);
                            renderer.material = mat;
                        }
                    }
                }
            }

            var main = ps.main;
            main.startColor = startColor;
            main.startSize = startSize;
            main.startSize3D = false;
            main.startLifetime = startLifetime;
            main.startSpeed = startSize > 0.05f ? 0.22f : 0.08f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = 256;
            main.gravityModifier = startSize > 0.05f ? -0.08f : -0.03f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.enabled = true;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = startSize > 0.05f ? 0.16f : 0.14f;
            shape.radiusThickness = 1f;

            // 强制刷新材质，避免缺材质变紫或完全看不见
            if (renderer != null && particleMaterial != null)
            {
                renderer.sharedMaterial = particleMaterial;
            }
        }

        /// <summary>把气泡/蒸汽锚到当前液面，避免粒子在槽外或原点空转。</summary>
        public void SnapEffectsToSurface(Vector3 surfaceWorldPos)
        {
            if (brothSurfaceRenderer)
            {
                _surfaceBaseLocalY = brothSurfaceRenderer.transform.localPosition.y;
                _hasSurfaceBase = true;
            }
            Vector3 bubblePos = surfaceWorldPos + Vector3.up * 0.01f;
            Vector3 steamPos = surfaceWorldPos + Vector3.up * 0.04f;
            if (bubbleParticles != null) bubbleParticles.transform.position = bubblePos;
            if (steamParticles != null) steamParticles.transform.position = steamPos;
            if (oilDropletRoot != null)
            {
                oilDropletRoot.position = surfaceWorldPos + Vector3.up * 0.002f;
            }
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
                oilDropletRoot.position = brothSurfaceRenderer.transform.position + Vector3.up * .006f;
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
                    bubbleT = 0.45f + t * 0.4f;
                    steamT = 0.45f + t * 0.4f;
                    break;
                }
                case BrothVisualPhase.StockDeveloping:
                {
                    float t = Mathf.InverseLerp(heatingEndProgress, developingEndProgress, progress01);
                    color = Color.Lerp(developingBrothColor, readyBrothColor, t);
                    alpha = Mathf.Lerp(Mathf.Lerp(freshWaterAlpha, readyBrothAlpha, 0.45f), readyBrothAlpha, t);
                    oilT = 0.25f + t * 0.55f;
                    bubbleT = 0.75f + t * 0.25f;
                    steamT = 0.75f + t * 0.25f;
                    break;
                }
                case BrothVisualPhase.StockReady:
                    color = readyBrothColor;
                    alpha = readyBrothAlpha;
                    oilT = 1f;
                    bubbleT = 0.55f;
                    steamT = 0.7f;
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
            Material oilMat = oilDropletMaterial;
            if (oilMat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader != null)
                {
                    oilMat = new Material(shader);
                    oilMat.SetColor(BaseColorId, oilColor);
                    oilMat.SetFloat("_Surface", 1f);
                    oilMat.SetFloat("_ZWrite", 0f);
                    oilMat.renderQueue = 3000;
                }
            }

            for (int i = 0; i < oilDropletCount; i++)
            {
                var droplet = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                droplet.name = $"OilDroplet_{i:00}";
                var col = droplet.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) Destroy(col);
                    else DestroyImmediate(col);
                }

                droplet.transform.SetParent(oilDropletRoot, false);

                float ang = (i / (float)Mathf.Max(1, oilDropletCount)) * Mathf.PI * 2f;
                float rad = oilSpawnRadius * (0.35f + (i % 5) * 0.12f);
                Vector3 offset = new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad * 0.75f);
                offset += new Vector3(((i * 37) % 10) * 0.002f, 0f, ((i * 53) % 10) * 0.002f);
                _oilLocalOffsets[i] = offset;
                droplet.transform.localPosition = offset;
                float s = Mathf.Lerp(oilScaleMin, oilScaleMax, (i % 4) / 3f);
                droplet.transform.localScale = new Vector3(s, 0.0012f, s);

                var rend = droplet.GetComponent<Renderer>();
                if (rend != null && oilMat != null)
                {
                    rend.sharedMaterial = oilMat;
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
