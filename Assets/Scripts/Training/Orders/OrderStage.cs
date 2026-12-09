using System;

namespace RestaurantVirtualTraining.Training.Orders
{
    /// <summary>订单流程阶段（可组合标记完成项）。</summary>
    [Flags]
    public enum OrderStage
    {
        None = 0,
        StockReady = 1 << 0,
        BrothReady = 1 << 1,
        NoodleReady = 1 << 2,
        Served = 1 << 3
    }

    public static class OrderStageExtensions
    {
        /// <summary>订单完成所需：汤底 + 米线就绪 + 装碗。</summary>
        public const OrderStage OrderCompletedMask =
            OrderStage.BrothReady | OrderStage.NoodleReady | OrderStage.Served;

        public static bool HasAll(this OrderStage value, OrderStage mask) => (value & mask) == mask;

        public static string ToChineseFlags(this OrderStage value)
        {
            if (value == OrderStage.None) return "未开始";
            var parts = new System.Collections.Generic.List<string>(4);
            if ((value & OrderStage.StockReady) != 0) parts.Add("鸡汤");
            if ((value & OrderStage.BrothReady) != 0) parts.Add("汤底");
            if ((value & OrderStage.NoodleReady) != 0) parts.Add("米线");
            if ((value & OrderStage.Served) != 0) parts.Add("装碗");
            return string.Join("+", parts);
        }
    }
}
