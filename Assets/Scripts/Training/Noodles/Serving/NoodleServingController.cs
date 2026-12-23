using System;
using System.Collections;
using UnityEngine;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Training.BrothPreparation;

namespace RestaurantVirtualTraining.Training.Noodles.Serving
{
    /// <summary>
    /// 控制第一只网篮从设备升起位平稳移动至出餐碗上方、倾斜倾倒米线、装入出餐碗，
    /// 并安全复位回原设备位置与 Empty 状态的完整动画协程。
    /// 直接移动真实网篮且不改变其父节点（BasketAnchor_01_EXPORT），动画结束后精确恢复保存的 localPosition 与 localRotation。
    /// </summary>
    public class NoodleServingController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private NoodleBasketCookingController cookingController;
        [SerializeField] private Transform bowlRoot;
        [SerializeField] private Transform pouringNoodleAnchor;
        [SerializeField] private GameObject pouringNoodleVisual;
        [SerializeField] private GameObject bowlCookedNoodleVisual;

        [Header("Optional Broth Gate")]
        [Tooltip("整合场景可选：装碗前要求汤底已达 BrothReady。单模块原型请保持关闭。")]
        [SerializeField] private bool requireBrothReady;
        [SerializeField] private BrothPreparationController brothController;

        [Header("Transfer & Pour Animation Settings")]
        [Tooltip("网篮到达出餐碗上方时，相对于碗底中心 (bowlRoot) 的世界偏移")]
        [SerializeField] private Vector3 basketPourOffsetFromBowl = new Vector3(-0.075f, 0.255f, 0f);

        [Tooltip("转移途中向上抬起的平滑抛物线高度 (m)，避免穿过设备或台面")]
        [SerializeField] private float transferArcHeight = 0.14f;

        [Tooltip("阶段 A：从煮面设备转移至出餐碗上方时长 (秒)")]
        [SerializeField] private float moveToBowlDuration = 1.0f;

        [Tooltip("阶段 B：网篮向碗内倾斜时长 (秒)")]
        [SerializeField] private float tiltDuration = 0.45f;

        [Tooltip("网篮倾斜角度 (度，负值绕世界 Z 轴向右下方倾倒至碗内)")]
        [SerializeField] private float tiltAngleDegrees = -68f;

        [Tooltip("阶段 C：倾倒米线沿本地 Y 轴从 (1, 0.05, 1) 展开至 (1, 1, 1) 时长 (秒)")]
        [SerializeField] private float pourDuration = 0.85f;

        [Tooltip("阶段 D：倾倒完成后短暂定格时长 (秒)")]
        [SerializeField] private float settlePauseDuration = 0.15f;

        [Tooltip("阶段 E1：网篮回正时长 (秒)")]
        [SerializeField] private float untiltDuration = 0.40f;

        [Tooltip("阶段 E2：网篮返回原设备位置时长 (秒)")]
        [SerializeField] private float returnDuration = 0.95f;

        [Tooltip("平滑缓动曲线")]
        [SerializeField] private AnimationCurve easeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private Vector3 savedLocalPos;
        private Quaternion savedLocalRot;
        public void ResetForTraining()
        {
            StopAllCoroutines();
            _servingCoroutine = null;
            if (Transfer) Transfer.Clear();
            if (_isServing && !waitingSoup && cookingController && cookingController.Basket)
            {
                cookingController.Basket.transform.SetLocalPositionAndRotation(savedLocalPos, savedLocalRot);
                cookingController.SetServingLocked(false);
            }
            waitingSoup = false;
            _isServing = _hasServedInBowl = false;
            if (cookingController) cookingController.ResetAfterServing();
            if (pouringNoodleVisual) pouringNoodleVisual.SetActive(false);
            if (bowlCookedNoodleVisual) bowlCookedNoodleVisual.SetActive(false);
        }

