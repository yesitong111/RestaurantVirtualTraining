using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 暂停菜单次要按钮：纠正深色 ColorTint 把浅底乘成黑条、字看不清的问题。
    /// </summary>
    public class PauseMenuReadability : MonoBehaviour
    {
        private static readonly Color Paper = new Color(0.957f, 0.941f, 0.910f, 1f);
        private static readonly Color Ink = new Color(0.125f, 0.157f, 0.169f, 1f);
        private static readonly Color Accent = new Color(0.780f, 0.353f, 0.227f, 1f);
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
            if (pause == null) return;

            StylePrimary(pause.Find("Btn_Resume"), "继续培训");
            StyleReadable(pause.Find("Btn_Restart"), "重新开始", Paper, Ink);
            StyleReadable(pause.Find("Btn_PauseToMenu"), "返回主界面", new Color(0.93f, 0.90f, 0.86f, 1f), Ink);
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
            Image image = button.GetComponent<Image>();
            if (image != null) image.color = Accent;
            ResetButtonTint(button.GetComponent<Button>());
            StyleLabel(button, label, Paper, 20);
        }

        private static void StyleReadable(Transform button, string label, Color fill, Color text)
        {
            if (button == null) return;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = fill;
                image.enabled = true;
            }

            ResetButtonTint(button.GetComponent<Button>());
            StyleLabel(button, label, text, 20);

            Outline outline = button.GetComponent<Outline>();
            if (outline == null) outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.35f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
        }

        private static void ResetButtonTint(Button button)
        {
            if (button == null) return;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.96f, 0.90f, 1f);
            colors.pressedColor = new Color(0.90f, 0.86f, 0.80f, 1f);
            colors.selectedColor = new Color(1f, 0.96f, 0.90f, 1f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.55f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }

        private static void StyleLabel(Transform button, string label, Color color, float size)
        {
            TMP_Text tmp = button.GetComponentInChildren<TMP_Text>(true);
            if (tmp == null) return;
            tmp.text = label;
            tmp.color = color;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enabled = true;
            if (tmp.font != null)
            {
                tmp.font.TryAddCharacters(label);
            }
            tmp.ForceMeshUpdate();
        }
    }
}
