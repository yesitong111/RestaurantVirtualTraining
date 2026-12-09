using UnityEngine;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 可配置订单定义：口味与肉类关联，便于后续扩展。
    /// </summary>
    [CreateAssetMenu(
        fileName = "BrothOrder_",
        menuName = "RestaurantVirtualTraining/Broth Preparation/Order Definition")]
    public class BrothOrderDefinition : ScriptableObject
    {
        [SerializeField] private string orderId = "order_original_beef";
        [SerializeField] private string displayName = "原味牛肉米线";
        [SerializeField] private BrothFlavorType requiredFlavor = BrothFlavorType.Original;
        [SerializeField] private BrothMeatType requiredMeat = BrothMeatType.Beef;
        [TextArea] [SerializeField] private string instructionText = "制作原味牛肉米线汤底：舀取鸡汤 → 原味料包 → 公共配菜 → 牛肉 → 加热。";

        public string OrderId => orderId;
        public string DisplayName => displayName;
        public BrothFlavorType RequiredFlavor => requiredFlavor;
        public BrothMeatType RequiredMeat => requiredMeat;
        public string InstructionText => instructionText;

        public string FlavorLabel => requiredFlavor switch
        {
            BrothFlavorType.Original => "原味",
            BrothFlavorType.Tomato => "番茄味",
            BrothFlavorType.Spicy => "香辣味",
            _ => requiredFlavor.ToString()
        };

        public string MeatLabel => requiredMeat switch
        {
            BrothMeatType.Beef => "牛肉",
            BrothMeatType.Pork => "猪肉",
            BrothMeatType.Chicken => "鸡肉",
            _ => requiredMeat.ToString()
        };
    }
}
