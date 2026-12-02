using UnityEngine;
using TMPro;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    /// <summary>
    /// 轻量步骤提示适配器：订阅鸡汤预制状态，写入现有 StepGuidePanel 的 TMP 文本。
    /// 不新建 Canvas；有 ChickenStockPreparationController 时优先覆盖米线提示。
    /// </summary>
    public class ChickenStockStepHintAdapter : MonoBehaviour
    {
        [SerializeField] private ChickenStockPreparationController controller;
        [SerializeField] private TMP_Text stepHintText;
        [SerializeField] private bool suppressNoodleHintsWhileActive = true;

        private Behaviour _noodleHintBehaviour;

        public void Configure(ChickenStockPreparationController prep, TMP_Text hintText)
        {
            controller = prep;
            stepHintText = hintText;
        }

        private void Awake()
        {
            if (controller == null)
            {
                controller = FindAnyObjectByType<ChickenStockPreparationController>();
            }

            if (stepHintText == null)
            {
                var guide = GameObject.Find("StepHintText");
                if (guide != null)
                {
                    stepHintText = guide.GetComponent<TMP_Text>();
                }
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
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.OnStateChanged -= HandleStateChanged;
                controller.OnTrainingReset -= Refresh;
            }

            if (_noodleHintBehaviour != null)
            {
                _noodleHintBehaviour.enabled = true;
            }
        }

        private void Update()
        {
            // 熬制进度与错误提示需要逐帧刷新
            Refresh();
        }

        private void HandleStateChanged(ChickenStockState _)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (stepHintText == null || controller == null) return;
            stepHintText.text = controller.GetStepHintText();
        }
    }
}
