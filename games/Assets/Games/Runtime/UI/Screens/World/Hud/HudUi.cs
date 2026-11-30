using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>Góc màn mà một phần tử HUD bám theo (game dùng ExtendViewport: cao 500 cố định, rộng giãn).</summary>
    enum Edge { TL, TR, BL, BR, T, B, C }

    /// <summary>
    /// Dựng phần tử HUD theo số đo của game. Mọi số là đơn vị stage 1068 × 500 của máy chụp (y tính từ <b>trên</b> xuống, như
    /// số đo trên ảnh chụp và lệnh vẽ J2ME); <see cref="Edge"/> chọn góc phần tử bám theo khi màn rộng khác 1068. Canvas Unity
    /// cao 600 nên nhân <see cref="S"/> = 1,2.
    /// </summary>
    static class Hu
    {
        public const float S = 600f / 500f, W0 = 1068, H0 = 500;

        static HudArt art;
        public static HudArt Art => art != null ? art : art = HudArt.Load();

        static Vector2 Anchor(Edge e) => e switch
        {
            Edge.TL => new Vector2(0, 1),
            Edge.TR => new Vector2(1, 1),
            Edge.BL => new Vector2(0, 0),
            Edge.BR => new Vector2(1, 0),
            Edge.T => new Vector2(0.5f, 1),
            Edge.B => new Vector2(0.5f, 0),
            _ => new Vector2(0.5f, 0.5f),
        };

        /// <summary>
        /// Đặt hộp (x, y, w, h) đo trên stage 1068 × 500; neo theo <paramref name="e"/>. Với <see cref="Edge.TL"/> số tính từ góc
        /// trên-trái của cha, nên dùng được cho con của cửa sổ.
        /// </summary>
        public static RectTransform Put(RectTransform rt, Edge e, float x, float y, float w, float h)
        {
            Vector2 a = Anchor(e);
            rt.anchorMin = rt.anchorMax = a;
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h) * S;
            rt.anchoredPosition = new Vector2((x - a.x * W0) * S, ((1 - a.y) * H0 - y) * S);
            return rt;
        }

        public static RectTransform Put(RectTransform rt, float x, float y, float w, float h) => Put(rt, Edge.TL, x, y, w, h);

        public static RectTransform Node(Transform parent, string name, float x, float y, float w, float h, Edge e = Edge.TL) =>
            Put(UiKit.Node(name, parent), e, x, y, w, h);

        public static RectTransform Fill(Transform parent, string name) => UiKit.Stretch(UiKit.Node(name, parent));

        /// <summary>Ảnh <paramref name="key"/> vẽ nguyên cỡ hộp. Không có ảnh thì là ô xám mờ để vẫn thấy chỗ.</summary>
        public static Image Img(Transform parent, string name, string key, float x, float y, float w, float h, Edge e = Edge.TL)
        {
            Sprite s = (Art != null ? Art.Get(key) : null) ?? ItemArt.ForKey(key); // MOCK DATA: mọi hình items/i<N> (ItemArt)
            Image img = UiKit.Image(name, parent, s != null ? Color.white : new Color(1, 1, 1, 0.25f), s);
            img.raycastTarget = false;
            Put(img.rectTransform, e, x, y, w, h);
            return img;
        }

        /// <summary>Ảnh 9 mảnh: lề (trái, phải, trên, dưới) theo đơn vị gốc của game, vẽ đúng tỉ lệ stage.</summary>
        public static Image Nine(Transform parent, string name, string key, float l, float r, float t, float b,
            float x, float y, float w, float h, Edge e = Edge.TL)
        {
            Sprite s = Art != null ? Art.Sliced(key, l, r, t, b) : null;
            Image img = UiKit.Image(name, parent, s != null ? Color.white : new Color(1, 1, 1, 0.25f), s);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = HudArt.Density(key) / S;
            img.raycastTarget = false;
            Put(img.rectTransform, e, x, y, w, h);
            return img;
        }

        public static void SetSprite(Image img, string key)
        {
            Sprite s = (Art != null ? Art.Get(key) : null) ?? ItemArt.ForKey(key); // MOCK DATA: mọi hình items/i<N> (ItemArt)
            img.sprite = s;
            img.color = s != null ? Color.white : new Color(1, 1, 1, 0.25f);
        }

        /// <summary>
        /// Chữ cỡ <paramref name="size"/> đơn vị stage. <paramref name="bold"/> dùng chelthm, không thì chelthm_regular.
        /// <paramref name="outline"/> &gt; 0 thêm viền (đơn vị stage) màu <paramref name="stroke"/> (mặc định đen).
        /// </summary>
        public static Text Txt(Transform parent, string name, string text, float size, Color color, bool bold,
            TextAnchor align, float x, float y, float w, float h, Edge e = Edge.TL, float outline = 0, Color? stroke = null)
        {
            Text t = UiKit.Label(name, parent, text, Mathf.RoundToInt(size * S), color, align);
            Font f = Art != null ? (bold ? Art.heading : Art.body) : null;
            if (f != null) t.font = f;
            else if (bold) t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.supportRichText = true;
            Put(t.rectTransform, e, x, y, w, h);
            if (outline > 0)
            {
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = stroke ?? Color.black;
                o.effectDistance = new Vector2(outline * S, -outline * S);
            }
            return t;
        }

        /// <summary>Chữ nhiều dòng tự xuống dòng trong hộp.</summary>
        public static Text Para(Transform parent, string name, string text, float size, Color color, bool bold,
            TextAnchor align, float x, float y, float w, float h)
        {
            Text t = Txt(parent, name, text, size, color, bold, align, x, y, w, h);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        /// <summary>Bấm vào <paramref name="g"/> thì gọi <paramref name="click"/>; tối đi một chút khi đang giữ.</summary>
        public static Button Click(Graphic g, Action click)
        {
            g.raycastTarget = true;
            var b = g.gameObject.GetComponent<Button>() ?? g.gameObject.AddComponent<Button>();
            b.targetGraphic = g;
            ColorBlock c = b.colors;
            c.highlightedColor = Color.white;
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1);
            c.fadeDuration = 0.05f;
            b.colors = c;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            // Bỏ chọn nút ngay sau khi bấm: nút còn được chọn thì phím Submit của StandaloneInputModule (Enter, và Space là
            // phím phụ trong InputManager) bấm lại nó mỗi lần nhảy.
            b.onClick.AddListener(() => EventSystem.current?.SetSelectedGameObject(null));
            if (click != null) b.onClick.AddListener(() => click());
            return b;
        }

        /// <summary>Vùng chạm trong suốt (không vẽ gì) phủ hộp.</summary>
        public static Image Hit(Transform parent, string name, float x, float y, float w, float h, Edge e = Edge.TL)
        {
            Image img = UiKit.Image(name, parent, new Color(0, 0, 0, 0));
            Put(img.rectTransform, e, x, y, w, h);
            return img;
        }

        /// <summary>Lật ngang tại chỗ (ảnh menu-tamgiac gốc chỉ sang phải; game vẽ lật cho mũi tên chỉ sang trái).</summary>
        public static void FlipX(RectTransform rt, bool flip = true)
        {
            Vector2 size = rt.sizeDelta, p = rt.pivot;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += new Vector2((0.5f - p.x) * size.x, (0.5f - p.y) * size.y);
            rt.localScale = new Vector3(flip ? -1 : 1, 1, 1);
        }

        public static Color Hex(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }

    /// <summary>
    /// Nút giữ của HUD: chạm đổi sang ảnh nhấn (btn_jump_down, btn_attack_pressed, a11, dpad_*_pressed như game), nhấc tay
    /// hoặc kéo ra ngoài thì về ảnh thường. Gọi <see cref="down"/>/<see cref="up"/> (đẩy vào GameInput).
    /// </summary>
    sealed class HudPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Image image;
        public Sprite normal, pressed;
        public Action down, up;
        bool held;

        public void OnPointerDown(PointerEventData e)
        {
            if (held) return;
            held = true;
            if (pressed != null) image.sprite = pressed;
            down?.Invoke();
        }

        public void OnPointerUp(PointerEventData e) => Release();

        void OnDisable() => Release();

        void Release()
        {
            if (!held) return;
            held = false;
            if (normal != null) image.sprite = normal;
            up?.Invoke();
        }

        public static HudPress On(Image image, string normalKey, string pressedKey, Action down, Action up)
        {
            image.raycastTarget = true;
            var p = image.gameObject.AddComponent<HudPress>();
            p.image = image;
            p.normal = Hu.Art != null ? Hu.Art.Get(normalKey) : null;
            p.pressed = Hu.Art != null ? Hu.Art.Get(pressedKey) : null;
            p.down = down;
            p.up = up;
            return p;
        }
    }

    /// <summary>Trượt một RectTransform tới vị trí đích trong <see cref="seconds"/> giây (giờ thật), như sqfd(0,25f) của game.</summary>
    sealed class HudSlide : MonoBehaviour
    {
        public float seconds = 0.25f;
        Vector2 from, to;
        float t = 1;
        RectTransform rt;

        void Awake() => rt = (RectTransform)transform;

        public void Go(Vector2 target, bool instant)
        {
            if (rt == null) rt = (RectTransform)transform;
            from = rt.anchoredPosition;
            to = target;
            t = instant ? 1 : 0;
            if (instant) rt.anchoredPosition = to;
        }

        void Update()
        {
            if (t >= 1) return;
            t = Mathf.Min(1, t + Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds));
            rt.anchoredPosition = Vector2.Lerp(from, to, t);
        }
    }

    /// <summary>Thu nhỏ đều (quanh tâm) khi cha hẹp hơn <see cref="width"/> đơn vị stage.</summary>
    sealed class HudFitWidth : MonoBehaviour
    {
        public float width = 1068;

        void LateUpdate()
        {
            var parent = transform.parent as RectTransform;
            if (parent == null) return;
            float k = Mathf.Min(1, parent.rect.width / (width * Hu.S));
            if (!Mathf.Approximately(transform.localScale.x, k)) transform.localScale = new Vector3(k, k, 1);
        }
    }
}
