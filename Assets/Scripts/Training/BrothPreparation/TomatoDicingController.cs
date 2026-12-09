using System;
using System.Collections;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 番茄切配状态切换：完整番茄 → 操作台 → 切配反馈 → 切块 Prefab → 配菜容器。
    /// 使用 TomatoWhole / TomatoDiced 显隐，不做实时网格切割。
    /// </summary>
    public class TomatoDicingController : MonoBehaviour
    {
        [Header("Visuals")]
        [SerializeField] private GameObject wholeVisual;
        [SerializeField] private GameObject dicedVisual;

        [Header("Anchors")]
        [SerializeField] private Transform restAnchor;
        [SerializeField] private Transform holdAnchor;
        [SerializeField] private Transform workbenchAnchor;
        [SerializeField] private Transform garnishContainerAnchor;

        [Header("Timing")]
        [SerializeField] private float moveDuration = 0.28f;
        [SerializeField] private float diceFeedbackDuration = 0.45f;

        [Header("Feedback")]
        [SerializeField] private ParticleSystem diceParticles;
        [SerializeField] private AudioSource diceAudio;
        [SerializeField] private AudioClip diceClip;

        private TomatoDicingState _state = TomatoDicingState.WholeAvailable;
        private bool _busy;
        private Coroutine _routine;
        private Vector3 _restPos;
        private Quaternion _restRot;
        private BrothPreparationController _broth;

        public TomatoDicingState State => _state;
        public bool IsBusy => _busy;
        public bool IsReadyForToppings => _state == TomatoDicingState.InGarnishContainer;
        public GameObject WholeVisual => wholeVisual;
        public GameObject DicedVisual => dicedVisual;

        public event Action<TomatoDicingState> OnStateChanged;

        public void Configure(
            GameObject whole,
            GameObject diced,
            Transform rest,
            Transform hold,
            Transform workbench,
            Transform garnishContainer,
            BrothPreparationController broth = null)
        {
            wholeVisual = whole;
            dicedVisual = diced;
            restAnchor = rest;
            holdAnchor = hold;
            workbenchAnchor = workbench;
            garnishContainerAnchor = garnishContainer;
            _broth = broth;
        }

        private void Awake()
        {
            CaptureRestPose();
            ApplyVisualForState(_state, snap: true);
        }

        private void OnEnable()
        {
            BindBroth(true);
        }

        private void OnDisable()
        {
            BindBroth(false);
        }

        public void BindBrothController(BrothPreparationController broth)
        {
            BindBroth(false);
            _broth = broth;
            BindBroth(true);
        }

        private void BindBroth(bool bind)
        {
            if (_broth == null) _broth = FindAnyObjectByType<BrothPreparationController>();
            if (_broth == null) return;
            if (bind) _broth.OnTrainingReset += HandleTrainingReset;
            else _broth.OnTrainingReset -= HandleTrainingReset;
        }

        private void HandleTrainingReset()
        {
            ResetDicing();
        }

        public void ResetDicing()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            _busy = false;
            CaptureRestPose();
            SetState(TomatoDicingState.WholeAvailable, force: true);
            ApplyVisualForState(_state, snap: true);
            StopDiceFx();
        }

        public string GetStepHint()
        {
            return _state switch
            {
                TomatoDicingState.WholeAvailable => "拿起完整番茄。",
                TomatoDicingState.Held => "将番茄放到切配操作台。",
                TomatoDicingState.OnWorkbench => "在操作台上切配番茄。",
                TomatoDicingState.Dicing => "正在切配…",
                TomatoDicingState.DicedReady => "将切块番茄放入配菜容器。",
                TomatoDicingState.InGarnishContainer => "番茄切块已就绪，可加入公共配菜。",
                _ => string.Empty
            };
        }

        public bool TryPickupWhole()
        {
            if (_busy) return false;
            if (_state != TomatoDicingState.WholeAvailable)
            {
                _broth?.ShowError("当前不能拿起完整番茄");
                return false;
            }

            _routine = StartCoroutine(PickupRoutine());
            return true;
        }

        public bool TryPlaceOnWorkbench()
        {
            if (_busy) return false;
            if (_state != TomatoDicingState.Held)
            {
                _broth?.ShowError("请先拿起完整番茄再放到操作台");
                return false;
            }

            if (workbenchAnchor == null)
            {
                _broth?.ShowError("未配置切配操作台");
                return false;
            }

            _routine = StartCoroutine(PlaceOnWorkbenchRoutine());
            return true;
        }

        public bool TryStartDicing()
        {
            if (_busy) return false;
            if (_state != TomatoDicingState.OnWorkbench)
            {
                _broth?.ShowError("请先将番茄放到操作台再切配");
                return false;
            }

            _routine = StartCoroutine(DiceRoutine());
            return true;
        }

        public bool TryMoveDicedToGarnishContainer()
        {
            if (_busy) return false;
            if (_state != TomatoDicingState.DicedReady)
            {
                _broth?.ShowError("请先完成番茄切配");
                return false;
            }

            if (garnishContainerAnchor == null)
            {
                _broth?.ShowError("未配置配菜容器");
                return false;
            }

            _routine = StartCoroutine(MoveToGarnishRoutine());
            return true;
        }

        /// <summary>AutoTest / 调试：一键完成切配并放入配菜容器。</summary>
        public bool DebugForceReady()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            _busy = false;
            SetState(TomatoDicingState.InGarnishContainer, force: true);
            ApplyVisualForState(_state, snap: true);
            return IsReadyForToppings;
        }

        private IEnumerator PickupRoutine()
        {
            _busy = true;
            Transform hold = holdAnchor != null ? holdAnchor : Camera.main?.transform;
            if (wholeVisual != null && hold != null)
            {
                yield return MoveTransform(wholeVisual.transform, hold.position, hold.rotation);
                wholeVisual.transform.SetParent(hold, true);
                wholeVisual.transform.localPosition = Vector3.zero;
                wholeVisual.transform.localRotation = Quaternion.identity;
            }

            SetState(TomatoDicingState.Held);
            _busy = false;
            _routine = null;
        }

        private IEnumerator PlaceOnWorkbenchRoutine()
        {
            _busy = true;
            if (wholeVisual != null && workbenchAnchor != null)
            {
                wholeVisual.transform.SetParent(null, true);
                yield return MoveTransform(wholeVisual.transform, workbenchAnchor.position, workbenchAnchor.rotation);
                wholeVisual.transform.SetParent(workbenchAnchor, true);
                wholeVisual.transform.localPosition = Vector3.zero;
                wholeVisual.transform.localRotation = Quaternion.identity;
            }

            SetState(TomatoDicingState.OnWorkbench);
            _busy = false;
            _routine = null;
        }

        private IEnumerator DiceRoutine()
        {
            _busy = true;
            SetState(TomatoDicingState.Dicing);
            PlayDiceFx();

            // 轻量切配反馈：完整番茄轻微抖动，不做网格切割。
            if (wholeVisual != null)
            {
                var t = wholeVisual.transform;
                Vector3 basePos = t.localPosition;
                float elapsed = 0f;
                float dur = Mathf.Max(0.05f, diceFeedbackDuration);
                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float shake = Mathf.Sin(elapsed * 48f) * 0.004f;
                    t.localPosition = basePos + new Vector3(shake, 0f, shake * 0.5f);
                    yield return null;
                }

                t.localPosition = basePos;
            }
            else
            {
                yield return new WaitForSeconds(Mathf.Max(0.05f, diceFeedbackDuration));
            }

            StopDiceFx();

            if (wholeVisual != null) wholeVisual.SetActive(false);
            if (dicedVisual != null)
            {
                dicedVisual.SetActive(true);
                if (workbenchAnchor != null)
                {
                    dicedVisual.transform.SetParent(workbenchAnchor, true);
                    dicedVisual.transform.localPosition = Vector3.zero;
                    dicedVisual.transform.localRotation = Quaternion.identity;
                }
            }

            SetState(TomatoDicingState.DicedReady);
            _busy = false;
            _routine = null;
        }

        private IEnumerator MoveToGarnishRoutine()
        {
            _busy = true;
            if (dicedVisual != null && garnishContainerAnchor != null)
            {
                dicedVisual.transform.SetParent(null, true);
                yield return MoveTransform(dicedVisual.transform, garnishContainerAnchor.position, garnishContainerAnchor.rotation);
                dicedVisual.transform.SetParent(garnishContainerAnchor, true);
                dicedVisual.transform.localPosition = Vector3.zero;
                dicedVisual.transform.localRotation = Quaternion.identity;
            }

            SetState(TomatoDicingState.InGarnishContainer);
            _busy = false;
            _routine = null;
        }

        private IEnumerator MoveTransform(Transform target, Vector3 worldPos, Quaternion worldRot)
        {
            if (target == null) yield break;
            Vector3 startPos = target.position;
            Quaternion startRot = target.rotation;
            float t = 0f;
            float dur = Mathf.Max(0.05f, moveDuration);
            while (t < 1f)
            {
                t += Time.deltaTime / dur;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                target.SetPositionAndRotation(
                    Vector3.Lerp(startPos, worldPos, e),
                    Quaternion.Slerp(startRot, worldRot, e));
                yield return null;
            }

            target.SetPositionAndRotation(worldPos, worldRot);
        }

        private void SetState(TomatoDicingState next, bool force = false)
        {
            if (!force && _state == next) return;
            _state = next;
            OnStateChanged?.Invoke(_state);
        }

        private void CaptureRestPose()
        {
            if (restAnchor != null)
            {
                _restPos = restAnchor.position;
                _restRot = restAnchor.rotation;
            }
            else if (wholeVisual != null)
            {
                _restPos = wholeVisual.transform.position;
                _restRot = wholeVisual.transform.rotation;
            }
        }

        private void ApplyVisualForState(TomatoDicingState state, bool snap)
        {
            bool showWhole = state == TomatoDicingState.WholeAvailable
                             || state == TomatoDicingState.Held
                             || state == TomatoDicingState.OnWorkbench
                             || state == TomatoDicingState.Dicing;
            bool showDiced = state == TomatoDicingState.DicedReady
                             || state == TomatoDicingState.InGarnishContainer;

            if (wholeVisual != null)
            {
                wholeVisual.SetActive(showWhole);
                if (snap && state == TomatoDicingState.WholeAvailable)
                {
                    wholeVisual.transform.SetParent(restAnchor != null ? restAnchor : transform, true);
                    if (restAnchor != null)
                    {
                        wholeVisual.transform.localPosition = Vector3.zero;
                        wholeVisual.transform.localRotation = Quaternion.identity;
                    }
                    else
                    {
                        wholeVisual.transform.SetPositionAndRotation(_restPos, _restRot);
                    }
                }
            }

            if (dicedVisual != null)
            {
                dicedVisual.SetActive(showDiced);
                if (snap && state == TomatoDicingState.InGarnishContainer && garnishContainerAnchor != null)
                {
                    dicedVisual.transform.SetParent(garnishContainerAnchor, true);
                    dicedVisual.transform.localPosition = Vector3.zero;
                    dicedVisual.transform.localRotation = Quaternion.identity;
                }
                else if (snap && state == TomatoDicingState.DicedReady && workbenchAnchor != null)
                {
                    dicedVisual.transform.SetParent(workbenchAnchor, true);
                    dicedVisual.transform.localPosition = Vector3.zero;
                    dicedVisual.transform.localRotation = Quaternion.identity;
                }
                else if (snap && !showDiced && restAnchor != null)
                {
                    dicedVisual.transform.SetParent(restAnchor, true);
                    dicedVisual.transform.localPosition = Vector3.zero;
                    dicedVisual.transform.localRotation = Quaternion.identity;
                }
            }
        }

        private void PlayDiceFx()
        {
            if (diceParticles != null)
            {
                if (!diceParticles.gameObject.activeSelf) diceParticles.gameObject.SetActive(true);
                diceParticles.Play(true);
            }

            if (diceAudio != null && diceClip != null)
                diceAudio.PlayOneShot(diceClip);
        }

        private void StopDiceFx()
        {
            if (diceParticles == null) return;
            diceParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
