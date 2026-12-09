namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 米线汤底调制 V1 流程状态。严格顺序推进，错误操作不跳步。
    /// </summary>
    public enum BrothPreparationState
    {
        OrderShown = 0,
        AwaitLadlePickup = 1,
        AwaitStockScoop = 2,
        AwaitStockPour = 3,
        AwaitSeasoning = 4,
        AwaitSharedToppings = 5,
        AwaitMeat = 6,
        AwaitHeatStart = 7,
        Heating = 8,
        BrothReady = 9
    }

    public enum BrothFlavorType
    {
        Original = 0,
        Tomato = 1,
        Spicy = 2
    }

    public enum BrothMeatType
    {
        Beef = 0,
        Pork = 1,
        Chicken = 2
    }
}
