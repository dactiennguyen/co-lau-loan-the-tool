using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>
    /// Màu và hình nền của giao diện. Mặc định là bộ màu tạm, trung tính. Khi có hình được cấp phép,
    /// gán các Sprite vào đây (hoặc qua <see cref="GameApp"/>) để thay toàn bộ giao diện mà không sửa màn hình.
    /// </summary>
    [Serializable]
    public sealed class Theme
    {
        public Color background = new Color32(0x14, 0x17, 0x1F, 0xFF);
        public Color panel = new Color32(0x1E, 0x23, 0x2E, 0xF2);
        public Color field = new Color32(0x10, 0x13, 0x1A, 0xFF);
        public Color fieldBorder = new Color32(0x3A, 0x42, 0x55, 0xFF);
        public Color text = new Color32(0xEC, 0xEF, 0xF4, 0xFF);
        public Color muted = new Color32(0x9A, 0xA3, 0xB5, 0xFF);
        public Color primary = new Color32(0xD9, 0x8E, 0x2B, 0xFF);
        public Color primaryText = new Color32(0x1A, 0x12, 0x06, 0xFF);
        public Color secondary = new Color32(0x2D, 0x34, 0x44, 0xFF);
        public Color danger = new Color32(0xF0, 0x6A, 0x6A, 0xFF);
        public Color success = new Color32(0x6B, 0xD3, 0x8B, 0xFF);

        public Sprite backgroundSprite;
        public Sprite panelSprite;
        public Sprite buttonSprite;
        public Sprite fieldSprite;
        public Sprite logo;
        public Font font;
    }

    /// <summary>Dựng các phần tử uGUI bằng code, không cần prefab hay hình có sẵn.</summary>
    public static class UiKit
    {
        public static Theme Theme = new Theme();
        static Sprite rounded;
        static Font font;

        public static Font Font
        {
            get
            {
                if (Theme.font != null) return Theme.font;
                if (font == null)
                {
                    try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { font = null; }
                    if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return font;
            }
        }

        /// <summary>Hình chữ nhật bo góc trắng, cắt 9 mảnh, để tô màu cho nền, nút, ô nhập.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int size = 64, radius = 14;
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
                rounded = Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
                rounded.name = "Rounded";
                return rounded;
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
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiSpec.Reference;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = UiSpec.MatchHeight;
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

        /// <summary>Đặt theo (x, y, rộng, cao) tính từ góc trên-trái của cha, như số đo trong <see cref="UiSpec"/>.</summary>
        public static RectTransform Place(RectTransform rt, UnityEngine.Rect r)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = r.size;
            rt.anchoredPosition = new Vector2(r.x, -r.y);
            return rt;
        }

        /// <summary>Đặt theo mép màn: <paramref name="corner"/> (0,1) là trên-trái, (1,1) trên-phải…; margin tính vào trong.</summary>
        public static RectTransform Corner(RectTransform rt, Vector2 corner, Vector2 size, Vector2 margin)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.sizeDelta = size;
            rt.anchoredPosition = new Vector2(corner.x > 0.5f ? -margin.x : margin.x, corner.y > 0.5f ? -margin.y : margin.y);
            return rt;
        }

        /// <summary>Không bị xếp lại bởi layout của cha.</summary>
        public static T Free<T>(T c) where T : Component
        {
            Size(c.gameObject).ignoreLayout = true;
            return c;
        }

        /// <summary>Hộp thông báo giữa màn có nền tối phía sau. Bấm nút thì đóng.</summary>
        public static GameObject Notice(Transform canvas, string title, string body, string button = "Đóng", Action onClose = null)
        {
            Image dim = Image("Notice", canvas, new Color(0, 0, 0, 0.45f));
            Stretch(dim.rectTransform);
            Image box = Image("Box", dim.transform, Theme.panelSprite != null ? Color.white : (Color)new Color32(0xF2, 0xF5, 0xFA, 0xFF),
                Theme.panelSprite != null ? Theme.panelSprite : Rounded);
            Center(box.rectTransform, UiSpec.Notice.Size);
            var dark = new Color32(0x1A, 0x24, 0x4A, 0xFF);
            Text t = Label("Title", box.transform, title, UiSpec.Notice.TitleFont, dark, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(t.rectTransform, new UnityEngine.Rect(0, 14, UiSpec.Notice.Size.x, 32));
            Text b = Label("Body", box.transform, body, UiSpec.Notice.BodyFont, dark, TextAnchor.UpperCenter);
            Place(b.rectTransform, new UnityEngine.Rect(24, 50, UiSpec.Notice.Size.x - 48, 60));
            GameObject go = dim.gameObject;
            Button ok = Button("Close", box.transform, button, () => { UnityEngine.Object.Destroy(go); onClose?.Invoke(); }, false, UiSpec.Notice.ButtonSize.y);
            Free(ok);
            Place((RectTransform)ok.transform, new UnityEngine.Rect((UiSpec.Notice.Size.x - UiSpec.Notice.ButtonSize.x) / 2,
                UiSpec.Notice.Size.y - UiSpec.Notice.ButtonSize.y - 14, UiSpec.Notice.ButtonSize.x, UiSpec.Notice.ButtonSize.y));
            ok.GetComponentInChildren<Text>().fontSize = UiSpec.Notice.ButtonFont;
            return go;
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
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        /// <summary>Khung nội dung có xếp dọc các con.</summary>
        public static RectTransform Panel(string name, Transform parent, Vector2 size, int padding = 32, float spacing = 14)
        {
            Image img = Image(name, parent, Theme.panel, Theme.panelSprite != null ? Theme.panelSprite : Rounded);
            RectTransform rt = Center(img.rectTransform, size);
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform Row(string name, Transform parent, float spacing = 12, float height = 48)
        {
            RectTransform rt = Node(name, parent);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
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
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
            if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
            if (flex >= 0) le.flexibleWidth = flex;
            return le;
        }

        public static Text Label(string name, Transform parent, string text, int size = 20, Color? color = null,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color ?? Theme.text;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static InputField Input(string name, Transform parent, string placeholder, bool password = false, int maxLength = 0)
        {
            Image bg = Image(name, parent, Theme.field, Theme.fieldSprite != null ? Theme.fieldSprite : Rounded);
            var outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = Theme.fieldBorder;
            outline.effectDistance = new Vector2(1, -1);
            Size(bg.gameObject, height: 52);

            Text text = Label("Text", bg.transform, "", 20);
            Stretch(text.rectTransform, 0);
            text.rectTransform.offsetMin = new Vector2(16, 6);
            text.rectTransform.offsetMax = new Vector2(-16, -6);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            Text ph = Label("Placeholder", bg.transform, placeholder, 20, Theme.muted, TextAnchor.MiddleLeft, FontStyle.Italic);
            Stretch(ph.rectTransform, 0);
            ph.rectTransform.offsetMin = new Vector2(16, 6);
            ph.rectTransform.offsetMax = new Vector2(-16, -6);

            var input = bg.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = text;
            input.placeholder = ph;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            input.characterLimit = maxLength;
            input.caretColor = Theme.text;
            input.selectionColor = new Color(Theme.primary.r, Theme.primary.g, Theme.primary.b, 0.35f);
            return input;
        }

        public static Button Button(string name, Transform parent, string label, Action onClick, bool primary = true, float height = 52)
        {
            Image bg = Image(name, parent, primary ? Theme.primary : Theme.secondary,
                Theme.buttonSprite != null ? Theme.buttonSprite : Rounded);
            Size(bg.gameObject, height: height);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            Text t = Label("Label", bg.transform, label, 20, primary ? Theme.primaryText : Theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform);
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        /// <summary>Chữ bấm được (liên kết), ví dụ "Chưa có tài khoản? Đăng ký".</summary>
        public static Button Link(string name, Transform parent, string label, Action onClick, int size = 18)
        {
            Text t = Label(name, parent, label, size, Theme.primary, TextAnchor.MiddleCenter);
            t.raycastTarget = true;
            Size(t.gameObject, height: 32);
            var button = t.gameObject.AddComponent<Button>();
            button.targetGraphic = t;
            button.transition = Selectable.Transition.ColorTint;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        /// <summary>Ô tích: một nút có ô vuông và chữ.</summary>
        public static Toggle Toggle(string name, Transform parent, string label, bool on)
        {
            RectTransform row = Row(name, parent, 10, 32);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            // Ô vuông giữ đúng cỡ của nó, không bị kéo cao theo hàng (dòng chữ hai hàng).
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            Image box = Image("Box", row, Theme.field, Rounded);
            Size(box.gameObject, height: 26, width: 26);
            box.gameObject.AddComponent<Outline>().effectColor = Theme.fieldBorder;
            Image check = Image("Check", box.transform, Theme.primary, Rounded);
            Stretch(check.rectTransform, 6);

            Text t = Label("Label", row, label, 18, Theme.muted);
            Size(t.gameObject, flex: 1);

            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = on;
            return toggle;
        }

        /// <summary>Ô chọn một trong danh sách (dropdown), dùng cho ngày/tháng/năm sinh.</summary>
        public static Dropdown Dropdown(string name, Transform parent, int fontSize = 20)
        {
            var resources = new DefaultControls.Resources { standard = Rounded, background = Rounded, inputField = Rounded, knob = Rounded, checkmark = Rounded, dropdown = Rounded, mask = Rounded };
            GameObject go = DefaultControls.CreateDropdown(resources);
            go.name = name;
            go.transform.SetParent(parent, false);
            var dropdown = go.GetComponent<Dropdown>();
            ((Image)dropdown.targetGraphic).color = Theme.field;
            go.AddComponent<Outline>().effectColor = Theme.fieldBorder;
            foreach (Text t in go.GetComponentsInChildren<Text>(true))
            {
                t.font = Font;
                t.fontSize = fontSize;
                t.color = Theme.text;
            }
            // Mũi tên: tam giác nhỏ bằng chữ, vì không có hình mũi tên riêng.
            Transform arrow = go.transform.Find("Arrow");
            if (arrow != null)
            {
                arrow.GetComponent<Image>().enabled = false;
                Text a = Label("Glyph", arrow, "▾", fontSize, Theme.muted, TextAnchor.MiddleCenter);
                Stretch(a.rectTransform);
            }
            Transform template = go.transform.Find("Template");
            if (template != null)
            {
                template.GetComponent<Image>().color = Theme.panel;
                var rt = (RectTransform)template;
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, 220);
                Transform item = template.Find("Viewport/Content/Item");
                if (item != null)
                {
                    ((RectTransform)item).sizeDelta = new Vector2(0, fontSize + 14);
                    var bg = item.Find("Item Background")?.GetComponent<Image>();
                    if (bg != null) bg.color = Theme.field;
                    var check = item.Find("Item Checkmark")?.GetComponent<Image>();
                    if (check != null) check.color = Theme.primary;
                }
                Transform content = template.Find("Viewport/Content");
                if (content != null) ((RectTransform)content).sizeDelta = new Vector2(0, fontSize + 14);
            }
            return dropdown;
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
}
