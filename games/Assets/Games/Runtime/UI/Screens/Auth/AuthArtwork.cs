using System;
using UnityEngine;
using UnityEngine.UI;
using Games.Core.Specs;
using Games.UI.Specs;
using static Games.UI.Specs.AuthArtSpec;

namespace Games.UI.Screens
{
    static class AuthArtwork
    {
        internal static readonly Color Ink = UiColor.Of(Palette.Navy);
        internal static readonly Color Hint = UiColor.Of(Palette.Gdx.DarkGray);
        internal static readonly Color Stroke = Color.black;
        internal static readonly Color Link = UiColor.Of(Palette.Gdx.Blue);
        internal static readonly Color ErrorColor = UiColor.Of(ErrorRed);

        internal static Text Chrome(RectTransform root, GameApp app, LoginArt art)
        {
            var background = UiKit.Image("AuthBackground", root, Color.white, art.background);
            UiKit.Stretch(background.rectTransform);
            background.raycastTarget = false;

            var age = UiKit.Image("Age", root, Color.white, art.age);
            UiKit.Corner(age.rectTransform, new Vector2(0, 1), UiSpec.Chrome.AgeSize, UiSpec.Chrome.AgeMargin);
            age.raycastTarget = false;

            var title = ArtText("GameTitle", root, app.title, art.heading, GameTitleFont, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Corner(title.rectTransform, new Vector2(0.5f, 1), GameTitleSize, GameTitleMargin);
            var version = ArtText("Version", root, $"Phiên bản: {AppSpec.Version}", art.heading, Size16,
                Color.white, TextAnchor.UpperRight);
            UiKit.Corner(version.rectTransform, new Vector2(1, 1), VersionSize, UiSpec.Chrome.VersionMargin);
            var quit = ArtButton(root, "Quit", "Thoát game", art.red, art, () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }, Size16);
            UiKit.Corner((RectTransform)quit.transform, new Vector2(1, 1), UiSpec.Chrome.QuitSize, UiSpec.Chrome.QuitMargin);

            var fps = ArtText("Fps", root, "", art.heading, Size14, Color.white, TextAnchor.LowerLeft, true);
            UiKit.Corner(fps.rectTransform, new Vector2(0, 0), FpsSize, new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
            return fps;
        }

        internal static RectTransform Panel(RectTransform root, LoginArt art, string name, string title, Vector2 size, Vector2 offset)
        {
            var panelImage = UiKit.Image(name, root, Color.white, art.panel);
            var panel = UiKit.Center(panelImage.rectTransform, size, offset);
            var heading = ArtText("Title", panel, title, art.heading, Size18,
                Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Place(heading.rectTransform, LoginScreenSpec.ArtworkTitle);

            return panel;
        }

        internal static Toggle Agreement(RectTransform panel, LoginArt art, UnityEngine.Rect rect)
        {
            var agree = ArtToggle(panel, "Agree", "", true, art);
            UiKit.Place((RectTransform)agree.transform, ArtworkRect(rect));
            UiKit.Place(agree.targetGraphic.rectTransform, AgreementBox);
            var label = agree.transform.Find("Label").GetComponent<Text>();
            label.text = "";
            float line = rect.height / 2;
            Runs(agree.transform, art.body, art.heading, AgreementFirstRunX, 0, line, "Tôi đã đọc và đồng ý với ", "Điều khoản");
            Runs(agree.transform, art.body, art.heading, AgreementSecondRunX, line, line, " và ", "Chính sách bảo mật.");
            return agree;
        }

        internal static RectTransform Runs(Transform parent, Font regular, Font bold, float x, float y, float height, params string[] parts)
        {
            var row = UiKit.Place(UiKit.Node("Runs", parent), new UnityEngine.Rect(x, y, RunWidth, height));
            var texts = new Text[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                bool link = i % 2 == 1;
                var t = ArtText(link ? "Link" : "Text", row, parts[i], link ? bold : regular, Size14, link ? Link : Color.black,
                    TextAnchor.MiddleLeft);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.raycastTarget = false;
                texts[i] = t;
            }
            var layout = row.gameObject.AddComponent<TextRow>();
            layout.texts = texts;
            layout.Layout();
            return row;
        }

        internal static UnityEngine.Rect ArtworkRect(UnityEngine.Rect rect)
        {
            rect.y += LoginScreenSpec.ArtworkTop;
            return rect;
        }

        internal static Text ArtText(string name, Transform parent, string text, Font font, int size, Color color,
            TextAnchor alignment, bool outline = false)
        {
            var t = UiKit.Label(name, parent, text, size, color, alignment);
            t.font = font;
            if (outline)
            {
                var stroke = t.gameObject.AddComponent<Outline>();
                stroke.effectColor = Stroke;
                stroke.effectDistance = OutlineDistance;
                stroke.useGraphicAlpha = true;
            }
            return t;
        }

        internal static Button ArtButton(Transform parent, string name, string label, Sprite sprite, LoginArt art, Action onClick,
            int size = Size18)
        {
            var image = UiKit.Image(name, parent, Color.white, sprite);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = UiColor.Of(Palette.Kit.Pressed);
            colors.disabledColor = ButtonDisabled;
            colors.fadeDuration = UiKitSpec.Buttons.FadeDuration;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            var t = ArtText("Label", image.transform, label, art.heading, size, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(t.rectTransform);
            return button;
        }

        internal static InputField ArtInput(Transform parent, string name, string placeholder, bool password, int maxLength,
            UnityEngine.Rect rect, LoginArt art)
        {
            var input = UiKit.Input(name, parent, placeholder, password ? InputKind.Password : InputKind.Text, maxLength, FieldStyle(art));
            UiKit.Place((RectTransform)input.transform, ArtworkRect(rect));
            ((Text)input.placeholder).font = art.body;
            return input;
        }

        internal static InputStyle FieldStyle(LoginArt art)
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = FieldSelected;
            colors.pressedColor = colors.selectedColor;
            return new InputStyle
            {
                sprite = art.input,
                pixelsPerUnitMultiplier = FieldSlice,
                font = art.heading,
                fontSize = Size16,
                text = Ink,
                placeholder = Hint,
                padding = FieldPadding,
                truncate = true,
                caret = Ink,
                colors = colors,
            };
        }

        internal static Toggle ArtToggle(Transform parent, string name, string label, bool on, LoginArt art)
        {
            var row = UiKit.Node(name, parent);
            var box = UiKit.Image("Box", row, Color.white, art.checkOff);
            UiKit.Place(box.rectTransform, CheckBox);
            var check = UiKit.Image("Check", box.transform, Color.white, art.checkOn);
            UiKit.Stretch(check.rectTransform);
            check.raycastTarget = false;
            var text = ArtText("Label", row, label, art.heading, Size14, Ink, TextAnchor.MiddleLeft);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(CheckLabelInset, 0);
            text.raycastTarget = true;
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.isOn = on;
            return toggle;
        }
    }

    sealed class TextRow : MonoBehaviour
    {
        public Text[] texts;
        float scale = -1;

        void LateUpdate()
        {
            Canvas canvas = texts.Length > 0 && texts[0] != null ? texts[0].canvas : null;
            float now = canvas != null ? canvas.scaleFactor : 1;
            if (Mathf.Approximately(now, scale)) return;
            scale = now;
            Layout();
        }

        public void Layout()
        {
            float x = 0, h = ((RectTransform)transform).rect.height;
            foreach (Text t in texts)
            {
                float w = t.preferredWidth;
                UiKit.Place(t.rectTransform, new UnityEngine.Rect(x, 0, w + RunExtraWidth, h));
                x += w;
            }
            ((RectTransform)transform).sizeDelta = new Vector2(x, h);
        }

        void OnEnable() => scale = -1;
    }
}
