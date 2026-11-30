using System;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Phần vẽ chung của màn đăng nhập (com.mh.sqht) và đăng ký (com.g.e.sqfx). Mọi màu và phông lấy từ skin
    /// <c>com.g.sqe.a()</c> (0x26513e0) và bảng màu <c>com.tlgdx.twelvelord.sqb</c> (clinit 0x2544304);
    /// bảng đầy đủ ở docs/app/ui-colors.md. Cỡ stage × 1,2 = cỡ canvas. [Đo code]
    /// </summary>
    static class AuthArtwork
    {
        /// <summary>Chữ ô nhập: skin TextField "default"/"tf-14" fontColor = <c>sqb.p</c> = Color.valueOf("0b1b59"). [Đo code]</summary>
        internal static readonly Color Ink = new Color32(0x0B, 0x1B, 0x59, 255);
        /// <summary>Gợi ý ô nhập: messageFontColor = Color.DARK_GRAY (0x3f3f3f), phông regular16. [Đo code com.g.sqe.a()]</summary>
        internal static readonly Color Hint = new Color32(0x3F, 0x3F, 0x3F, 255);
        /// <summary>Viền chữ của các phông "bd" (chelthmbd14/16/18): borderColor Color.BLACK (jadx com.mh.sqey). [Đo code]</summary>
        internal static readonly Color Stroke = Color.black;
        /// <summary>Chữ liên kết Điều khoản: Label lb-white-14 + setColor(Color.BLUE) = 0000ff (sqht.create 0xe41598). [Đo code]</summary>
        internal static readonly Color Link = new Color32(0x00, 0x00, 0xFF, 255);
        /// <summary>Cỡ canvas của phông 14/16/18 stage (× 1,2).</summary>
        internal const int Size14 = 17, Size16 = 19, Size18 = 22;
        internal static readonly Color ErrorColor = new Color32(165, 28, 28, 255);

        internal static Text Chrome(RectTransform root, GameApp app, LoginArt art)
        {
            var background = UiKit.Image("AuthBackground", root, Color.white, art.background);
            UiKit.Stretch(background.rectTransform);
            background.raycastTarget = false;

            var age = UiKit.Image("Age", root, Color.white, art.age);
            UiKit.Corner(age.rectTransform, new Vector2(0, 1), UiSpec.Chrome.AgeSize, UiSpec.Chrome.AgeMargin);
            age.raycastTarget = false;

            // Logo gốc đã được bỏ khỏi kho theo yêu cầu; dùng tên dự án hiện tại.
            var title = ArtText("GameTitle", root, app.title, art.heading, 30, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Corner(title.rectTransform, new Vector2(0.5f, 1), new Vector2(400, 70), new Vector2(0, 24));
            // "Phiên bản: 1.1.2": Label lb-white-16 = chelthm16 (đậm) trắng, không viền (sqht.create 0xe477c0). [Đo code]
            var version = ArtText("Version", root, $"Phiên bản: {GameApp.Version}", art.heading, Size16,
                Color.white, TextAnchor.UpperRight);
            UiKit.Corner(version.rectTransform, new Vector2(1, 1), new Vector2(300, 28), UiSpec.Chrome.VersionMargin);
            // "Thoát game": com.g.sqe.b(text, "btn-red-new-16") = chelthmbd16 trắng viền BLACK (sqht.create 0xe4880c). [Đo code]
            var quit = ArtButton(root, "Quit", "Thoát game", art.red, art, () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }, Size16);
            UiKit.Corner((RectTransform)quit.transform, new Vector2(1, 1), UiSpec.Chrome.QuitSize, UiSpec.Chrome.QuitMargin);

            // "FPS: n | Ping: nms" (com.mh.x.sqn.a): Label com.g.t.sqdo, style com.g.sqe.D = "lb-while-bd-14"
            // = chelthmbd14 trắng viền BLACK, không đổi màu trong act(). [Đo code]
            var fps = ArtText("Fps", root, "", art.heading, Size14, Color.white, TextAnchor.LowerLeft, true);
            UiKit.Corner(fps.rectTransform, new Vector2(0, 0), new Vector2(300, 28), new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
            return fps;
        }

        internal static RectTransform Panel(RectTransform root, LoginArt art, string name, string title, Vector2 size, Vector2 offset)
        {
            var panelImage = UiKit.Image(name, root, Color.white, art.panel);
            var panel = UiKit.Center(panelImage.rectTransform, size, offset);
            // Tiêu đề khung: Label "lb-while-bd-18" = chelthmbd18 trắng viền BLACK (sqht.create 0xe38784). [Đo code]
            var heading = ArtText("Title", panel, title, art.heading, Size18,
                Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Place(heading.rectTransform, UiSpec.Login.ArtworkTitle);

            return panel;
        }

        /// <summary>
        /// Dòng đồng ý: hai hàng, mỗi hàng một Label "lb-regular-14" + setColor(BLACK) (chelthm_regular 14 đen) và một Label
        /// "lb-white-14" + setColor(BLUE) (chelthm 14 đậm, 0000ff): "Tôi đã đọc và đồng ý với " + "Điều khoản", " và " +
        /// "Chính sách bảo mật." (sqht.create 0xe40b9c…0xe427e0). [Đo code]
        /// </summary>
        internal static Toggle Agreement(RectTransform panel, LoginArt art, UnityEngine.Rect rect)
        {
            var agree = ArtToggle(panel, "Agree", "", true, art);
            UiKit.Place((RectTransform)agree.transform, ArtworkRect(rect));
            UiKit.Place(agree.targetGraphic.rectTransform, new UnityEngine.Rect(0, 4, 25, 25));
            var label = agree.transform.Find("Label").GetComponent<Text>();
            label.text = "";
            float line = rect.height / 2;
            Runs(agree.transform, art.body, art.heading, 29, 0, line, "Tôi đã đọc và đồng ý với ", "Điều khoản");
            Runs(agree.transform, art.body, art.heading, 36, line, line, " và ", "Chính sách bảo mật.");
            return agree;
        }

        /// <summary>
        /// Một hàng chữ nối tiếp: các phần ở chỉ số chẵn chelthm_regular 14 đen, chỉ số lẻ chelthm 14 đậm màu <see cref="Link"/>,
        /// như các Label đặt cạnh nhau trong HorizontalGroup của game.
        /// </summary>
        internal static RectTransform Runs(Transform parent, Font regular, Font bold, float x, float y, float height, params string[] parts)
        {
            var row = UiKit.Place(UiKit.Node("Runs", parent), new UnityEngine.Rect(x, y, 10, height));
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
            rect.y += UiSpec.Login.ArtworkTop;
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
                stroke.effectDistance = new Vector2(1, -1);
                stroke.useGraphicAlpha = true;
            }
            return t;
        }

        /// <summary>Nút ảnh có chữ chelthm đậm trắng viền BLACK; cỡ mặc định 22 = chelthmbd18 (style "orange"/"green"). [Đo code]</summary>
        internal static Button ArtButton(Transform parent, string name, string label, Sprite sprite, LoginArt art, Action onClick,
            int size = Size18)
        {
            var image = UiKit.Image(name, parent, Color.white, sprite);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1);
            colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.65f);
            colors.fadeDuration = 0.08f;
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

        /// <summary>
        /// Ô nhập: TextField style "default" = font chelthm16 (đậm) màu <c>sqb.p</c> 0b1b59, gợi ý regular16 (chelthm_regular)
        /// Color.DARK_GRAY (sqht.create 0xe38bb0 / 0xe3a294 → com.g.sqe.a() 0x2656b10…0x2657b50). [Đo code]
        /// </summary>
        internal static InputStyle FieldStyle(LoginArt art)
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(0.94f, 0.98f, 1, 1);
            colors.pressedColor = colors.selectedColor;
            return new InputStyle
            {
                // Nền khung-12 (sqh.cu) như TextField "default" (com.d.sqk.aH, NinePatch 10/10/10/10, com.mh.q.sqk pad 18,
                // tỉ lệ 0,8 ở 0x2438f6c); hệ số 9 mảnh như màn đăng ký. [Đo code ảnh; hệ số: Còn mở]
                sprite = art.input,
                pixelsPerUnitMultiplier = 1f / .48f,
                font = art.heading,
                fontSize = Size16,
                text = Ink,
                placeholder = Hint,
                padding = new Vector2(12, 4),
                truncate = true,
                caret = Ink,
                colors = colors,
            };
        }

        /// <summary>Ô đánh dấu; chữ mặc định theo CheckBox "default" = chelthm14 (đậm) màu <c>sqb.p</c> 0b1b59. [Đo code com.g.sqe.a()]</summary>
        internal static Toggle ArtToggle(Transform parent, string name, string label, bool on, LoginArt art)
        {
            var row = UiKit.Node(name, parent);
            var box = UiKit.Image("Box", row, Color.white, art.checkOff);
            UiKit.Place(box.rectTransform, new UnityEngine.Rect(0, 0, 25, 25));
            var check = UiKit.Image("Check", box.transform, Color.white, art.checkOn);
            UiKit.Stretch(check.rectTransform);
            check.raycastTarget = false;
            var text = ArtText("Label", row, label, art.heading, Size14, Ink, TextAnchor.MiddleLeft);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(29, 0);
            text.raycastTarget = true;
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.isOn = on;
            return toggle;
        }
    }

    /// <summary>
    /// Đặt các Text con nối tiếp theo bề rộng thật. Bề rộng đo lúc dựng màn sai khi canvas đổi tỉ lệ sau đó (chữ dài thiếu vài
    /// điểm ảnh), nên đo lại mỗi khi tỉ lệ canvas đổi.
    /// </summary>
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
                UiKit.Place(t.rectTransform, new UnityEngine.Rect(x, 0, w + 2, h));
                x += w;
            }
            ((RectTransform)transform).sizeDelta = new Vector2(x, h);
        }

        void OnEnable() => scale = -1;
    }
}
