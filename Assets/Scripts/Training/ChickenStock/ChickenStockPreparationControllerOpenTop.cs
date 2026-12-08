using System.Reflection;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 敞口熬煮版流程总控：复用 V2 状态机与视觉驱动，取消盖子门槛与开/关盖操作。
    /// 不修改已验收的 V2 脚本。
    /// </summary>
    public class ChickenStockPreparationControllerOpenTop : ChickenStockPreparationControllerV2
    {
        private static readonly FieldInfo LidPivotField =
            typeof(ChickenStockPreparationControllerV2).GetField(
                "lidPivot", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo LidClosedField =
            typeof(ChickenStockPreparationControllerV2).GetField(
                "_lidClosed", BindingFlags.Instance | BindingFlags.NonPublic);

        private void OnEnable()
        {
            OnTrainingReset -= ApplyOpenTopLidBypass;
            OnTrainingReset += ApplyOpenTopLidBypass;
            ApplyOpenTopLidBypass();
        }

        private void OnDisable()
        {
            OnTrainingReset -= ApplyOpenTopLidBypass;
        }

        private void Start()
        {
            ApplyOpenTopLidBypass();
        }

        /// <summary>敞口设备不允许开/关盖。</summary>
        public new bool TryToggleLid()
        {
            ShowError("敞口熬煮设备无需开盖或关盖");
            return false;
        }

        /// <summary>直接开始熬煮，不经过关盖动画或盖子状态门槛。</summary>
        public new bool TryStartCooking()
        {
            ApplyOpenTopLidBypass();
            return base.TryStartCooking();
        }

        private void ApplyOpenTopLidBypass()
        {
            LidPivotField?.SetValue(this, null);
            LidClosedField?.SetValue(this, true);
        }
    }
}
