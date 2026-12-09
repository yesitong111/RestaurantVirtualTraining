using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 确保认知/操作说明面板挂上控制器；可挂在 TrainingAppFlowController 同物体。
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class TrainingUiPanelBootstrap : MonoBehaviour
    {
        [SerializeField] private bool ensureOnAwake = true;

        private void Awake()
        {
            if (ensureOnAwake) EnsurePanels();
        }

        public static void EnsurePanels()
        {
            var knowledge = FindInLoadedScenes("Panel_IngredientKnowledge");
            if (knowledge != null && knowledge.GetComponent<CognitionPanelController>() == null)
                knowledge.AddComponent<CognitionPanelController>();

            var instructions = FindInLoadedScenes("Panel_Instructions");
            if (instructions != null && instructions.GetComponent<InstructionsPanelController>() == null)
                instructions.AddComponent<InstructionsPanelController>();
        }

        private static GameObject FindInLoadedScenes(string objectName)
        {
            var transforms = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < transforms.Length; i++)
            {
                var t = transforms[i];
                if (t == null || t.name != objectName) continue;
                if (!t.gameObject.scene.IsValid() || !t.gameObject.scene.isLoaded) continue;
                return t.gameObject;
            }

            return null;
        }
    }
}
