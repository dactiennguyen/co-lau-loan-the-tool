using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.UI
{
    [Serializable]
    public sealed class Theme
    {
        public Color background = UiKit.FromArgb(UiKitSpec.ThemeColors.Background);
        public Color panel = UiKit.FromArgb(UiKitSpec.ThemeColors.Panel);
        public Color field = UiKit.FromArgb(UiKitSpec.ThemeColors.Field);
        public Color fieldBorder = UiKit.FromArgb(UiKitSpec.ThemeColors.FieldBorder);
        public Color text = UiKit.FromArgb(UiKitSpec.ThemeColors.Text);
        public Color muted = UiKit.FromArgb(UiKitSpec.ThemeColors.Muted);
        public Color primary = UiKit.FromArgb(UiKitSpec.ThemeColors.Primary);
        public Color primaryText = UiKit.FromArgb(UiKitSpec.ThemeColors.PrimaryText);
        public Color secondary = UiKit.FromArgb(UiKitSpec.ThemeColors.Secondary);
        public Color danger = UiKit.FromArgb(UiKitSpec.ThemeColors.Danger);
        public Color success = UiKit.FromArgb(UiKitSpec.ThemeColors.Success);

        public Sprite backgroundSprite;
        public Sprite panelSprite;
        public Sprite buttonSprite;
        public Sprite fieldSprite;
        public Sprite logo;
        public Font font;
    }

    public static partial class UiKit
    {
        public static readonly Theme Theme = new Theme();
        static Sprite _rounded, _circle, _glow;
        static Font _font;

        public static Font Font
        {
            get
            {
                if (Theme.font != null) return Theme.font;
                if (_font == null)
                {
                    try { _font = Resources.GetBuiltinResource<Font>(UiKitSpec.Fonts.Builtin); } catch { _font = null; }
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>(UiKitSpec.Fonts.Fallback);
                }
                return _font;
            }
        }

        public static Sprite Rounded
        {
            get
            {
                if (_rounded != null) return _rounded;
                const int size = UiKitSpec.Shapes.RoundedSize, radius = UiKitSpec.Shapes.RoundedRadius;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                        float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255);
                        px[y * size + x] = new Color32(255, 255, 255, a);
                    }
                tex.SetPixels32(px);
                tex.Apply();
                _rounded = Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), UiKitSpec.Shapes.PixelsPerUnit, 0,
                    SpriteMeshType.FullRect, new Vector4(radius + UiKitSpec.Shapes.RoundedBorderPad, radius + UiKitSpec.Shapes.RoundedBorderPad, radius + UiKitSpec.Shapes.RoundedBorderPad, radius + UiKitSpec.Shapes.RoundedBorderPad));
                _rounded.name = "Rounded";
                return _rounded;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle != null) return _circle;
                const int n = UiKitSpec.Shapes.CircleSize;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(n / 2f - d) * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                _circle = Sprite.Create(tex, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                _circle.name = "Circle";
                return _circle;
            }
        }

        /// <summary>Quầng sáng: trắng ở giữa, tắt dần ra mép; tô màu bằng <c>Image.color</c>.</summary>
        public static Sprite Glow
        {
            get
            {
                if (_glow != null) return _glow;
                const int n = UiKitSpec.Shapes.CircleSize;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float left = Mathf.Clamp01(1 - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f));
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(left * left * (3 - 2 * left) * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                _glow = Sprite.Create(tex, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                _glow.name = "Glow";
                return _glow;
            }
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            UnityEngine.Object.DontDestroyOnLoad(es);
        }

        public static Canvas Canvas(string name, int order = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiSpec.Reference;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = UiSpec.MatchHeight;
            go.AddComponent<StageCanvas>().Apply();
            return canvas;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt, float margin = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, UnityEngine.Rect r)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = r.size;
            rt.anchoredPosition = new Vector2(r.x, -r.y);
            return rt;
        }

        public static RectTransform Corner(RectTransform rt, Vector2 corner, Vector2 size, Vector2 margin)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.sizeDelta = size;
            rt.anchoredPosition = new Vector2(corner.x > 0.5f ? -margin.x : margin.x, corner.y > 0.5f ? -margin.y : margin.y);
            return rt;
        }

        public static T Free<T>(T c) where T : Component
        {
            Size(c.gameObject).ignoreLayout = true;
            return c;
        }

        public static RectTransform Center(RectTransform rt, Vector2 size, Vector2 offset = default)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
            return rt;
        }

        public static Image Image(string name, Transform parent, Color color, Sprite sprite = null)
        {
            RectTransform rt = Node(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        public static RectTransform Panel(string name, Transform parent, Vector2 size, int padding = UiKitSpec.Layout.PanelPadding, float spacing = UiKitSpec.Layout.PanelSpacing)
        {
            Image img = Image(name, parent, Theme.panel, Theme.panelSprite != null ? Theme.panelSprite : Rounded);
            RectTransform rt = Center(img.rectTransform, size);
            VerticalLayoutGroup layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform Row(string name, Transform parent, float spacing = UiKitSpec.Layout.RowSpacing, float height = UiKitSpec.Layout.RowHeight)
        {
            RectTransform rt = Node(name, parent);
            HorizontalLayoutGroup layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            Size(rt.gameObject, height: height);
            return rt;
        }

        public static LayoutElement Size(GameObject go, float height = -1, float width = -1, float flex = -1)
        {
            LayoutElement le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
            if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
            if (flex >= 0) le.flexibleWidth = flex;
            return le;
        }

        /// <summary>
        /// Chữ cho bố cục tự co giãn (LayoutGroup): phông <see cref="Font"/> trừ khi <paramref name="style"/> có phông,
        /// cỡ là pixel (không nhân tỉ lệ sân khấu), luôn ngắt dòng. Chữ đặt theo toạ độ sân khấu dùng
        /// <see cref="Txt(Transform, string, string, TextStyle, float, float, float, float, Edge)"/>.
        /// </summary>
        public static Text Label(string name, Transform parent, string text, TextStyle style)
        {
            Text t = NewText(name, parent, text, Mathf.RoundToInt(style.Size), style.Color, style.Align,
                style.Bold ? FontStyle.Bold : FontStyle.Normal);
            if (style.Font != null) t.font = style.Font;
            if (style.Outline > 0)
            {
                Outline o = t.gameObject.AddComponent<Outline>();
                o.effectColor = style.Stroke ?? Color.black;
                o.effectDistance = new Vector2(style.Outline, -style.Outline);
            }
            return t;
        }

        static Text NewText(string name, Transform parent, string text, int size, Color color, TextAnchor align, FontStyle style)
        {
            RectTransform rt = Node(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static InputField Input(string name, Transform parent, string placeholder, bool password, int maxLength = 0) =>
            Input(name, parent, placeholder, password ? InputKind.Password : InputKind.Text, maxLength);

        public static InputField Input(string name, Transform parent, string placeholder, InputKind kind = InputKind.Text,
            int maxLength = 0, InputStyle style = null)
        {
            style ??= InputStyle.Default();
            bool multiline = kind == InputKind.Multiline;

            Image bg = Image(name, parent, style.Background, style.Sprite);
            bg.pixelsPerUnitMultiplier = style.PixelsPerUnitMultiplier;
            if (style.Border.HasValue)
            {
                Outline outline = bg.gameObject.AddComponent<Outline>();
                outline.effectColor = style.Border.Value;
                outline.effectDistance = new Vector2(1, -1);
            }
            if (style.Height > 0) Size(bg.gameObject, height: style.Height);

            TextAnchor align = multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            Text InputText(string childName, string value, Color color, FontStyle fontStyle)
            {
                Text t = NewText(childName, bg.transform, value, style.FontSize, color, align, fontStyle);
                if (style.Font != null) t.font = style.Font;
                Stretch(t.rectTransform);
                t.rectTransform.offsetMin = style.Padding;
                t.rectTransform.offsetMax = -style.Padding;
                t.supportRichText = false;
                t.horizontalOverflow = multiline ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
                t.verticalOverflow = multiline || style.Truncate ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
                return t;
            }
            Text text = InputText("Text", "", style.Text, FontStyle.Normal);
            Text hint = InputText("Placeholder", placeholder, style.Placeholder, style.PlaceholderStyle);

            InputField input = bg.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = text;
            input.placeholder = hint;
            input.characterLimit = maxLength;
            input.contentType = kind switch
            {
                InputKind.Password => InputField.ContentType.Password,
                InputKind.Integer => InputField.ContentType.IntegerNumber,
                InputKind.Decimal => InputField.ContentType.DecimalNumber,
                InputKind.Email => InputField.ContentType.EmailAddress,
                _ => InputField.ContentType.Standard,
            };
            input.lineType = multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            if (kind == InputKind.Digits)
            {
                input.keyboardType = TouchScreenKeyboardType.NumberPad;
                input.onValidateInput = (_, _, c) => c >= '0' && c <= '9' ? c : '\0';
            }
            input.customCaretColor = true;
            input.caretColor = style.Caret;
            input.selectionColor = style.Selection;
            input.transition = style.Transition;
            if (style.Colors.HasValue) input.colors = style.Colors.Value;
            return input;
        }

        public static Button Button(string name, Transform parent, string label, Action onClick, bool primary = true, float height = UiKitSpec.Buttons.Height)
        {
            Image bg = Image(name, parent, primary ? Theme.primary : Theme.secondary,
                Theme.buttonSprite != null ? Theme.buttonSprite : Rounded);
            Size(bg.gameObject, height: height);
            Button button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            ColorBlock colors = button.colors;
            colors.highlightedColor = UiKitSpec.Buttons.Highlighted;
            colors.pressedColor = UiKitSpec.Buttons.Pressed;
            colors.disabledColor = UiKitSpec.Buttons.Disabled;
            colors.fadeDuration = UiKitSpec.Buttons.FadeDuration;
            button.colors = colors;
            Text t = Label("Label", bg.transform, label, TextStyle.Heading(UiKitSpec.Buttons.LabelSize, primary ? Theme.primaryText : Theme.text, TextAnchor.MiddleCenter));
            Stretch(t.rectTransform);
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        public static Button Link(string name, Transform parent, string label, Action onClick, int size = UiKitSpec.Buttons.LinkSize)
        {
            Text t = Label(name, parent, label, TextStyle.Body(size, Theme.primary, TextAnchor.MiddleCenter));
            t.raycastTarget = true;
            Size(t.gameObject, height: UiKitSpec.Buttons.LinkHeight);
            Button button = t.gameObject.AddComponent<Button>();
            button.targetGraphic = t;
            button.transition = Selectable.Transition.ColorTint;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        public static Toggle Toggle(string name, Transform parent, string label, bool on) => Toggle(name, parent, label, on, out _);

        /// <param name="text">chữ cạnh ô (con <c>Label</c>).</param>
        public static Toggle Toggle(string name, Transform parent, string label, bool on, out Text text)
        {
            RectTransform row = Row(name, parent, UiKitSpec.Toggle.RowSpacing, UiKitSpec.Toggle.RowHeight);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            Image box = Image("Box", row, Theme.field, Rounded);
            Size(box.gameObject, height: UiKitSpec.Toggle.BoxSize, width: UiKitSpec.Toggle.BoxSize);
            box.gameObject.AddComponent<Outline>().effectColor = Theme.fieldBorder;
            Image check = Image("Check", box.transform, Theme.primary, Rounded);
            Stretch(check.rectTransform, UiKitSpec.Toggle.CheckInset);

            text = Label("Label", row, label, TextStyle.Body(UiKitSpec.Toggle.LabelSize, Theme.muted));
            Size(text.gameObject, flex: 1);

            Toggle toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = on;
            return toggle;
        }

        public static Dropdown Dropdown(string name, Transform parent, int fontSize = UiKitSpec.Dropdown.FontSize)
        {
            var resources = new DefaultControls.Resources { standard = Rounded, background = Rounded, inputField = Rounded, knob = Rounded, checkmark = Rounded, dropdown = Rounded, mask = Rounded };
            GameObject go = DefaultControls.CreateDropdown(resources);
            go.name = name;
            go.transform.SetParent(parent, false);
            Dropdown dropdown = go.GetComponent<Dropdown>();
            ((Image)dropdown.targetGraphic).color = Theme.field;
            go.AddComponent<Outline>().effectColor = Theme.fieldBorder;
            foreach (Text t in go.GetComponentsInChildren<Text>(true))
            {
                t.font = Font;
                t.fontSize = fontSize;
                t.color = Theme.text;
            }
            RectTransform arrow = DropdownArrow(dropdown);
            if (arrow != null)
            {
                arrow.GetComponent<Image>().enabled = false;
                Text a = Label("Glyph", arrow, UiKitSpec.Dropdown.ArrowGlyph, TextStyle.Body(fontSize, Theme.muted, TextAnchor.MiddleCenter));
                Stretch(a.rectTransform);
            }
            RectTransform template = dropdown.template;
            if (template != null)
            {
                template.GetComponent<Image>().color = Theme.panel;
                template.sizeDelta = new Vector2(template.sizeDelta.x, UiKitSpec.Dropdown.TemplateHeight);
                var item = dropdown.itemText != null ? (RectTransform)dropdown.itemText.transform.parent : null;
                if (item != null)
                {
                    item.sizeDelta = new Vector2(0, fontSize + UiKitSpec.Dropdown.ItemPad);
                    Toggle row = item.GetComponent<Toggle>();
                    if (row != null && row.targetGraphic is Image bg) bg.color = Theme.field;
                    if (row != null && row.graphic is Image check) check.color = Theme.primary;
                }
                ScrollRect list = template.GetComponent<ScrollRect>();
                if (list != null && list.content != null) list.content.sizeDelta = new Vector2(0, fontSize + UiKitSpec.Dropdown.ItemPad);
            }
            return dropdown;
        }

        /// <summary>
        /// Ô mũi tên của hộp chọn dựng bằng <see cref="DefaultControls.CreateDropdown"/>: con trực tiếp không phải chữ đang chọn
        /// (<see cref="UnityEngine.UI.Dropdown.captionText"/>) và không phải <see cref="UnityEngine.UI.Dropdown.template"/>.
        /// </summary>
        public static RectTransform DropdownArrow(Dropdown dropdown)
        {
            Transform caption = dropdown.captionText != null ? dropdown.captionText.transform : null;
            foreach (Transform child in dropdown.transform)
                if (child != caption && child != dropdown.template) return (RectTransform)child;
            return null;
        }

        public static void Spacer(Transform parent, float height)
        {
            RectTransform rt = Node("Spacer", parent);
            Size(rt.gameObject, height: height);
        }

        public static Color FromArgb(uint argb) =>
            new Color32((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, (byte)(argb >> 24));

        public static uint ToArgb(Color c)
        {
            Color32 k = c;
            return ((uint)k.a << 24) | ((uint)k.r << 16) | ((uint)k.g << 8) | k.b;
        }
    }

    public static class StageSize
    {
        internal static Vector2Int? ScreenOverride;
        /// <summary>Mock: vùng an toàn giả (điểm ảnh, gốc dưới-trái như <c>Screen.safeArea</c>) của màn <see cref="ScreenOverride"/>; null là cả màn.</summary>
        internal static Rect? SafeAreaOverride;

        static Vector2Int ScreenPixels => ScreenOverride ?? new Vector2Int(Screen.width, Screen.height);

        static Rect SafeArea => ScreenOverride is Vector2Int o ? SafeAreaOverride ?? new Rect(0, 0, o.x, o.y) : Screen.safeArea;

        public static (int w, int h) Of(int screenWidth, int screenHeight) => Of(screenWidth, screenHeight, StageMode.Portrait);

        // com.tlgdx.twelvelord.sqo: tối thiểu ngang 960×500, dọc 500×889 (HudStageSpec), cạnh còn lại theo tỉ lệ màn hình.
        public static (int w, int h) Of(int screenWidth, int screenHeight, bool portrait)
        {
            if (screenWidth <= 0 || screenHeight <= 0)
                return portrait ? ((int)HudStageSpec.Height, (int)HudStageSpec.Width) : ((int)HudStageSpec.Width, (int)HudStageSpec.Height);
            long w = screenWidth, h = screenHeight;
            long mw = portrait ? HudStageSpec.PortraitMinWidth : HudStageSpec.MinWidth, mh = portrait ? HudStageSpec.PortraitMinHeight : HudStageSpec.MinHeight;
            return mh * w >= mw * h ? ((int)(mh * w / h), (int)mh) : ((int)mw, (int)(mw * h / w));
        }

        public static (int w, int h) Current()
        {
            Vector2Int s = ScreenPixels;
            bool portrait = StageMode.Portrait;
            // Khi vừa đổi hướng, Screen có thể còn kích thước cũ một hai khung hình: lấy theo hướng đã chọn.
            if (portrait != s.y > s.x) s = new Vector2Int(s.y, s.x);
            else if (Insets() is (float top, float bottom)) s.y = Mathf.Max(1, Mathf.RoundToInt(s.y - top - bottom));
            return Of(s.x, s.y, portrait);
        }

        /// <summary>
        /// Phần trên (tai thỏ, Dynamic Island) và dưới (thanh home) phải chừa khi chơi dọc, theo điểm ảnh (<c>Screen.safeArea</c>): vùng game
        /// là phần giữa, như vùng game 1080×2307 Android tự cắt trên máy đo. iOS vẽ cả dưới tai thỏ nên không chừa thì cả khung bị kéo lên.
        /// null khi chơi ngang (lề hai bên lo riêng bằng <see cref="SafeInset"/>), khi mock không giả vùng an toàn, hay khi màn chưa xoay xong.
        /// </summary>
        public static (float top, float bottom)? Insets() => PortraitInsets(ScreenPixels, SafeArea, StageMode.Portrait);

        /// <summary><see cref="Insets"/> của một màn <paramref name="screen"/> (điểm ảnh) có vùng an toàn <paramref name="safe"/>.</summary>
        public static (float top, float bottom)? PortraitInsets(Vector2Int screen, Rect safe, bool portrait)
        {
            if (!portrait || screen.y <= screen.x) return null;
            float top = Mathf.Max(0, screen.y - safe.yMax), bottom = Mathf.Max(0, safe.yMin);
            if (top <= 0 && bottom <= 0 || top + bottom >= screen.y / 2f) return null;
            return (top, bottom);
        }

        /// <summary>Chiều cao vùng game theo điểm ảnh (cả màn khi không chừa).</summary>
        public static float AreaPixels() => Insets() is (float top, float bottom) ? ScreenPixels.y - top - bottom : ScreenPixels.y;

        /// <summary>
        /// Chiều cao canvas: vùng game cao đúng <c>stage h × Scale</c>, phần chừa trên dưới cộng thêm theo cùng tỉ lệ (nền vẫn phủ cả màn).
        /// </summary>
        public static float CanvasHeight()
        {
            float h = Current().h * HudStageSpec.Scale;
            return Insets() != null ? h * ScreenPixels.y / AreaPixels() : h;
        }

        /// <summary>Phần chừa trên, dưới của <see cref="Insets"/> đổi ra đơn vị một canvas cao <paramref name="canvasHeight"/>; (0, 0) khi không chừa.</summary>
        public static (float top, float bottom) InsetsOnCanvas(float canvasHeight) => OnCanvas(Insets(), canvasHeight, ScreenPixels.y);

        public static (float top, float bottom) OnCanvas((float top, float bottom)? insets, float canvasHeight, float screenHeight) =>
            insets is (float top, float bottom) && screenHeight > 0
                ? (top * canvasHeight / screenHeight, bottom * canvasHeight / screenHeight)
                : (0, 0);

        /// <summary>
        /// Phần chừa trên theo đơn vị sân khấu cho một món từ x <paramref name="left"/> tới <paramref name="right"/>: 0 khi không chừa, hay khi
        /// lỗ camera nằm đúng khoảng đó (Android). Tai thỏ và Dynamic Island của iPhone luôn ở giữa.
        /// </summary>
        public static float TopInset(float left, float right)
        {
            if (!(Insets() is (float top, _))) return 0;
            if (ScreenOverride == null && Application.platform == RuntimePlatform.Android
                && CutoutIn(Screen.cutouts, left / Current().w * Screen.width, right / Current().w * Screen.width, Screen.height - top)) return 0;
            return top * Current().h / AreaPixels();
        }

        /// <summary>Có lỗ camera (điểm ảnh, gốc dưới-trái) chạm khoảng <paramref name="left"/>–<paramref name="right"/>, phía trên <paramref name="bottom"/>.</summary>
        public static bool CutoutIn(Rect[] cutouts, float left, float right, float bottom)
        {
            foreach (Rect c in cutouts)
                if (c.xMax > left && c.xMin < right && c.yMax > bottom) return true;
            return false;
        }

        /// <summary>Lề an toàn (tai thỏ) lớn hơn của hai bên, theo đơn vị sân khấu.</summary>
        public static float SafeInset() =>
            Screen.height > 0 ? Mathf.Max(Screen.safeArea.xMin, Screen.width - Screen.safeArea.xMax) * Current().h / AreaPixels() : 0;
    }

    /// <summary>
    /// Hướng màn hình của phiên chơi. Như game gốc (AndroidLauncher.onCreate đọc files/orientation.txt, Cài đặt › MÀN HÌNH ›
    /// Hướng "áp dụng sau khi mở lại game"), hướng chỉ đọc một lần lúc mở game; mock thì theo kích thước giả (cao &gt; rộng = dọc).
    /// </summary>
    public static class StageMode
    {
        public const int Landscape = 0, PortraitValue = 1;
        static int? _boot;

        public static bool Portrait
        {
            get
            {
                if (StageSize.ScreenOverride is Vector2Int o) return o.y > o.x;
                return Boot == PortraitValue;
            }
        }

        /// <summary>Chạy batch (test, mock) thì bỏ hướng đã lưu trong PlayerPrefs dùng chung với Editor: luôn ngang, dọc chỉ qua ScreenOverride.</summary>
        static int Boot => _boot ??= Application.isBatchMode ? Landscape : UiPrefs.Orientation;

        /// <summary>Hướng đã lưu khác hướng đang chạy: cần mở lại game.</summary>
        public static bool NeedsRestart(int chosen) => chosen != Boot;

        /// <summary>Gọi một lần lúc mở game: dọc = khoá dọc (setRequestedOrientation 7), ngang = xoay theo cảm biến ngang (6).</summary>
        public static void ApplyScreen()
        {
            if (Application.isEditor) return;
            if (Boot == PortraitValue)
            {
                Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToPortrait = true;
                Screen.orientation = ScreenOrientation.Portrait;
            }
            else
            {
                Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
        }
    }

    /// <summary>Tuỳ chọn lưu trong PlayerPrefs (khoá <c>cllt.*</c>); phần Kit cần (hướng màn hình) ở đây, còn lại ở <c>HudPrefs</c>.</summary>
    public static class UiPrefs
    {
        public static string Get(string key, string def)
        {
            try { return PlayerPrefs.GetString("cllt." + key, def); } catch { return def; }
        }

        public static void Set(string key, string value)
        {
            try { PlayerPrefs.SetString("cllt." + key, value); PlayerPrefs.Save(); } catch { }
        }

        /// <summary>Hướng đã chọn trong Cài đặt (<see cref="StageMode.Landscape"/>, <see cref="StageMode.PortraitValue"/>).</summary>
        public static int Orientation
        {
            get => int.TryParse(Get("orientation", "0"), out int v) ? v : 0;
            set => Set("orientation", value.ToString());
        }
    }

    sealed class StageCanvas : MonoBehaviour
    {
        CanvasScaler _scaler;

        public void Apply()
        {
            if (_scaler == null) _scaler = GetComponent<CanvasScaler>();
            if (_scaler == null) return;
            float h = StageSize.CanvasHeight();
            if (!Mathf.Approximately(_scaler.referenceResolution.y, h)) _scaler.referenceResolution = new Vector2(UiSpec.Reference.x, h);
        }

        void Update() => Apply();
    }

    /// <summary>
    /// Đặt nút gốc các màn (<c>Screens</c>) vào vùng game của <see cref="StageSize.Insets"/>: chơi dọc chừa tai thỏ trên và thanh home dưới,
    /// còn lại cả canvas. Chạy mỗi khung vì vùng an toàn đổi khi màn xoay xong.
    /// </summary>
    public sealed class SafeAreaFit : MonoBehaviour
    {
        RectTransform _rt, _canvas;

        void Update()
        {
            if (_rt == null) _rt = (RectTransform)transform;
            if (_canvas == null) _canvas = transform.parent as RectTransform;
            if (_canvas == null) return;
            (float top, float bottom) = StageSize.InsetsOnCanvas(_canvas.rect.height);
            Vector2 min = new Vector2(0, bottom), max = new Vector2(0, -top);
            if (_rt.offsetMin != min) _rt.offsetMin = min;
            if (_rt.offsetMax != max) _rt.offsetMax = max;
        }
    }

    /// <summary>
    /// Nút trong một màn (cảnh bản đồ) phủ lại cả màn hình: bù đúng phần <see cref="SafeAreaFit"/> chừa ở nút <c>Screens</c>, để nền và ô
    /// bản đồ vẽ cả dưới tai thỏ / Dynamic Island và thanh home; HUD vẫn ở vùng an toàn. Nút phải giãn kín cha, cha giãn kín <c>Screens</c>.
    /// </summary>
    public sealed class SafeAreaBleed : MonoBehaviour
    {
        RectTransform _rt, _canvas;

        void OnEnable() => Apply();

        void Update() => Apply();

        void Apply()
        {
            if (_rt == null) _rt = (RectTransform)transform;
            if (_canvas == null && GetComponentInParent<Canvas>() is Canvas c) _canvas = c.rootCanvas.transform as RectTransform;
            if (_canvas == null) return;
            (float top, float bottom) = StageSize.InsetsOnCanvas(_canvas.rect.height);
            Vector2 min = new Vector2(0, -bottom), max = new Vector2(0, top);
            if (_rt.offsetMin != min) _rt.offsetMin = min;
            if (_rt.offsetMax != max) _rt.offsetMax = max;
        }
    }
}
