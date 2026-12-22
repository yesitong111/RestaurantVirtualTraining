using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>页面打开时把焦点交给第一个可交互按钮，便于键盘与手柄看到 Focused 态。</summary>
    public class UiScreenFocusV2 : MonoBehaviour
    {
        [SerializeField] private Selectable firstSelectable;

        private void OnEnable()
        {
            if (firstSelectable == null)
                firstSelectable = GetComponentInChildren<Selectable>(true);
            if (firstSelectable == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(firstSelectable.gameObject);
        }
    }
}
