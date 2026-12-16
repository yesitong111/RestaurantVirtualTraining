using System.Collections;
using TMPro;
using UnityEngine;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// P3：汤勺/面篮视觉反馈层。只订阅现有状态机事件，不改逻辑、不用 timeScale。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainingStationFeelFeedback : MonoBehaviour
    {
        [SerializeField] private BrothPreparationController broth;
        [SerializeField] private NoodleBasketCookingController noodleCooking;
        [SerializeField] private NoodleServingController noodleServing;
        [SerializeField] private TMP_Text flashPrompt;
        [SerializeField] private float flashSeconds = 1.15f;
        [SerializeField] private float pulseSeconds = 0.35f;
        [SerializeField] private float pulseScale = 1.06f;

        [Header("Optional pulse targets")]
        [SerializeField] private Transform ladleVisual;
        [SerializeField] private Transform basketVisual;
        [SerializeField] private NoodleBasketInteractable basketInteractable;

        private Coroutine _flashCo;
        private BrothPreparationState _lastBrothState;

        private void Awake()
        {
            if (broth == null) broth = FindAnyObjectByType<BrothPreparationController>();
            if (noodleCooking == null) noodleCooking = FindAnyObjectByType<NoodleBasketCookingController>();
            if (noodleServing == null) noodleServing = FindAnyObjectByType<NoodleServingController>();
            if (flashPrompt == null)
            {
                var hud = GameObject.Find("TrainingUI_Canvas/Panel_TrainingHud/BottomBar/PromptText");
                if (hud != null) flashPrompt = hud.GetComponent<TMP_Text>();
            }

            if (ladleVisual == null)
            {
                var ladle = FindAnyObjectByType<BrothLadleController>();
                if (ladle != null) ladleVisual = ladle.transform;
            }

            if (basketInteractable == null)
                basketInteractable = FindAnyObjectByType<NoodleBasketInteractable>();
            if (basketVisual == null && basketInteractable != null)
                basketVisual = basketInteractable.transform;
        }

        private void OnEnable()
        {
            if (broth != null)
            {
                _lastBrothState = broth.State;
                broth.OnStateChanged += HandleBrothState;
                broth.OnBrothReady += HandleBrothReady;
            }
            if (noodleCooking != null)
            {
                noodleCooking.OnNoodleReady += HandleNoodleReady;
                noodleCooking.OnCookingCompleted += HandleNoodleCooked;
            }
            if (noodleServing != null)
                noodleServing.OnServingCompleted += HandleServingCompleted;
        }

        private void OnDisable()
        {
            if (broth != null)
            {
                broth.OnStateChanged -= HandleBrothState;
                broth.OnBrothReady -= HandleBrothReady;
            }
            if (noodleCooking != null)
            {
                noodleCooking.OnNoodleReady -= HandleNoodleReady;
                noodleCooking.OnCookingCompleted -= HandleNoodleCooked;
            }
            if (noodleServing != null)
                noodleServing.OnServingCompleted -= HandleServingCompleted;
        }

        private void HandleBrothState(BrothPreparationState state)
        {
            // Scoop → pour
            if (_lastBrothState == BrothPreparationState.AwaitStockScoop &&
                state == BrothPreparationState.AwaitStockPour)
            {
                Flash("汤勺已盛鸡汤 — 倒入汤锅", new Color(0.96f, 0.90f, 0.72f));
                Pulse(ladleVisual);
            }
            // Pour → seasoning
            if (_lastBrothState == BrothPreparationState.AwaitStockPour &&
                state == BrothPreparationState.AwaitSeasoning)
            {
                Flash("鸡汤已入锅 — 继续调味", new Color(0.85f, 0.95f, 0.88f));
                Pulse(ladleVisual);
            }
            _lastBrothState = state;
        }

        private void HandleBrothReady()
        {
            Flash("汤底完成", new Color(0.85f, 0.72f, 0.35f));
        }

        private void HandleNoodleReady()
        {
            Flash("米线已煮好 — 可以装碗", new Color(0.85f, 0.95f, 0.88f));
            Pulse(basketVisual);
            if (basketInteractable != null) basketInteractable.PlaySuccessPulse(0.9f);
        }

        private void HandleNoodleCooked()
        {
            Pulse(basketVisual);
            if (basketInteractable != null) basketInteractable.PlaySuccessPulse(0.55f);
        }

        private void HandleServingCompleted()
        {
            Flash("装碗完成", new Color(0.85f, 0.72f, 0.35f));
        }

        private void Flash(string message, Color color)
        {
            if (flashPrompt == null) return;
            if (_flashCo != null) StopCoroutine(_flashCo);
            _flashCo = StartCoroutine(FlashRoutine(message, color));
        }

        private IEnumerator FlashRoutine(string message, Color color)
        {
            var prev = flashPrompt.text;
            var prevColor = flashPrompt.color;
            flashPrompt.text = message;
            flashPrompt.color = color;
            // Unscaled time so UI still animates if anything else pauses — but we never set timeScale.
            float t = 0f;
            float dur = Mathf.Max(0.2f, flashSeconds);
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float a = 1f - Mathf.Clamp01(t / dur);
                var c = color;
                c.a = Mathf.Lerp(0.45f, 1f, a);
                flashPrompt.color = c;
                yield return null;
            }
            flashPrompt.text = prev;
            flashPrompt.color = prevColor;
            _flashCo = null;
        }

        private void Pulse(Transform target)
        {
            if (target == null) return;
            StartCoroutine(PulseRoutine(target));
        }

        private IEnumerator PulseRoutine(Transform target)
        {
            var baseScale = target.localScale;
            float t = 0f;
            float dur = Mathf.Max(0.1f, pulseSeconds);
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float s = Mathf.Lerp(pulseScale, 1f, u * u);
                target.localScale = baseScale * s;
                yield return null;
            }
            target.localScale = baseScale;
        }
    }
}
