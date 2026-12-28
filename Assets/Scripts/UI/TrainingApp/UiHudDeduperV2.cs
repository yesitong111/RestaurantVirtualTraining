using TMPro;
using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 训练 HUD 去重：工位面板已经写出当前步骤时，不再显示同一条步骤。
    /// 不改 TrainingHudController 的数据绑定。
    /// </summary>
    public class UiHudDeduperV2 : MonoBehaviour
    {
        [SerializeField] private TMP_Text hudStepText;
        [SerializeField] private TMP_Text stationStepText;
        [SerializeField] private GameObject stationPanel;
        [SerializeField] private TrainingAppFlowController flow;
        [SerializeField] private RectTransform objectiveCard;

        private TMP_Text task;

        private void LateUpdate()
        {
            if (flow == null) flow = FindAnyObjectByType<TrainingAppFlowController>();
            if (stationPanel != null && flow != null && flow.CurrentModule == TrainingModuleId.NoodleServing)
            {
                if (stationPanel.activeSelf) stationPanel.SetActive(false);
            }

            if (hudStepText == null) return;
            bool stationShowsStep = stationPanel != null && stationPanel.activeInHierarchy
                                    && stationStepText != null && stationStepText.gameObject.activeInHierarchy
                                    && !string.IsNullOrWhiteSpace(stationStepText.text);
            if (hudStepText.gameObject.activeSelf == stationShowsStep)
                hudStepText.gameObject.SetActive(!stationShowsStep);

            if (objectiveCard == null) objectiveCard = hudStepText.transform.parent as RectTransform;
            if (objectiveCard != null)
            {
                if (!task) task = objectiveCard.Find("TaskText")?.GetComponent<TMP_Text>();
                bool duplicate = stationShowsStep && task && task.text.Length>0 &&
                    (stationStepText.text.Contains(task.text) || flow && flow.IsCleaning);
                if (objectiveCard.gameObject.activeSelf == duplicate)
                    objectiveCard.gameObject.SetActive(!duplicate);
                float height = stationShowsStep ? 138f : 192f;
                if (!Mathf.Approximately(objectiveCard.sizeDelta.y, height))
                    objectiveCard.sizeDelta = new Vector2(objectiveCard.sizeDelta.x, height);
            }
        }
    }
}
