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
        [SerializeField] private string orderId = "order_chicken_stock";
        [SerializeField] private string displayName = "土鸡汤米线";
        [SerializeField] private BrothFlavorType requiredFlavor = BrothFlavorType.Original;
        [SerializeField] private BrothMeatType requiredMeat = BrothMeatType.Chicken;
        [TextArea] [SerializeField] private string instructionText = "制作土鸡汤米线汤底：舀取鸡汤 → 土鸡汤料包 → 公共配菜 → 土鸡块 → 加热。";

        public string OrderId => orderId;
        public string DisplayName => displayName;
        public BrothFlavorType RequiredFlavor => requiredFlavor;
        public BrothMeatType RequiredMeat => requiredMeat;
        public string InstructionText => instructionText;

        public string FlavorLabel => requiredFlavor switch
        {
            BrothFlavorType.Original => "土鸡汤",
            BrothFlavorType.Tomato => "番茄",
            BrothFlavorType.Spicy => "麻辣火锅",
            _ => requiredFlavor.ToString()
        };

        public string MeatLabel => requiredMeat switch
        {
            BrothMeatType.Beef => "肥牛卷",
            BrothMeatType.Pork => "午餐肉两片",
            BrothMeatType.Chicken => "土鸡块",
            _ => requiredMeat.ToString()
        };
    }
}
