using Games.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>Danh sách cuộn, thanh trượt, joystick và nút bấm trên màn cảm ứng.</summary>
    public static partial class UiKit
    {
        /// <summary>
        /// Danh sách cuộn dọc. Thêm dòng vào <c>.content</c> (mỗi dòng đặt chiều cao bằng <see cref="Size"/>);
        /// thanh cuộn tự hiện khi nội dung dài hơn khung.
        /// </summary>
        public static ScrollRect ScrollList(string name, Transform parent, float spacing = 8, int padding = 8)
        {
            Image bg = Image(name, parent, Theme.field, Rounded);
            var scroll = bg.gameObject.AddComponent<ScrollRect>();

            RectTransform viewport = Stretch(Node("Viewport", bg.transform));
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image track = Image("Scrollbar", bg.transform, new Color(0, 0, 0, 0.15f), Rounded);
            RectTransform tr = track.rectTransform;
            tr.anchorMin = new Vector2(1, 0);
            tr.anchorMax = Vector2.one;
            tr.pivot = new Vector2(1, 0.5f);
            tr.sizeDelta = new Vector2(8, -8);
            tr.anchoredPosition = new Vector2(-2, 0);
            RectTransform slide = Stretch(Node("Sliding Area", tr));
            Image handle = Image("Handle", slide, Theme.muted, Rounded);
            Stretch(handle.rectTransform);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = 4;
            return scroll;
        }

        /// <summary>Thanh trượt ngang (âm lượng, số lượng mua…). <paramref name="whole"/> là chỉ nhận số nguyên.</summary>
        public static Slider Slider(string name, Transform parent, float min, float max, float value, bool whole = false)
        {
            const float knob = 28, bar = 10;
            RectTransform root = Node(name, parent);
            Size(root.gameObject, height: 32);

            // Dải ngang giữa chiều cao, thụt vào hai bên inset: không phụ thuộc chiều cao cha đặt cho thanh trượt.
            RectTransform Bar(string childName, Transform p, float inset, float height)
            {
                RectTransform rt = Node(childName, p);
                rt.anchorMin = new Vector2(0, 0.5f);
                rt.anchorMax = new Vector2(1, 0.5f);
                rt.sizeDelta = new Vector2(-2 * inset, height);
                return rt;
            }

            Image track = Image("Track", Bar("Background", root, 0, bar), Theme.field, Rounded);
            Stretch(track.rectTransform);
            track.gameObject.AddComponent<Outline>().effectColor = Theme.fieldBorder;

            // Vùng tô và vùng núm thụt vào nửa núm, để núm không ra ngoài thanh; phần tô kéo dài về mép trái.
            Image fill = Image("Fill", Bar("Fill Area", root, knob / 2, bar), Theme.primary, Rounded);
            fill.rectTransform.offsetMin = new Vector2(-knob / 2, 0);
            fill.rectTransform.offsetMax = Vector2.zero;

            Image handle = Image("Handle", Bar("Handle Slide Area", root, knob / 2, knob), Color.white, Circle);
            handle.rectTransform.sizeDelta = new Vector2(knob, 0);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = whole;
            slider.value = value;
            return slider;
        }

        /// <summary>
        /// Joystick ảo cho màn cảm ứng: vùng chạm vuông cạnh <paramref name="size"/> × 1,5, vòng nền và núm.
        /// <paramref name="floating"/>: chạm chỗ nào trong vùng thì joystick dời tới đó. Đặt vị trí bằng <see cref="Corner"/>.
        /// Hướng đọc ở <see cref="GameInput.Move"/>.
        /// </summary>
        public static VirtualJoystick Joystick(Transform parent, float size = 200, bool floating = true)
        {
            Image area = Image("Joystick", parent, new Color(0, 0, 0, 0));
            area.rectTransform.sizeDelta = Vector2.one * size * 1.5f;
            Image ring = Image("Base", area.transform, new Color(1, 1, 1, 0.18f), Circle);
            Center(ring.rectTransform, Vector2.one * size);
            ring.raycastTarget = false;
            Image knob = Image("Knob", ring.transform, new Color(1, 1, 1, 0.6f), Circle);
            Center(knob.rectTransform, Vector2.one * size * 0.42f);
            knob.raycastTarget = false;

            var stick = area.gameObject.AddComponent<VirtualJoystick>();
            stick.Setup(ring.rectTransform, knob.rectTransform, size / 2, floating);
            return stick;
        }

        /// <summary>Nút tròn trên màn cảm ứng cho một <see cref="GameAction"/> (đánh, nhảy, kỹ năng…).</summary>
        public static VirtualButton ActionButton(Transform parent, string label, GameAction action, float size = 96)
        {
            Image circle = Image(action.ToString(), parent, new Color(Theme.primary.r, Theme.primary.g, Theme.primary.b, 0.8f), Circle);
            circle.rectTransform.sizeDelta = Vector2.one * size;
            Text t = Label("Label", circle.transform, label, Mathf.RoundToInt(size * 0.22f), Theme.primaryText, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform);
            var button = circle.gameObject.AddComponent<VirtualButton>();
            button.action = action;
            return button;
        }
    }
}
