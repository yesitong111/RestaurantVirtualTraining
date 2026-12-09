using TMPro;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>写入现有 StepGuidePanel，不新建 Canvas。</summary>
    public class BrothStepHintAdapter : MonoBehaviour
    {
        [SerializeField] private BrothPreparationController controller;
        [SerializeField] private TMP_Text stepHintText;
        [SerializeField] private bool suppressNoodleHintsWhileActive = true;

        private Behaviour _noodleHint;

        public void Configure(BrothPreparationController prep, TMP_Text hint)
        {
            controller = prep;
            stepHintText = hint;
        }

        private void Awake()
        {
            if (controller == null) controller = FindAnyObjectByType<BrothPreparationController>();
            if (stepHintText == null)
            {
                var go = GameObject.Find("StepHintText");
                if (go != null) stepHintText = go.GetComponent<TMP_Text>();
            }

            if (suppressNoodleHintsWhileActive)
            {
                var noodle = FindAnyObjectByType<RestaurantVirtualTraining.UI.TrainingStepHintUI>();
                if (noodle != null)
                {
                    _noodleHint = noodle;
                    _noodleHint.enabled = false;
                }
            }
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.OnStateChanged += HandleState;
            controller.OnTrainingReset += Refresh;
            controller.OnHeatProgressChanged += HandleProgress;
            controller.OnOrderChanged += Refresh;
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.OnStateChanged -= HandleState;
                controller.OnTrainingReset -= Refresh;
                controller.OnHeatProgressChanged -= HandleProgress;
                controller.OnOrderChanged -= Refresh;
            }

            if (_noodleHint != null) _noodleHint.enabled = true;
        }

        private void Update() => Refresh();

        private void HandleState(BrothPreparationState _) => Refresh();
        private void HandleProgress(float _) => Refresh();

        private void Refresh()
        {
            if (stepHintText == null || controller == null) return;
            stepHintText.text = controller.GetStepHintText();
        }
    }
}
