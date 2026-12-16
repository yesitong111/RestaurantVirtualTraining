using System.Collections;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 方便面式料包撕口动画：撕口绕铰链翻开并露出内容。由 BrothSeasoningPackInteractable 调用，不另抢 IInteractable。
    /// </summary>
    public class SeasoningPackTearPresenter : MonoBehaviour
    {
        [SerializeField] private Transform tearFlapHinge;
        [SerializeField] private GameObject contentReveal;
        [SerializeField] private BrothPreparationController brothController;
        [SerializeField] private Vector3 closedLocalEuler = Vector3.zero;
        [SerializeField] private Vector3 tornLocalEuler = new Vector3(-140f, 0f, 0f);
        [SerializeField] private float tearSeconds = 0.65f;
        [SerializeField] private AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private bool _torn;
        private bool _busy;
        private Coroutine _routine;

        public bool IsTorn => _torn;
        public bool IsBusy => _busy;

        public void Configure(Transform flapHinge, GameObject content, BrothPreparationController broth = null)
        {
            tearFlapHinge = flapHinge;
            contentReveal = content;
            if (broth != null) brothController = broth;
            ResetVisual();
        }

        private void Awake() => ResetVisual();

        private void OnEnable()
        {
            if (brothController == null) brothController = FindAnyObjectByType<BrothPreparationController>();
            if (brothController != null) brothController.OnTrainingReset += ResetVisual;
        }

        private void OnDisable()
        {
            if (brothController != null) brothController.OnTrainingReset -= ResetVisual;
        }

        public void ResetVisual()
        {
            _torn = false;
            _busy = false;
            if (_routine != null) { StopCoroutine(_routine); _routine = null; }
            if (tearFlapHinge != null)
                tearFlapHinge.localRotation = Quaternion.Euler(closedLocalEuler);
            if (contentReveal != null) contentReveal.SetActive(false);
        }

        /// <summary>若未撕开则播放撕包动画后回调；已撕开则立即回调。</summary>
        public void PlayTearThen(System.Action onDone)
        {
            if (_busy) return;
            if (_torn)
            {
                onDone?.Invoke();
                return;
            }
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(TearRoutine(onDone));
        }

        private IEnumerator TearRoutine(System.Action onDone)
        {
            _busy = true;
            if (tearFlapHinge != null)
            {
                var start = tearFlapHinge.localRotation;
                var end = Quaternion.Euler(tornLocalEuler);
                float t = 0f;
                float dur = Mathf.Max(0.08f, tearSeconds);
                bool revealed = false;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = ease.Evaluate(Mathf.Clamp01(t / dur));
                    tearFlapHinge.localRotation = Quaternion.Slerp(start, end, u);
                    if (!revealed && u > 0.35f)
                    {
                        if (contentReveal != null) contentReveal.SetActive(true);
                        revealed = true;
                    }
                    yield return null;
                }
                tearFlapHinge.localRotation = end;
            }
            else if (contentReveal != null)
            {
                contentReveal.SetActive(true);
                yield return new WaitForSeconds(0.2f);
            }

            _torn = true;
            _busy = false;
            _routine = null;
            onDone?.Invoke();
        }
    }
}
