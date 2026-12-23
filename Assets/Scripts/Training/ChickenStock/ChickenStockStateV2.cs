namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 真实门店鸡汤预制流程状态（V2）。StockReady 为最终状态；香料篮全程浸泡不取出。
    /// </summary>
    public enum ChickenStockStateV2
    {
        Empty = 0,
        WaterFilled = 1,
        ChickenLoaded = 2,
        AromaticsPrepared = 3,
        AromaticsPlaced = 4,
        PowerOn = 5,
        SimmerModeSelected = 6,
        Cooking = 7,
        StockReady = 8
    }
}
