using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 表现层跟随：挂在受保护根外的视觉物上，LateUpdate 对齐目标世界位姿，不改目标 Transform。
    /// </summary>
    public class YeBrothFollowVisual : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private bool matchScale;
        [SerializeField] private bool hideWhenTargetInactive = true;
        [SerializeField] private Vector3 localOffset;
        [SerializeField] private Vector3 localEulerOffset;
        [SerializeField] private bool lockWorldPose;
        [SerializeField] private Vector3 lockedWorldPosition;
        [SerializeField] private Vector3 lockedWorldEuler;

        public Transform FollowTarget => followTarget;

        public void Configure(Transform target, Vector3 offset, Vector3 eulerOffset, bool scale = false, bool hideIfInactive = true)
        {
            followTarget = target;
            localOffset = offset;
            localEulerOffset = eulerOffset;
            matchScale = scale;
            hideWhenTargetInactive = hideIfInactive;
            lockWorldPose = false;
        }

        /// <summary>表现物锁在世界位，避免跟到锅槽里；仍可随目标显隐，不改目标 Transform。</summary>
        public void ConfigureWorldPose(Transform target, Vector3 worldPosition, Vector3 worldEuler, bool hideIfInactive = false)
        {
            followTarget = target;
            lockWorldPose = true;
            lockedWorldPosition = worldPosition;
            lockedWorldEuler = worldEuler;
            hideWhenTargetInactive = hideIfInactive;
            matchScale = false;
        }

        public void SnapNow()
        {
            bool show = followTarget == null
                ? true
                : (!hideWhenTargetInactive || followTarget.gameObject.activeInHierarchy);
            if (gameObject.activeSelf != show) gameObject.SetActive(show);
            if (!show) return;
            if (lockWorldPose)
            {
                transform.SetPositionAndRotation(lockedWorldPosition, Quaternion.Euler(lockedWorldEuler));
                return;
            }
            if (followTarget == null) return;
            var rot = followTarget.rotation * Quaternion.Euler(localEulerOffset);
            transform.SetPositionAndRotation(followTarget.TransformPoint(localOffset), rot);
            if (matchScale) transform.localScale = followTarget.lossyScale;
        }

        private void LateUpdate() => SnapNow();
    }
}
