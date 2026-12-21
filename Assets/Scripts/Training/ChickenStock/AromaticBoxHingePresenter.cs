using System.Collections;
using UnityEngine;
using RestaurantVirtualTraining.Training.ChickenStock;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 香料盒盖铰链开合表现层：订阅 V2 状态，不改 FSM。
    /// </summary>
    public class AromaticBoxHingePresenter : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationControllerV2 controller;
        [SerializeField] private Transform lidHinge;
        [SerializeField] private Vector3 closedLocalEuler = Vector3.zero;
        [SerializeField] private Vector3 openLocalEuler = new Vector3(-110f, 0f, 0f);
        [SerializeField] private float animSeconds = 0.55f;
        [SerializeField] private AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private Coroutine _anim;
        private bool _open;

        public void Configure(ChickenStockPreparationControllerV2 ctrl, Transform hinge)
        {
            controller = ctrl;
            lidHinge = hinge;
        }

        private void OnEnable()
        {
            if (controller == null) controller = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            if (controller != null)
            {
                controller.OnStateChanged += OnState;
                controller.OnTrainingReset += OnReset;
                OnState(controller.State);
            }
            else
            {
                Snap(false);
            }
        }

        private void OnDisable()
        {
            if (controller == null) return;
            controller.OnStateChanged -= OnState;
            controller.OnTrainingReset -= OnReset;
        }

        private void OnReset() => AnimateTo(false);

        private void OnState(ChickenStockStateV2 state)
        {
            // 香料准备后开盖；入篮后可保持开或半关——培训可读性：Prepared 开，Placed 后仍开直到复位
            bool shouldOpen = state >= ChickenStockStateV2.AromaticsPrepared
                              && state != ChickenStockStateV2.Empty;
            AnimateTo(shouldOpen);
        }

        private void AnimateTo(bool open)
        {
            if (_open == open && _anim == null) return;
            if (!isActiveAndEnabled)
            {
                if (_anim != null)
                {
                    StopCoroutine(_anim);
                    _anim = null;
                }
                Snap(open);
                return;
            }

            _open = open;
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(AnimRoutine(open));
        }

        private void Snap(bool open)
        {
            _open = open;
            if (lidHinge == null) return;
            lidHinge.localRotation = Quaternion.Euler(open ? openLocalEuler : closedLocalEuler);
        }

        private IEnumerator AnimRoutine(bool open)
        {
            if (lidHinge == null) yield break;
            var start = lidHinge.localRotation;
            var end = Quaternion.Euler(open ? openLocalEuler : closedLocalEuler);
            float t = 0f;
            float dur = Mathf.Max(0.05f, animSeconds);
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = ease.Evaluate(Mathf.Clamp01(t / dur));
                lidHinge.localRotation = Quaternion.Slerp(start, end, u);
                yield return null;
            }
            lidHinge.localRotation = end;
            _anim = null;
        }
    }
}
