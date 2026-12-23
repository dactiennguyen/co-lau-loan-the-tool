using System;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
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
            bool portrait = StageMode.Portrait;
            Image background = UiKit.Image("AuthBackground", root, Color.white, art.Background);
            if (portrait) Cover(background);
            else UiKit.Stretch(background.rectTransform);
            background.raycastTarget = false;

            Image age = UiKit.Image("Age", root, Color.white, art.age);
            UiKit.Corner(age.rectTransform, new Vector2(0, 1), UiSpec.Chrome.AgeSize, portrait ? Vector2.zero : UiSpec.Chrome.AgeMargin);
            age.raycastTarget = false;

            GameTitle(root, app, art, portrait);
            Text version = ArtText("Version", root, L.F("auth.chrome.version", ("version", AppSpec.Version)), art.heading, Size16,
                Color.white, TextAnchor.UpperRight, true); // viền tối như FPS: nền B2 sáng, chữ trắng trơn của gốc không đọc được
            UiKit.Corner(version.rectTransform, new Vector2(1, 1), VersionSize, portrait ? Edges(LoginScreenSpec.Portrait.Edge) : UiSpec.Chrome.VersionMargin);
            Button quit = ArtButton(root, "Quit", L.T("auth.chrome.quit"), art.red, art, () => AuthChrome.AskQuit(root), Size16);
            UiKit.Corner((RectTransform)quit.transform, new Vector2(1, 1), UiSpec.Chrome.QuitSize, portrait
                ? new Vector2(LoginScreenSpec.Portrait.Edge, LoginScreenSpec.Portrait.QuitTop) * HudStageSpec.Scale
                : UiSpec.Chrome.QuitMargin);

            Text fps = ArtText("Fps", root, "", art.heading, Size14, Color.white, portrait ? TextAnchor.UpperLeft : TextAnchor.LowerLeft, true);
            if (portrait)
                UiKit.Corner(fps.rectTransform, new Vector2(0, 1), FpsSize,
                    new Vector2(LoginScreenSpec.Portrait.FpsLeft, LoginScreenSpec.Portrait.FpsTop) * HudStageSpec.Scale);
            else UiKit.Corner(fps.rectTransform, new Vector2(0, 0), FpsSize, new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
            FpsPingLabel.Attach(fps, () => app.Services?.Network?.Ping ?? -1);
            return fps;
        }

        /// <summary>
        /// Tên game: ảnh logo chữ (dọc: bản hai dòng trong ô logo của <c>sqht.x()</c>; ngang: bản một dòng trong dải trên khung),
        /// giữ tỉ lệ. Asset chưa có ảnh thì hiện chữ như trước.
        /// </summary>
        static void GameTitle(RectTransform root, GameApp app, LoginArt art, bool portrait)
        {
            Sprite logo = portrait ? art.logo : art.logoWide;
            float stageH = StageSize.Current().h;
            RectTransform rt;
            if (logo != null)
            {
                Image image = UiKit.Image("GameTitle", root, Color.white, logo);
                image.preserveAspect = true;
                image.raycastTarget = false;
                rt = image.rectTransform;
            }
            else rt = ArtText("GameTitle", root, app.title, art.heading, GameTitleFont, Color.white, TextAnchor.MiddleCenter, true).rectTransform;
            if (!portrait) UiKit.Corner(rt, new Vector2(0.5f, 1), GameTitleSize, GameTitleMargin);
            else if (logo != null)
                UiKit.Center(rt, new Vector2(LoginScreenSpec.Portrait.LogoWidth(stageH), LoginScreenSpec.Portrait.LogoHeight(stageH)) * HudStageSpec.Scale,
                    new Vector2(0, LoginScreenSpec.Portrait.LogoRaise(stageH) * HudStageSpec.Scale));
            else UiKit.Center(rt, GameTitleSize, new Vector2(0, LoginScreenSpec.Portrait.LogoRaise(stageH) * HudStageSpec.Scale));
        }

        /// <summary>Mép màn khi dọc (stage units → Unity), như <c>sqht.u()</c>.</summary>
        internal static Vector2 Edges(float stage) => new Vector2(stage, stage) * HudStageSpec.Scale;

        /// <summary>Ảnh nền phủ kín, giữ tỉ lệ, đặt giữa (cắt phần thừa), như <c>sql.a(Texture, W, H)</c> 0x2584f00 và
        /// <c>Scaling.fill</c> của màn tải; dùng khi dọc (bản ngang giữ cách kéo giãn cũ). <paramref name="pinY"/> = 0 giữ mép dưới,
        /// chỉ cắt phía trên (splash ngang: nhân vật đứng sát đáy ảnh).</summary>
        internal static void Cover(Image image, float pinY = 0.5f)
        {
            RectTransform rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, pinY);   // EnvelopeParent kéo neo ra cả cha, phần dư chia theo pivot
            rt.anchoredPosition = Vector2.zero;
            AspectRatioFitter fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            Sprite s = image.sprite;
            fit.aspectRatio = s != null && s.rect.height > 0 ? s.rect.width / s.rect.height : 1;
        }

        internal static RectTransform Panel(RectTransform root, LoginArt art, string name, string title, Vector2 size, Vector2 offset)
        {
            Sprite src = art.panel;
            Sprite sliced = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect, PanelBorder);
            Image panelImage = UiKit.Image(name, root, Color.white, sliced);
            panelImage.type = Image.Type.Sliced;
            panelImage.pixelsPerUnitMultiplier = src.rect.width / size.x * 100f / src.pixelsPerUnit;
            RectTransform panel = UiKit.Center(panelImage.rectTransform, size, offset);
            Text heading = ArtText("Title", panel, title, art.heading, Size18,
                Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Place(heading.rectTransform, LoginScreenSpec.ArtworkTitle);

            return panel;
        }

        internal static Toggle Agreement(RectTransform panel, LoginArt art, UnityEngine.Rect rect)
        {
            Toggle agree = ArtToggle(panel, "Agree", "", true, art, out Text label);
            UiKit.Place((RectTransform)agree.transform, ArtworkRect(rect));
            UiKit.Place(agree.targetGraphic.rectTransform, AgreementBox);
            label.text = "";
            float line = rect.height / 2;
            Runs(agree.transform, art.body, art.heading, AgreementFirstRunX, 0, line, L.T("auth.agreement.read"), L.T("auth.agreement.terms"));
            Runs(agree.transform, art.body, art.heading, AgreementSecondRunX, line, line, L.T("auth.agreement.and"), L.T("auth.agreement.privacy"));
            return agree;
        }

        internal static RectTransform Runs(Transform parent, Font regular, Font bold, float x, float y, float height, params string[] parts)
        {
            RectTransform row = UiKit.Place(UiKit.Node("Runs", parent), new UnityEngine.Rect(x, y, RunWidth, height));
            var texts = new Text[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                bool link = i % 2 == 1;
                Text t = ArtText(link ? "Link" : "Text", row, parts[i], link ? bold : regular, Size14, link ? Link : Color.black,
                    TextAnchor.MiddleLeft);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.raycastTarget = false;
                texts[i] = t;
            }
            TextRow layout = row.gameObject.AddComponent<TextRow>();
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
            Text t = UiKit.Label(name, parent, text, TextStyle.Body(size, color, alignment));
            t.font = font;
            if (outline)
            {
                Outline stroke = t.gameObject.AddComponent<Outline>();
                stroke.effectColor = Stroke;
                stroke.effectDistance = OutlineDistance;
                stroke.useGraphicAlpha = true;
            }
            return t;
        }

        internal static Button ArtButton(Transform parent, string name, string label, Sprite sprite, LoginArt art, Action onClick,
            int size = Size18)
        {
            Image image = UiKit.Image(name, parent, Color.white, sprite);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = UiColor.Of(Palette.Kit.Pressed);
            colors.disabledColor = ButtonDisabled;
            colors.fadeDuration = UiKitSpec.Buttons.FadeDuration;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            Text t = ArtText("Label", image.transform, label, art.heading, size, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(t.rectTransform);
            return button;
        }

        internal static InputField ArtInput(Transform parent, string name, string placeholder, bool password, int maxLength,
            UnityEngine.Rect rect, LoginArt art)
        {
            InputField input = ArtField(parent, name, placeholder, password ? InputKind.Password : InputKind.Text, maxLength, art);
            UiKit.Place((RectTransform)input.transform, ArtworkRect(rect));
            return input;
        }

        /// <summary>Ô nhập theo bộ ảnh đăng nhập, chưa đặt chỗ.</summary>
        internal static InputField ArtField(Transform parent, string name, string placeholder, InputKind kind, int maxLength, LoginArt art)
        {
            InputField input = UiKit.Input(name, parent, placeholder, kind, maxLength, FieldStyle(art));
            ((Text)input.placeholder).font = art.body;
            return input;
        }

        internal static InputStyle FieldStyle(LoginArt art)
        {
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = FieldSelected;
            colors.pressedColor = colors.selectedColor;
            return new InputStyle
            {
                Sprite = art.input,
                PixelsPerUnitMultiplier = FieldSlice,
                Font = art.heading,
                FontSize = Size16,
                Text = Ink,
                Placeholder = Hint,
                Padding = FieldPadding,
                Truncate = true,
                Caret = Ink,
                Colors = colors,
            };
        }

        internal static Toggle ArtToggle(Transform parent, string name, string label, bool on, LoginArt art) =>
            ArtToggle(parent, name, label, on, art, out _);

        /// <param name="text">chữ cạnh ô (con <c>Label</c>).</param>
        internal static Toggle ArtToggle(Transform parent, string name, string label, bool on, LoginArt art, out Text text)
        {
            RectTransform row = UiKit.Node(name, parent);
            Image box = UiKit.Image("Box", row, Color.white, art.checkOff);
            UiKit.Place(box.rectTransform, CheckBox);
            Image check = UiKit.Image("Check", box.transform, Color.white, art.checkOn);
            UiKit.Stretch(check.rectTransform);
            check.raycastTarget = false;
            text = ArtText("Label", row, label, art.heading, Size14, Ink, TextAnchor.MiddleLeft);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(CheckLabelInset, 0);
            text.raycastTarget = true;
            Toggle toggle = row.gameObject.AddComponent<Toggle>();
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
        float _scale = -1;

        void LateUpdate()
        {
            Canvas canvas = texts.Length > 0 && texts[0] != null ? texts[0].canvas : null;
            float now = canvas != null ? canvas.scaleFactor : 1;
            if (Mathf.Approximately(now, _scale)) return;
            _scale = now;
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

        void OnEnable() => _scale = -1;
    }
}
