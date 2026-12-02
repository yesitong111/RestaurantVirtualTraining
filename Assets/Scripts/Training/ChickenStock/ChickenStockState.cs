namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 鸡汤预制流程状态（批量准备，完成后 IsStockReady 供后续汤底工位读取）。
    /// </summary>
    public enum ChickenStockState
    {
        Empty = 0,
        ChickenLoaded = 1,
        AromaticsPrepared = 2,
        AromaticsPlaced = 3,
        WaterFilled = 4,
        LidClosed = 5,
        Cooking = 6,
        StockReady = 7,
        AromaticsRemoved = 8
    }
}
