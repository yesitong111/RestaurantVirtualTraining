namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public enum TrainingModuleId
    {
        None = 0,
        IngredientKnowledge = 1,
        ChickenStock = 2,
        BrothPrep = 3,
        NoodleServing = 4,
        FullWorkflow = 5,
        StationAssessment = 6,
        FrontService = 7,
        Dishwashing = 8,
        CounterOrder = 9,
        CleanHall = 10,
        CleanKitchen = 11,
        CloseStore = 12,
        DeliveryCheck = 13,
        DeliveryIncident = 14
    }

    public enum TrainingSessionMode
    {
        None = 0,
        GuidedTraining = 1,
        Assessment = 2,
        Knowledge = 3,
        FreePlay = 4
    }

    public enum TrainingUiScreen
    {
        None = 0,
        MainMenu = 1,
        ModuleSelect = 2,
        OrderSelect = 3,
        TrainingHud = 4,
        Pause = 5,
        Result = 6,
        IngredientKnowledge = 7,
        Instructions = 8,
        AssessmentSelect = 9,
        CheckReceipts = 10
    }
}