        private bool waitingSoup;
        private SoupTransfer Transfer => brothController && brothController.PotVisual ? brothController.PotVisual.transfer : null;
        public bool CanPourSoup => waitingSoup && !_isServing && Transfer && IsBrothReadyAccepted;
        public bool PouringSoup => waitingSoup && _isServing;

        public void PreparePracticeBowl()
        {
            if (!Transfer || _isServing || _hasServedInBowl) return;
            if (bowlCookedNoodleVisual) bowlCookedNoodleVisual.SetActive(true);
            waitingSoup = true;
        }

        public bool PourSoup()
        {
            if (!CanPourSoup) return false;
            _isServing = true;
            _servingCoroutine = StartCoroutine(FinishSoup());
            return true;
        }

        private IEnumerator FinishSoup()
        {
            brothController.PotVisual.StopHeating();
            yield return Transfer.PourBowl(bowlRoot.position);
            _hasServedInBowl = true;
            waitingSoup = _isServing = false;
            _servingCoroutine = null;
            OnServingCompleted?.Invoke();
        }

        private bool _isServing;
        private bool _hasServedInBowl;
        private Coroutine _servingCoroutine;

        public bool IsServing => _isServing;
        public bool HasServedInBowl => _hasServedInBowl;
        public NoodleBasketCookingController CookingController => cookingController;
        public bool RequireBrothReady => requireBrothReady;
        public BrothPreparationController BrothController => brothController;

        /// <summary>未启用门控，或汤底已处于 BrothReady。</summary>
        public bool IsBrothReadyAccepted =>
            !requireBrothReady ||
            (brothController != null && brothController.State == BrothPreparationState.BrothReady);

        public bool CanStartServing =>
            !_isServing && !waitingSoup && (!requireBrothReady || !_hasServedInBowl) &&
            cookingController != null &&
            cookingController.IsNoodleReady &&
            IsBrothReadyAccepted;

        public event Action OnServingStarted;
        public event Action OnServingCompleted;

        private void Awake()
        {
            if (cookingController == null)
            {
                cookingController = FindAnyObjectByType<NoodleBasketCookingController>();
            }

            if (requireBrothReady && brothController == null)
            {
                brothController = FindAnyObjectByType<BrothPreparationController>();
            }

            // 初始隐藏倾倒米线和碗内熟米线
            if (pouringNoodleVisual != null)
            {
                pouringNoodleVisual.SetActive(false);
                pouringNoodleVisual.transform.localScale = Vector3.one;
            }

            if (bowlCookedNoodleVisual != null)
            {
                bowlCookedNoodleVisual.SetActive(false);
            }
        }

        public void SetBrothController(BrothPreparationController controller)
        {
            brothController = controller;
        }

        public void SetRequireBrothReady(bool required)
        {
            requireBrothReady = required;
        }

        /// <summary>触发一次完整的网篮转移、倾斜倾倒、装碗与复位流程。</summary>
        public bool StartServing()
        {
            if (!CanStartServing) return false;

            if (_servingCoroutine != null)
            {
                StopCoroutine(_servingCoroutine);
            }

            _servingCoroutine = StartCoroutine(ServingSequenceRoutine());
            return true;
        }

