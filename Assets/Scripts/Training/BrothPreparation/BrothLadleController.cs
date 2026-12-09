using System.Collections;
using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 长柄汤勺：拿取 / 舀汤 / 倒汤。视觉模型可替换，逻辑只依赖引用点。
    /// </summary>
    public class BrothLadleController : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "长柄汤勺";
        [SerializeField] private BrothPreparationController controller;
        [SerializeField] private Transform ladleVisualRoot;
        [SerializeField] private Transform restAnchor;
        [SerializeField] private Transform holdAnchor;
        [SerializeField] private Transform scoopPoseAnchor;
        [SerializeField] private Transform pourPoseAnchor;
        [SerializeField] private GameObject ladleLiquidVisual;
        [SerializeField] private GameObject pourStreamVisual;
        [SerializeField] private float moveDuration = 0.35f;
        [SerializeField] private float pourStreamDuration = 0.35f;
        [SerializeField] private Collider interactionCollider;

        private bool _animating;
        private Coroutine _moveRoutine;
        private Vector3 _restPos;
        private Quaternion _restRot;

        public void Configure(
            BrothPreparationController prep,
            Transform visual,
            Transform rest,
            Transform hold,
            Transform scoopPose,
            Transform pourPose,
            GameObject liquid,
            Collider col)
        {
            controller = prep;
            ladleVisualRoot = visual;
            restAnchor = rest;
            holdAnchor = hold;
            scoopPoseAnchor = scoopPose;
            pourPoseAnchor = pourPose;
            ladleLiquidVisual = liquid;
            interactionCollider = col;
        }

        private void Awake()
        {
            if (controller == null) controller = FindAnyObjectByType<BrothPreparationController>();
            if (ladleVisualRoot == null) ladleVisualRoot = transform;
            if (restAnchor != null)
            {
                _restPos = restAnchor.position;
                _restRot = restAnchor.rotation;
            }
            else
            {
                _restPos = ladleVisualRoot.position;
                _restRot = ladleVisualRoot.rotation;
            }

            if (ladleLiquidVisual != null) ladleLiquidVisual.SetActive(false);
            if (controller != null) controller.OnTrainingReset += HandleReset;
        }

        private void OnDestroy()
        {
            if (controller != null) controller.OnTrainingReset -= HandleReset;
        }

        private void HandleReset()
        {
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _animating = false;
            if (ladleVisualRoot != null)
            {
                ladleVisualRoot.SetParent(null, true);
                ladleVisualRoot.SetPositionAndRotation(_restPos, _restRot);
            }

            if (ladleLiquidVisual != null) ladleLiquidVisual.SetActive(false);
            SetPourStreamVisible(false);
            if (interactionCollider != null) interactionCollider.enabled = true;
        }

        public void SetPourStreamVisible(bool visible)
        {
            if (pourStreamVisual == null)
            {
                var t = transform.Find("FX_PourStream");
                if (t == null && transform.parent != null)
                    t = transform.parent.Find("FX_PourStream");
                if (t != null) pourStreamVisual = t.gameObject;
            }
            if (pourStreamVisual != null) pourStreamVisual.SetActive(visible);
        }

        public string GetTargetName() => displayName;

        public string GetInteractionPrompt()
        {
            if (controller == null) return string.Empty;
            if (_animating) return "操作中…";
            if (!controller.IsLadleHeld) return "[E] 拿起汤勺";
            if (controller.LadleHasStock) return "汤勺已装鸡汤（请对准汤锅倒入）";
            return "汤勺已拿起（请对准鸡汤设备舀取）";
        }

        public bool CanInteract()
        {
            return controller != null && !_animating && !controller.IsBusy && !controller.IsLadleHeld &&
                   (controller.State == BrothPreparationState.OrderShown ||
                    controller.State == BrothPreparationState.AwaitLadlePickup);
        }

        public void Interact()
        {
            if (!CanInteract()) return;
            if (!controller.TryPickupLadle()) return;
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(PickupRoutine());
        }

        public void OnFocusEnter() { }
        public void OnFocusExit() { }

        public bool PlayScoopMotion(System.Action onCompleted)
        {
            if (_animating || ladleVisualRoot == null) return false;
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(ScoopRoutine(onCompleted));
            return true;
        }

        public bool PlayPourMotion(System.Action onCompleted)
        {
            if (_animating || ladleVisualRoot == null) return false;
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(PourRoutine(onCompleted));
            return true;
        }

        public void SetLiquidVisible(bool visible)
        {
            if (ladleLiquidVisual != null) ladleLiquidVisual.SetActive(visible);
        }

        private IEnumerator PickupRoutine()
        {
            _animating = true;
            if (interactionCollider != null) interactionCollider.enabled = false;
            Transform target = holdAnchor != null ? holdAnchor : Camera.main?.transform;
            if (target != null)
            {
                yield return MoveTo(target.position, target.rotation);
                ladleVisualRoot.SetParent(target, true);
                ladleVisualRoot.localPosition = Vector3.zero;
                ladleVisualRoot.localRotation = Quaternion.identity;
            }

            _animating = false;
            _moveRoutine = null;
        }

        private IEnumerator ScoopRoutine(System.Action onCompleted)
        {
            _animating = true;
            if (scoopPoseAnchor != null)
                yield return MoveTo(scoopPoseAnchor.position, scoopPoseAnchor.rotation);
            SetLiquidVisible(true);
            yield return new WaitForSeconds(0.15f);
            if (holdAnchor != null)
            {
                yield return MoveTo(holdAnchor.position, holdAnchor.rotation);
                ladleVisualRoot.SetParent(holdAnchor, true);
                ladleVisualRoot.localPosition = Vector3.zero;
                ladleVisualRoot.localRotation = Quaternion.identity;
            }

            _animating = false;
            _moveRoutine = null;
            onCompleted?.Invoke();
        }

        private IEnumerator PourRoutine(System.Action onCompleted)
        {
            _animating = true;
            if (pourPoseAnchor != null)
                yield return MoveTo(pourPoseAnchor.position, pourPoseAnchor.rotation * Quaternion.Euler(0f, 0f, 55f));
            SetLiquidVisible(false);
            SetPourStreamVisible(true);
            yield return new WaitForSeconds(Mathf.Max(0.15f, pourStreamDuration));
            SetPourStreamVisible(false);
            if (holdAnchor != null)
            {
                yield return MoveTo(holdAnchor.position, holdAnchor.rotation);
                ladleVisualRoot.SetParent(holdAnchor, true);
                ladleVisualRoot.localPosition = Vector3.zero;
                ladleVisualRoot.localRotation = Quaternion.identity;
            }

            _animating = false;
            _moveRoutine = null;
            onCompleted?.Invoke();
        }

        private IEnumerator MoveTo(Vector3 worldPos, Quaternion worldRot)
        {
            if (ladleVisualRoot == null) yield break;
            ladleVisualRoot.SetParent(null, true);
            Vector3 startPos = ladleVisualRoot.position;
            Quaternion startRot = ladleVisualRoot.rotation;
            float t = 0f;
            float dur = Mathf.Max(0.05f, moveDuration);
            while (t < 1f)
            {
                t += Time.deltaTime / dur;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                ladleVisualRoot.SetPositionAndRotation(
                    Vector3.Lerp(startPos, worldPos, e),
                    Quaternion.Slerp(startRot, worldRot, e));
                yield return null;
            }

            ladleVisualRoot.SetPositionAndRotation(worldPos, worldRot);
        }
    }
}
