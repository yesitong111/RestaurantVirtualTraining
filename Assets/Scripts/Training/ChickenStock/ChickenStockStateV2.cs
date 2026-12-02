namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 真实门店鸡汤预制流程状态（V2）。StockReady 为最终状态；香料篮全程浸泡不取出。
    /// </summary>
    public enum ChickenStockStateV2
    {
        Empty = 0,
        ChickenLoaded = 1,
        AromaticsPrepared = 2,
        AromaticsPlaced = 3,
        WaterFilled = 4,
        PowerOn = 5,
        SimmerModeSelected = 6,
        Cooking = 7,
        StockReady = 8
    }
}
