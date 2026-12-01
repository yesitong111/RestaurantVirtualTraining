using UnityEngine;

namespace RestaurantVirtualTraining.Environment.Water
{
    /// <summary>
    /// 控制热水视觉效果（少量小气泡与清淡蒸汽），仅在水体到达合适水位后柔和开启，
    /// 均可通过开关控制，避免高密度白烟遮挡设备与网篮。
    /// </summary>
    public class HotWaterVisualController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WaterFillController waterFillController;
        [SerializeField] private ParticleSystem bubbleParticles;
        [SerializeField] private ParticleSystem steamParticles;

        [Header("Visual Toggles")]
        [SerializeField] private bool enableBubbles = true;
        [SerializeField] private bool enableSteam = true;

        [Tooltip("达到该水位进度后才显示热水气泡和蒸汽")]
        [SerializeField, Range(0.1f, 1.0f)] private float minProgressToShow = 0.65f;

        private bool _bubblesPlaying;
        private bool _steamPlaying;

        public bool EnableBubbles
        {
            get => enableBubbles;
            set => enableBubbles = value;
        }

        public bool EnableSteam
        {
            get => enableSteam;
            set => enableSteam = value;
        }

        private void Awake()
        {
            StopParticle(bubbleParticles);
            StopParticle(steamParticles);
        }

        private void Update()
        {
            bool hasEnoughWater = waterFillController != null &&
                                  !waterFillController.IsDraining &&
                                  waterFillController.FillProgress >= minProgressToShow;

            UpdateParticleState(bubbleParticles, hasEnoughWater && enableBubbles, ref _bubblesPlaying);
            UpdateParticleState(steamParticles, hasEnoughWater && enableSteam, ref _steamPlaying);
        }

        private void UpdateParticleState(ParticleSystem ps, bool shouldPlay, ref bool isPlaying)
        {
            if (ps == null) return;

            if (shouldPlay && !isPlaying)
            {
                ps.Play();
                isPlaying = true;
            }
            else if (!shouldPlay && isPlaying)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                isPlaying = false;
            }
        }

        private void StopParticle(ParticleSystem ps)
        {
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
