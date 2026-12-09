namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 番茄切配状态（Prefab 显隐切换，非实时网格切割）。
    /// </summary>
    public enum TomatoDicingState
    {
        WholeAvailable = 0,
        Held = 1,
        OnWorkbench = 2,
        Dicing = 3,
        DicedReady = 4,
        InGarnishContainer = 5
    }
}
