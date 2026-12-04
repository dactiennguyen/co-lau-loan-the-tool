using System;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    enum Edge { TL, TR, BL, BR, T, B, C }

    static class HudUi
    {
        static HudArt _art;
        /// <summary>Bộ ảnh HUD; chưa tải xong dữ liệu (màn tải) thì là bộ ảnh khởi động <see cref="HudArt.Boot"/>.</summary>
        public static HudArt Art => _art != null ? _art : (_art = HudArt.Load()) != null ? _art : HudArt.Boot();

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

        // Toạ độ viết theo khung thiết kế ngang 1068×500: neo phải/dưới giữ khoảng cách tới mép, nên đúng cả khi stage dọc.
        public static RectTransform Put(RectTransform rt, Edge e, float x, float y, float w, float h) =>
            Put(rt, e, x, y, w, h, HudStageSpec.Width, HudStageSpec.Height);

        /// <summary>Như <see cref="Put(RectTransform, Edge, float, float, float, float)"/> nhưng toạ độ viết theo khung dọc 500×1068
        /// (bố cục dọc đọc từ nhánh dọc của game gốc, docs/remake/portrait-mode.md).</summary>
        public static RectTransform PutPortrait(RectTransform rt, Edge e, Rect r) =>
            Put(rt, e, r.x, r.y, r.width, r.height, HudStageSpec.Height, HudStageSpec.Width);

        static RectTransform Put(RectTransform rt, Edge e, float x, float y, float w, float h, float frameW, float frameH)
        {
            Vector2 a = Anchor(e);
            rt.anchorMin = rt.anchorMax = a;
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h) * HudStageSpec.Scale;
            rt.anchoredPosition = new Vector2((x - a.x * frameW) * HudStageSpec.Scale, ((1 - a.y) * frameH - y) * HudStageSpec.Scale);
            return rt;
        }

        public static RectTransform Put(RectTransform rt, float x, float y, float w, float h) => Put(rt, Edge.TL, x, y, w, h);

        public static RectTransform Put(RectTransform rt, Edge e, Rect r) => Put(rt, e, r.x, r.y, r.width, r.height);

        public static RectTransform Put(RectTransform rt, Rect r) => Put(rt, Edge.TL, r.x, r.y, r.width, r.height);

        public static RectTransform Node(Transform parent, string name, float x, float y, float w, float h, Edge e = Edge.TL) =>
            Put(UiKit.Node(name, parent), e, x, y, w, h);

        public static RectTransform Node(Transform parent, string name, Rect r, Edge e = Edge.TL) =>
            Node(parent, name, r.x, r.y, r.width, r.height, e);

        public static RectTransform Fill(Transform parent, string name) => UiKit.Stretch(UiKit.Node(name, parent));

        public static Image Img(Transform parent, string name, string key, float x, float y, float w, float h, Edge e = Edge.TL)
        {
            Sprite s = (Art != null ? Art.Get(key) : null) ?? ItemArt.ForKey(key);
            Image img = UiKit.Image(name, parent, s != null ? Color.white : HudColorSpec.MissingSprite, s);
            img.raycastTarget = false;
            Put(img.rectTransform, e, x, y, w, h);
            return img;
        }

        public static Image Img(Transform parent, string name, string key, Rect r, Edge e = Edge.TL) =>
            Img(parent, name, key, r.x, r.y, r.width, r.height, e);

        public static Image Nine(Transform parent, string name, string key, float l, float r, float t, float b,
            float x, float y, float w, float h, Edge e = Edge.TL)
        {
            Sprite s = Art != null ? Art.Sliced(key, l, r, t, b) : null;
            Image img = UiKit.Image(name, parent, s != null ? Color.white : HudColorSpec.MissingSprite, s);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = HudArt.Density(key) / HudStageSpec.Scale;
            img.raycastTarget = false;
            Put(img.rectTransform, e, x, y, w, h);
            return img;
        }

        public static Image Nine(Transform parent, string name, string key, Vector4 slice, float x, float y, float w, float h, Edge e = Edge.TL) =>
            Nine(parent, name, key, slice.x, slice.y, slice.z, slice.w, x, y, w, h, e);

        public static Image Nine(Transform parent, string name, string key, Vector4 slice, Rect r, Edge e = Edge.TL) =>
            Nine(parent, name, key, slice.x, slice.y, slice.z, slice.w, r.x, r.y, r.width, r.height, e);

        public static Sprite Sliced(string key, Vector4 slice) => Art != null ? Art.Sliced(key, slice.x, slice.y, slice.z, slice.w) : null;

        public static void SetSprite(Image img, string key)
        {
            Sprite s = (Art != null ? Art.Get(key) : null) ?? ItemArt.ForKey(key);
            img.sprite = s;
            img.color = s != null ? Color.white : HudColorSpec.MissingSprite;
        }

        public static Text Txt(Transform parent, string name, string text, float size, Color color, bool bold,
            TextAnchor align, float x, float y, float w, float h, Edge e = Edge.TL, float outline = 0, Color? stroke = null)
        {
            Text t = UiKit.Label(name, parent, text, Mathf.RoundToInt(size * HudStageSpec.Scale), color, align);
            Font f = Art != null ? (bold ? Art.heading : Art.body) : null;
            if (f != null) t.font = f;
            else if (bold) t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.supportRichText = true;
            Put(t.rectTransform, e, x, y, w, h);
            if (outline > 0)
            {
                Outline o = t.gameObject.AddComponent<Outline>();
                o.effectColor = stroke ?? Color.black;
                o.effectDistance = new Vector2(outline * HudStageSpec.Scale, -outline * HudStageSpec.Scale);
            }
            return t;
        }

        public static Text Txt(Transform parent, string name, string text, float size, Color color, bool bold,
            TextAnchor align, Rect r, Edge e = Edge.TL, float outline = 0, Color? stroke = null) =>
            Txt(parent, name, text, size, color, bold, align, r.x, r.y, r.width, r.height, e, outline, stroke);

        public static Text Para(Transform parent, string name, string text, float size, Color color, bool bold,
            TextAnchor align, float x, float y, float w, float h)
        {
            Text t = Txt(parent, name, text, size, color, bold, align, x, y, w, h);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        public static Text Para(Transform parent, string name, string text, float size, Color color, bool bold,
            TextAnchor align, Rect r) => Para(parent, name, text, size, color, bold, align, r.x, r.y, r.width, r.height);

        public static Button Click(Graphic g, Action click)
        {
            g.raycastTarget = true;
            Button b = g.TryGetComponent(out Button found) ? found : g.gameObject.AddComponent<Button>();
            b.targetGraphic = g;
            ColorBlock c = b.colors;
            c.highlightedColor = Color.white;
            c.selectedColor = Color.white;
            c.pressedColor = UiColor.Of(Palette.Kit.Pressed);
            c.fadeDuration = HudStageSpec.PressFadeSeconds;
            b.colors = c;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => EventSystem.current?.SetSelectedGameObject(null));
            if (click != null) b.onClick.AddListener(() => click());
            return b;
        }

        public static HudDown Down(Graphic g, Action down)
        {
            g.raycastTarget = true;
            HudDown d = g.gameObject.GetComponent<HudDown>() ?? g.gameObject.AddComponent<HudDown>();
            d.down = down;
            return d;
        }

        public static Image Hit(Transform parent, string name, float x, float y, float w, float h, Edge e = Edge.TL)
        {
            Image img = UiKit.Image(name, parent, new Color(0, 0, 0, 0));
            Put(img.rectTransform, e, x, y, w, h);
            return img;
        }

        public static Image Hit(Transform parent, string name, Rect r, Edge e = Edge.TL) => Hit(parent, name, r.x, r.y, r.width, r.height, e);

        public static void FlipX(RectTransform rt, bool flip = true)
        {
            Vector2 size = rt.sizeDelta, p = rt.pivot;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += new Vector2((0.5f - p.x) * size.x, (0.5f - p.y) * size.y);
            rt.localScale = new Vector3(flip ? -1 : 1, 1, 1);
        }
    }

    sealed class HudDown : MonoBehaviour, IPointerDownHandler
    {
        public Action down;

        public void OnPointerDown(PointerEventData e) => down?.Invoke();
    }

    sealed class HudPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Image image;
        public Sprite normal, pressed;
        public Action down, up;
        bool _held;

        public void OnPointerDown(PointerEventData e)
        {
            if (_held) return;
            _held = true;
            if (pressed != null) image.sprite = pressed;
            down?.Invoke();
        }

        public void OnPointerUp(PointerEventData e) => Release();

        void OnDisable() => Release();

        void Release()
        {
            if (!_held) return;
            _held = false;
            if (normal != null) image.sprite = normal;
            up?.Invoke();
        }

        public static HudPress On(Image image, string normalKey, string pressedKey, Action down, Action up)
        {
            image.raycastTarget = true;
            HudPress p = image.gameObject.AddComponent<HudPress>();
            p.image = image;
            p.normal = HudUi.Art != null ? HudUi.Art.Get(normalKey) : null;
            p.pressed = HudUi.Art != null ? HudUi.Art.Get(pressedKey) : null;
            p.down = down;
            p.up = up;
            return p;
        }
    }

    sealed class HudSlide : MonoBehaviour
    {
        public float seconds = HudStageSpec.SlideSeconds;
        public Vector2 open, closed;
        float _progress = 1;
        bool _open = true;
        RectTransform _rt;

        public void Go(bool isOpen, bool instant)
        {
            if (_rt == null) _rt = (RectTransform)transform;
            _open = isOpen;
            if (instant) _progress = isOpen ? 1 : 0;
            Apply();
        }

        public void Advance(float dt)
        {
            float step = dt / Mathf.Max(HudStageSpec.MinSlideSeconds, seconds);
            _progress = _open ? Mathf.Min(1, _progress + step) : Mathf.Max(0, _progress - step);
            Apply();
        }

        void Apply()
        {
            if (_rt == null) _rt = (RectTransform)transform;
            _rt.anchoredPosition = Vector2.LerpUnclamped(closed, open, HudLogic.Ease(_progress));
        }

        void Update()
        {
            if (_progress == (_open ? 1 : 0)) return;
            Advance(GameClock.UnscaledDeltaTime);
        }
    }

    sealed class HudFitWidth : MonoBehaviour
    {
        public float width = HudStageSpec.Width;

        void LateUpdate()
        {
            var parent = transform.parent as RectTransform;
            if (parent == null) return;
            float k = Mathf.Min(1, parent.rect.width / (width * HudStageSpec.Scale));
            if (!Mathf.Approximately(transform.localScale.x, k)) transform.localScale = new Vector3(k, k, 1);
        }
    }
}
