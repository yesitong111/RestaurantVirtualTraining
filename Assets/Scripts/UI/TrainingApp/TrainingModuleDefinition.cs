using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    [CreateAssetMenu(
        fileName = "TrainingModule_",
        menuName = "RestaurantVirtualTraining/UI/Training Module Definition")]
    public class TrainingModuleDefinition : ScriptableObject
    {
        [SerializeField] private TrainingModuleId moduleId = TrainingModuleId.ChickenStock;
        [SerializeField] private string displayName = "鸡汤熬制";
        [TextArea] [SerializeField] private string summary = "完成清汤注水、加热与出汤判定。";
        [SerializeField] private string badge = "模块 A";
        [SerializeField] private Color accentColor = new Color(0.92f, 0.55f, 0.18f, 1f);

        public TrainingModuleId ModuleId => moduleId;
        public string DisplayName => displayName;
        public string Summary => summary;
        public string Badge => badge;
        public Color AccentColor => accentColor;
    }
}
