using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 暂停菜单可读性。产品化按钮由 UiButtonStateV2 负责状态色，这里只保证字和图标可读。
    /// </summary>
    public class PauseMenuReadability : MonoBehaviour
    {
        private static readonly Color Paper = new Color(0.965f, 0.945f, 0.910f, 1f);
        private static readonly Color Ink = new Color(0.110f, 0.141f, 0.133f, 1f);
        private static readonly Color Accent = new Color(0.769f, 0.318f, 0.173f, 1f);
        private static Transform _cachedCard;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<PauseMenuReadability>() != null) return;
            var go = new GameObject("PauseMenuReadability");
            go.AddComponent<PauseMenuReadability>();
        }

        private void LateUpdate()
        {
            ApplyIfPresent();
        }

        public static void ApplyIfPresent()
        {
            Transform pause = FindPauseCard();
            if (pause == null || pause.Find("Divider")) return;

            StylePrimary(pause.Find("Btn_Resume"), "继续培训");
            StyleReadable(pause.Find("Btn_Restart"), "重新开始", Paper, Ink);
            StyleReadable(pause.Find("Btn_PauseToMenu"), "返回主界面", new Color(0.906f, 0.875f, 0.824f, 1f), Ink);
        }

        private static Transform FindPauseCard()
        {
            if (_cachedCard != null) return _cachedCard;

            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t.name != "PauseCard") continue;
                if (t.parent != null && t.parent.name == "Panel_Pause")
                {
                    _cachedCard = t;
                    return t;
                }
            }

            return null;
        }

        private static void StylePrimary(Transform button, string label)
        {
            if (button == null) return;
            bool product = button.GetComponent<UiButtonStateV2>() != null;
            Image image = button.GetComponent<Image>();
            if (image != null && !product) image.color = Accent;
            ResetButtonTint(button.GetComponent<Button>());
            StyleLabel(button, label, Paper, 20);
        }

        private static void StyleReadable(Transform button, string label, Color fill, Color text)
        {
            if (button == null) return;
            bool product = button.GetComponent<UiButtonStateV2>() != null;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                if (!product) image.color = fill;
                image.enabled = true;
            }

            ResetButtonTint(button.GetComponent<Button>());
            StyleLabel(button, label, text, 20);

            if (!product)
            {
                Outline outline = button.GetComponent<Outline>();
                if (outline == null) outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.35f);
                outline.effectDistance = new Vector2(1.2f, -1.2f);
            }
        }

        private static void ResetButtonTint(Button button)
        {
            if (button == null) return;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }

        private static void StyleLabel(Transform button, string label, Color color, float size)
        {
            TMP_Text tmp = null;
            var labelTf = button.Find("Label");
            if (labelTf != null) tmp = labelTf.GetComponent<TMP_Text>();
            if (tmp == null) tmp = button.GetComponentInChildren<TMP_Text>(true);
            if (tmp == null) return;
            tmp.text = label;
            tmp.color = color;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enabled = true;
            if (tmp.font != null)
                tmp.font.TryAddCharacters(label);
            tmp.ForceMeshUpdate();
        }
    }
}
