using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // 只排版现有场景中的控件。保留序列化引用、原有回调和场景文件。
    internal static partial class TrainingView
    {
        internal static readonly Color Green = new Color32(19, 83, 70, 255);
        internal static readonly Color Ink = new Color32(24, 57, 50, 255);
        internal static readonly Color Muted = new Color32(78, 103, 95, 255);
        internal static readonly Color Mint = new Color32(229, 240, 234, 255);
        internal static readonly Color Paper = new Color32(247, 248, 244, 255);
        internal static readonly Color Line = new Color32(211, 224, 216, 255);
        internal static readonly Color Amber = new Color32(255, 213, 139, 255);
        internal static readonly Color Shade = new Color32(8, 35, 30, 185);
        static readonly Color White = Color.white;
        static readonly Vector2 TopLeft = new(0, 1);
        static readonly Vector2 Middle = new(.5f, .5f);
        const TextAlignmentOptions Left = TextAlignmentOptions.MidlineLeft;
        const TextAlignmentOptions Right = TextAlignmentOptions.MidlineRight;
        const TextAlignmentOptions Center = TextAlignmentOptions.Center;

        internal static void Place(Transform t, float x, float y, float w, float h, Vector2? origin = null)
        {
            if (!t) return;
            var r = (RectTransform)t;
            r.anchorMin = r.anchorMax = origin ?? TopLeft;
            r.pivot = TopLeft;
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,-y);
        }

        static void Stretch(Transform t, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            var r = (RectTransform)t;
            r.pivot = Middle;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left,bottom);
            r.offsetMax = new Vector2(-right,-top);
        }

        static void Paint(Transform t, Color color, bool flat = false)
        {
            if (!t || !t.TryGetComponent<Image>(out var image)) return;
            if (flat) image.sprite = null;
            image.color = color;
            foreach (var effect in t.GetComponents<Shadow>()) effect.enabled = false;
        }

        internal static RectTransform Block(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(Image)).transform;
            r.SetParent(parent,false);
            Place(r,x,y,w,h);
            var image = r.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return r;
        }

        static void Hide(Transform parent, params string[] names)
        {
            foreach (var name in names)
            {
                var child = parent.Find(name);
                if (child) child.gameObject.SetActive(false);
            }
        }

        static TMP_Text Type(Transform parent, string key, string value, float x, float y, float w, float h,
            float size, Color color, bool bold = false, TextAlignmentOptions align = Left)
        {
            var child = parent.Find(key);
            TMP_Text t;
            if (child) t = child.GetComponent<TMP_Text>();
            else
            {
                var font = parent.GetComponentInChildren<TMP_Text>(true).font;
                t = new GameObject(key,typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                t.transform.SetParent(parent,false);
                t.font = font;
            }
            Place(t.transform,x,y,w,h);
            t.raycastTarget = false;
            t.margin = Vector4.zero;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.fontSize = t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Min(18,size);
            t.enableAutoSizing = true;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.color = color;
            if (value != null) t.text = value;
            return t;
        }

        internal static void Feedback(Button b)
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = new Color32(232,244,238,255);
            colors.selectedColor = new Color32(217,236,227,255);
            colors.pressedColor = new Color32(192,218,204,255);
            colors.fadeDuration = .09f;
            b.colors = colors;
            b.transition = Selectable.Transition.ColorTint;
        }

        static Transform Action(Transform parent, string key, float x, float y, float w, float h,
            string label = null, bool primary = false, bool flat = false)
        {
            var t = parent.Find(key);
            if (!t) return null;
            if (t.TryGetComponent<UiButtonMotion>(out var motion)) motion.enabled = false;
            if (t.TryGetComponent<UiButtonStateV2>(out var state)) state.enabled = false;
            t.localScale = Vector3.one;
            Place(t,x,y,w,h);
            Paint(t,primary ? Green : flat ? White : Mint,flat);
            Hide(t,"Accent","GoldTop","IconMark_V4","CardAccent","Icon");
            var b = t.GetComponent<Button>();
            Feedback(b);
            Type(t,"Label",label,10,0,w-20,h,23,primary ? White : Green,true,Center);
            return t;
        }

        static Transform Sheet(Transform root, string path, float w, float h, string title)
        {
            var t = root.Find(path);
            if (!t) return null;
            Paint(t.parent,Shade);
            Place(t,-w/2,-h/2,w,h,Middle);
            Paint(t,White);
            Type(t,"Title",title,48,28,w-96,56,36,Ink,true);
            Block(t,"Divider",Line,48,108,w-96,2);
            return t;
        }

        internal static void Apply(Transform root)
        {
            if (!root || !root.Find("Panel_MainMenu/MainCard/Btn_StartTraining")) return;
            // 保证窄屏和超宽屏都能放下既有 1920 × 1080 设计区。
            if (root.TryGetComponent<CanvasScaler>(out var scaler) &&
                scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Home(root.Find("Panel_MainMenu"));
            Modules(root);
            Dialogs(root);
            Report(root);
            Hud(root.Find("Panel_TrainingHud"));
        }
    }
}
