using UnityEngine;
using TMPro;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// V2 步骤提示适配器：写入现有 StepGuidePanel，不新建 Canvas。
    /// </summary>
    public class ChickenStockStepHintAdapterV2 : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationControllerV2 controller;
        [SerializeField] private TMP_Text stepHintText;
        [SerializeField] private bool suppressNoodleHintsWhileActive = true;

        private Behaviour _noodleHintBehaviour;

        public void Configure(ChickenStockPreparationControllerV2 prep, TMP_Text hintText)
        {
            controller = prep;
            stepHintText = hintText;
        }

        private void Awake()
        {
            if (controller == null)
            {
                controller = FindAnyObjectByType<ChickenStockPreparationControllerV2>();
            }

            if (stepHintText == null)
            {
                var guide = GameObject.Find("StepHintText");
                if (guide != null) stepHintText = guide.GetComponent<TMP_Text>();
            }

            if (suppressNoodleHintsWhileActive)
            {
                var noodleHint = FindAnyObjectByType<RestaurantVirtualTraining.UI.TrainingStepHintUI>();
                if (noodleHint != null)
                {
                    _noodleHintBehaviour = noodleHint;
                    _noodleHintBehaviour.enabled = false;
                }
            }
        }

        private void OnEnable()
        {
            if (controller != null)
            {
                controller.OnStateChanged += HandleStateChanged;
                controller.OnTrainingReset += Refresh;
                controller.OnCookingProgressChanged += HandleProgress;
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.OnStateChanged -= HandleStateChanged;
                controller.OnTrainingReset -= Refresh;
                controller.OnCookingProgressChanged -= HandleProgress;
            }

            if (_noodleHintBehaviour != null) _noodleHintBehaviour.enabled = true;
        }

        private void Update() => Refresh();

        private void HandleStateChanged(ChickenStockStateV2 _) => Refresh();
        private void HandleProgress(float _) => Refresh();

        private void Refresh()
        {
            if (stepHintText == null || controller == null) return;
            stepHintText.text = controller.GetStepHintText();
        }
    }
}
