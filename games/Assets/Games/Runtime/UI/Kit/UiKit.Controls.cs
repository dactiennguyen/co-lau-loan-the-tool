using Games.Controls;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public static partial class UiKit
    {
        public static ScrollRect ScrollList(string name, Transform parent, float spacing = UiKitSpec.Scroll.Spacing, int padding = UiKitSpec.Scroll.Padding)
        {
            Image bg = Image(name, parent, Theme.field, Rounded);
            ScrollRect scroll = bg.gameObject.AddComponent<ScrollRect>();

            RectTransform viewport = Stretch(Node("Viewport", bg.transform));
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image track = Image("Scrollbar", bg.transform, new Color(0, 0, 0, UiKitSpec.Scroll.TrackAlpha), Rounded);
            RectTransform tr = track.rectTransform;
            tr.anchorMin = new Vector2(1, 0);
            tr.anchorMax = Vector2.one;
            tr.pivot = new Vector2(1, 0.5f);
            tr.sizeDelta = UiKitSpec.Scroll.TrackSize;
            tr.anchoredPosition = UiKitSpec.Scroll.TrackOffset;
            RectTransform slide = Stretch(Node("Sliding Area", tr));
            Image handle = Image("Handle", slide, Theme.muted, Rounded);
            Stretch(handle.rectTransform);
            Scrollbar bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = UiKitSpec.Scroll.ScrollbarSpacing;
            return scroll;
        }

        public static Slider Slider(string name, Transform parent, float min, float max, float value, bool whole = false)
        {
            const float knob = UiKitSpec.Slider.Knob, bar = UiKitSpec.Slider.Bar;
            RectTransform root = Node(name, parent);
            Size(root.gameObject, height: UiKitSpec.Slider.Height);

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

            Image fill = Image("Fill", Bar("Fill Area", root, knob / 2, bar), Theme.primary, Rounded);
            fill.rectTransform.offsetMin = new Vector2(-knob / 2, 0);
            fill.rectTransform.offsetMax = Vector2.zero;

            Image handle = Image("Handle", Bar("Handle Slide Area", root, knob / 2, knob), Color.white, Circle);
            handle.rectTransform.sizeDelta = new Vector2(knob, 0);

            Slider slider = root.gameObject.AddComponent<Slider>();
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

        public static VirtualJoystick Joystick(Transform parent, float size = JoystickSpec.Size, bool floating = true)
        {
            Image area = Image("Joystick", parent, new Color(0, 0, 0, 0));
            area.rectTransform.sizeDelta = Vector2.one * size * JoystickSpec.AreaScale;
            Image ring = Image("Base", area.transform, new Color(1, 1, 1, JoystickSpec.RingAlpha), Circle);
            Center(ring.rectTransform, Vector2.one * size);
            ring.raycastTarget = false;
            Image knob = Image("Knob", ring.transform, new Color(1, 1, 1, JoystickSpec.KnobAlpha), Circle);
            Center(knob.rectTransform, Vector2.one * size * JoystickSpec.KnobScale);
            knob.raycastTarget = false;

            VirtualJoystick stick = area.gameObject.AddComponent<VirtualJoystick>();
            stick.Setup(ring.rectTransform, knob.rectTransform, size / 2, floating);
            return stick;
        }

        public static VirtualButton ActionButton(Transform parent, string label, GameAction action, float size = JoystickSpec.Button.Size)
        {
            Image circle = Image(action.ToString(), parent, new Color(Theme.primary.r, Theme.primary.g, Theme.primary.b, JoystickSpec.Button.Alpha), Circle);
            circle.rectTransform.sizeDelta = Vector2.one * size;
            Text t = Label("Label", circle.transform, label, TextStyle.Heading(Mathf.RoundToInt(size * JoystickSpec.Button.LabelScale), Theme.primaryText, TextAnchor.MiddleCenter));
            Stretch(t.rectTransform);
            VirtualButton button = circle.gameObject.AddComponent<VirtualButton>();
            button.action = action;
            return button;
        }
    }
}
