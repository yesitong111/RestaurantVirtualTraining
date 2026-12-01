using UnityEngine;

namespace RestaurantVirtualTraining.Environment.Water
{
    /// <summary>
    /// 控制六个水面的轻微波纹与微幅扰动动画，可通过 Inspector 开关启用或关闭。
    /// </summary>
    public class WaterSurfaceController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Renderer[] waterSurfaceRenderers = new Renderer[6];

        [Header("Ripple Animation Settings")]
        [SerializeField] private bool enableRipple = true;
        [SerializeField, Range(0f, 1f)] private float rippleStrength = 0.35f;
        [SerializeField, Range(0f, 4f)] private float rippleSpeed = 1.25f;

        private static readonly int RippleStrengthId = Shader.PropertyToID("_RippleStrength");
        private static readonly int RippleSpeedId = Shader.PropertyToID("_RippleSpeed");

        private MaterialPropertyBlock _mpb;

        public bool EnableRipple
        {
            get => enableRipple;
            set
            {
                enableRipple = value;
                ApplySettings();
            }
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            ApplySettings();
        }

        private void OnValidate()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            ApplySettings();
        }

        private void ApplySettings()
        {
            if (waterSurfaceRenderers == null) return;

            float strength = enableRipple ? rippleStrength : 0f;
            float speed = enableRipple ? rippleSpeed : 0f;

            for (int i = 0; i < waterSurfaceRenderers.Length; i++)
            {
                Renderer r = waterSurfaceRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(RippleStrengthId, strength);
                _mpb.SetFloat(RippleSpeedId, speed);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
