using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 表现层跟随：挂在受保护根外的视觉物上，LateUpdate 对齐目标世界位姿，不改目标 Transform。
    /// </summary>
    public class YeBrothFollowVisual : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private bool matchScale = false;
        [SerializeField] private bool hideWhenTargetInactive = true;
        [SerializeField] private Vector3 localOffset;
        [SerializeField] private Vector3 localEulerOffset;

        public void Configure(Transform target, Vector3 offset, Vector3 eulerOffset, bool scale = false)
        {
            followTarget = target;
            localOffset = offset;
            localEulerOffset = eulerOffset;
            matchScale = scale;
        }

        private void LateUpdate()
        {
            if (followTarget == null) return;
            bool show = !hideWhenTargetInactive || followTarget.gameObject.activeInHierarchy;
            if (gameObject.activeSelf != show) gameObject.SetActive(show);
            if (!show) return;

            var rot = followTarget.rotation * Quaternion.Euler(localEulerOffset);
            transform.SetPositionAndRotation(followTarget.TransformPoint(localOffset), rot);
            if (matchScale) transform.localScale = followTarget.lossyScale;
        }
    }
}