        private IEnumerator ServingSequenceRoutine()
        {
            _isServing = true;
            OnServingStarted?.Invoke();

            NoodleBasketInteractable basket = cookingController.Basket;
            Transform basketTransform = basket.transform;

            // 1. 锁定网篮交互，保存原始局部位置与旋转（绝对不修改 parent，避免破坏 BasketAnchor 层级）
            cookingController.SetServingLocked(true);
            savedLocalPos = basketTransform.localPosition;
            savedLocalRot = basketTransform.localRotation;

            Vector3 startWorldPos = basketTransform.position;
            Quaternion startWorldRot = basketTransform.rotation;
            Vector3 targetWorldPos = bowlRoot != null
                ? bowlRoot.position + basketPourOffsetFromBowl
                : startWorldPos + new Vector3(0.55f, 0.1f, 0f);

            // 若新一轮再次出餐，先隐藏上一轮碗内米线以便清晰看到新一轮倾倒落入过程
            if (bowlCookedNoodleVisual != null)
            {
                bowlCookedNoodleVisual.SetActive(false);
            }

            // ==================== 阶段 A：沿平滑抛物线转移至出餐碗上方 ====================
            yield return MoveAlongArc(basketTransform, startWorldPos, targetWorldPos, transferArcHeight, moveToBowlDuration);

            // ==================== 阶段 B：网篮向碗内方向平滑倾斜 ====================
            Quaternion tiltedWorldRot = Quaternion.AngleAxis(tiltAngleDegrees, Vector3.forward) * startWorldRot;
            yield return RotateSmooth(basketTransform, startWorldRot, tiltedWorldRot, tiltDuration);

            // ==================== 阶段 C：隐藏篮内熟米线，展开倾倒米线 ====================
            cookingController.SetCookedVisualVisible(false);

            if (pouringNoodleVisual != null)
            {
                Transform pourTr = pouringNoodleVisual.transform;
                pouringNoodleVisual.SetActive(true);

                Vector3 startScale = new Vector3(1f, 0.05f, 1f);
                Vector3 endScale = Vector3.one;
                pourTr.localScale = startScale;

                float elapsed = 0f;
                float dur = Mathf.Max(0.05f, pourDuration);
                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / dur);
                    float e = EvaluateCurve(t);
                    pourTr.localScale = Vector3.LerpUnclamped(startScale, endScale, e);
                    yield return null;
                }
                pourTr.localScale = endScale;
            }

            if (settlePauseDuration > 0f)
            {
                yield return new WaitForSeconds(settlePauseDuration);
            }

            // ==================== 阶段 D：完成装碗（隐藏倾倒模型，显示碗内熟米线） ====================
            if (pouringNoodleVisual != null)
            {
                pouringNoodleVisual.SetActive(false);
                pouringNoodleVisual.transform.localScale = Vector3.one;
            }

            if (bowlCookedNoodleVisual != null)
            {
                bowlCookedNoodleVisual.SetActive(true);
            }
            // ==================== 阶段 E：网篮回正并平稳返回设备原 Raised 位置 ====================
            yield return RotateSmooth(basketTransform, tiltedWorldRot, startWorldRot, untiltDuration);
            yield return MoveAlongArc(basketTransform, targetWorldPos, startWorldPos, transferArcHeight, returnDuration);

            // 精确还原初始保存的局部坐标与旋转，确保零浮点累积漂移
            basketTransform.localPosition = savedLocalPos;
            basketTransform.localRotation = savedLocalRot;

            // 重置网篮米线状态为 Empty，解除锁定，允许下一轮重新装入浸泡米线
            cookingController.ResetAfterServing();
            cookingController.SetServingLocked(false);

            _isServing = false;
            _servingCoroutine = null;
            if (requireBrothReady && Transfer)
            {
                waitingSoup = true;
                yield break;
            }
            _hasServedInBowl = true;
            OnServingCompleted?.Invoke();
        }

        private IEnumerator MoveAlongArc(Transform target, Vector3 fromPos, Vector3 toPos, float arcHeight, float duration)
        {
            float elapsed = 0f;
            float dur = Mathf.Max(0.05f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float e = EvaluateCurve(t);
                Vector3 pos = Vector3.LerpUnclamped(fromPos, toPos, e);
                pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
                target.position = pos;
                yield return null;
            }
            target.position = toPos;
        }

        private IEnumerator RotateSmooth(Transform target, Quaternion fromRot, Quaternion toRot, float duration)
        {
            float elapsed = 0f;
            float dur = Mathf.Max(0.05f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float e = EvaluateCurve(t);
                target.rotation = Quaternion.SlerpUnclamped(fromRot, toRot, e);
                yield return null;
            }
            target.rotation = toRot;
        }

        private float EvaluateCurve(float t)
        {
            return easeCurve != null ? easeCurve.Evaluate(t) : t;
        }
    }
}
