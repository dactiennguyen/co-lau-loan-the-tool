using System;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>Mép neo của <see cref="UiKit.Put(RectTransform, Edge, float, float, float, float)"/>.</summary>
    public enum Edge { TL, TR, BL, BR, T, B, C }

    /// <summary>
    /// Bộ dựng theo đơn vị sân khấu (khung thiết kế 1068 × 500, nhân <see cref="HudStageSpec.Scale"/>): đặt chỗ, ảnh theo khoá
    /// của bộ ảnh (<see cref="UiArt"/>), chữ theo <see cref="TextStyle"/>, bấm.
    /// </summary>
    public static partial class UiKit
    {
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

        /// <summary>Chỉ đổi chỗ góc trên trái (neo, pivot, cỡ giữ nguyên).</summary>
        public static void At(RectTransform rt, float x, float y) => rt.anchoredPosition = new Vector2(x, -y) * HudStageSpec.Scale;

        /// <summary>Chỉ đổi chỗ và cỡ (neo, pivot giữ nguyên).</summary>
        public static void Box(RectTransform rt, float x, float y, float w, float h)
        {
            rt.sizeDelta = new Vector2(w, h) * HudStageSpec.Scale;
            rt.anchoredPosition = new Vector2(x, -y) * HudStageSpec.Scale;
        }

        /// <summary>Đặt theo tâm (cx, cy), pivot giữa.</summary>
        public static void CenterAt(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h) * HudStageSpec.Scale;
            rt.anchoredPosition = new Vector2(cx, -cy) * HudStageSpec.Scale;
        }

        public static RectTransform Node(Transform parent, string name, float x = 0, float y = 0, float w = 0, float h = 0, Edge e = Edge.TL) =>
            Put(Node(name, parent), e, x, y, w, h);

        public static RectTransform Node(Transform parent, string name, Rect r, Edge e = Edge.TL) =>
            Node(parent, name, r.x, r.y, r.width, r.height, e);

        public static RectTransform Fill(Transform parent, string name) => Stretch(Node(name, parent));

        /// <summary>Ảnh theo khoá của bộ ảnh HUD (không có thì ảnh vật phẩm cùng khoá).</summary>
        public static Image Img(Transform parent, string name, string key, float x, float y, float w, float h, Edge e = Edge.TL) =>
            SpriteImg(parent, name, HudSprite(key), x, y, w, h, e);

        public static Image Img(Transform parent, string name, string key, Rect r, Edge e = Edge.TL) =>
            Img(parent, name, key, r.x, r.y, r.width, r.height, e);

        /// <summary>Ảnh theo khoá của <paramref name="art"/>; cỡ âm là cỡ tự nhiên của ảnh.</summary>
        public static Image Img(Transform parent, string name, IUiArt art, string key, float x, float y, float w = -1, float h = -1)
        {
            Vector2 size = art != null ? art.Size(key) : Vector2.zero;
            return SpriteImg(parent, name, art != null ? art.Get(key) : null, x, y, w >= 0 ? w : size.x, h >= 0 ? h : size.y);
        }

        public static Image SpriteImg(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, Edge e = Edge.TL)
        {
            Image img = Image(name, parent, sprite != null ? Color.white : HudColorSpec.MissingSprite, sprite);
            img.raycastTarget = false;
            Put(img.rectTransform, e, x, y, w, h);
            return img;
        }

        static Sprite HudSprite(string key)
        {
            IUiArt art = UiArt.Hud;
            return (art != null ? art.Get(key) : null) ?? ItemArt.ForKey(key);
        }

        /// <summary>Ảnh chín ô của bộ ảnh HUD; mép trái, phải, trên, dưới theo đơn vị sân khấu.</summary>
        public static Image Nine(Transform parent, string name, string key, float l, float r, float t, float b,
            float x, float y, float w, float h, Edge e = Edge.TL) =>
            Nine(parent, name, UiArt.Hud, key, new Vector4(l, r, t, b), x, y, w, h, e);

        public static Image Nine(Transform parent, string name, string key, Vector4 slice, float x, float y, float w, float h, Edge e = Edge.TL) =>
            Nine(parent, name, UiArt.Hud, key, slice, x, y, w, h, e);

        public static Image Nine(Transform parent, string name, string key, Vector4 slice, Rect r, Edge e = Edge.TL) =>
            Nine(parent, name, UiArt.Hud, key, slice, r.x, r.y, r.width, r.height, e);

        /// <summary>Ảnh chín ô của <paramref name="art"/>, mép bằng nhau <paramref name="border"/>.</summary>
        public static Image Nine(Transform parent, string name, IUiArt art, string key, float border, float x, float y, float w, float h) =>
            Nine(parent, name, art, key, new Vector4(border, border, border, border), x, y, w, h, Edge.TL);

        /// <param name="slice">Mép trái, phải, trên, dưới (x, y, z, w) theo đơn vị sân khấu.</param>
        public static Image Nine(Transform parent, string name, IUiArt art, string key, Vector4 slice, float x, float y, float w, float h, Edge e)
        {
            Sprite s = art != null ? art.Sliced(key, slice.x, slice.y, slice.z, slice.w) : null;
            Image img = Image(name, parent, s != null ? Color.white : HudColorSpec.MissingSprite, s);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            if (art != null) img.pixelsPerUnitMultiplier = art.Density(key) / HudStageSpec.Scale;
            img.raycastTarget = false;
            Put(img.rectTransform, e, x, y, w, h);
            return img;
        }

        /// <summary>Ảnh chín ô của bộ ảnh HUD (null khi không có khoá).</summary>
        public static Sprite Sliced(string key, Vector4 slice)
        {
            IUiArt art = UiArt.Hud;
            return art != null ? art.Sliced(key, slice.x, slice.y, slice.z, slice.w) : null;
        }

        public static void SetSprite(Image img, string key)
        {
            Sprite s = HudSprite(key);
            img.sprite = s;
            img.color = s != null ? Color.white : HudColorSpec.MissingSprite;
        }

        /// <summary>Chữ theo <paramref name="style"/>, đặt như <see cref="Put(RectTransform, Edge, float, float, float, float)"/>.</summary>
        public static Text Txt(Transform parent, string name, string text, TextStyle style, float x, float y, float w, float h, Edge e = Edge.TL)
        {
            Text t = NewText(name, parent, text, Mathf.RoundToInt(style.Size * HudStageSpec.Scale), style.Color, style.Align, FontStyle.Normal);
            IUiFonts fonts = UiArt.Fonts;
            Font f = fonts != null ? (style.Bold ? fonts.Heading : fonts.Body) : null;
            if (f != null) t.font = f;
            else if (style.Bold) t.fontStyle = FontStyle.Bold;
            if (style.Font != null) t.font = style.Font;
            t.horizontalOverflow = style.Wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.supportRichText = true;
            Put(t.rectTransform, e, x, y, w, h);
            // Trước Outline: viền nhân bản đỉnh đã tô rồi đặt màu viền riêng.
            if (style.Foot is Color foot) t.gameObject.AddComponent<TextGradient>().Foot = foot;
            if (style.Outline > 0)
            {
                Outline o = t.gameObject.AddComponent<Outline>();
                o.effectColor = style.Stroke ?? Color.black;
                o.effectDistance = new Vector2(style.Outline * HudStageSpec.Scale, -style.Outline * HudStageSpec.Scale);
            }
            return t;
        }

        public static Text Txt(Transform parent, string name, string text, TextStyle style, Rect r, Edge e = Edge.TL) =>
            Txt(parent, name, text, style, r.x, r.y, r.width, r.height, e);

        /// <summary>
        /// Bề rộng một dòng chữ theo đơn vị sân khấu, không phụ thuộc <c>Canvas.scaleFactor</c> lúc dựng: <c>preferredWidth</c> đo ở
        /// tỉ lệ đang có của canvas, nên khi cửa sổ dựng lúc canvas chưa nhận cỡ màn (mock dọc, vừa xoay màn) thì hụt tới 18 % và
        /// thứ đặt ngay sau chữ (đồng tiền sau giá) đè lên chữ. Đo ở tỉ lệ ít nhất <see cref="UiKitSpec.TextMeasureScale"/>.
        /// </summary>
        public static float TextWidth(Text t) => TextWidth(t, t != null ? t.text : null);

        /// <summary>Như <see cref="TextWidth(Text)"/> nhưng đo chuỗi <paramref name="s"/> với thông số chữ của <paramref name="t"/> (cắt "…").</summary>
        public static float TextWidth(Text t, string s)
        {
            if (t == null || string.IsNullOrEmpty(s)) return 0;
            TextGenerationSettings set = t.GetGenerationSettings(Vector2.zero);
            set.scaleFactor = Mathf.Max(UiKitSpec.TextMeasureScale, set.scaleFactor);
            return t.cachedTextGeneratorForLayout.GetPreferredWidth(s, set) / set.scaleFactor / HudStageSpec.Scale;
        }

        /// <summary>
        /// Bề cao chữ ngắt dòng trong ô của <paramref name="t"/> (đơn vị sân khấu, làm tròn lên), đo như <see cref="TextWidth(Text)"/>:
        /// <c>preferredHeight</c> lúc canvas chưa nhận cỡ màn đếm thiếu dòng, thứ đặt dưới đè lên chữ. Ô đo hẹp hơn ô vẽ
        /// <see cref="UiKitSpec.TextWrapSlack"/> để dòng vừa khít không vẽ thành hai.
        /// </summary>
        public static float TextHeight(Text t)
        {
            if (t == null || string.IsNullOrEmpty(t.text)) return 0;
            TextGenerationSettings set = t.GetGenerationSettings(new Vector2(t.rectTransform.rect.width * (1 - UiKitSpec.TextWrapSlack), 0));
            set.scaleFactor = Mathf.Max(UiKitSpec.TextMeasureScale, set.scaleFactor);
            return Mathf.Ceil(t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, set) / set.scaleFactor / HudStageSpec.Scale);
        }

        /// <summary>
        /// Chuyển một cú chạm ở điểm màn <paramref name="screen"/> xuống thứ nằm ngay dưới <paramref name="above"/> (bỏ qua
        /// <paramref name="above"/> và con của nó), như cú bấm thật: nút NPC, đồ rơi, lớp chạm bản đồ. Trả false khi không có
        /// EventSystem hoặc thứ nằm dưới không nhận bấm.
        /// </summary>
        public static bool ClickBeneath(GameObject above, Vector2 screen)
        {
            EventSystem es = EventSystem.current;
            if (es == null || above == null) return false;
            var data = new PointerEventData(es) { position = screen, pressPosition = screen, button = PointerEventData.InputButton.Left };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            es.RaycastAll(data, hits);
            foreach (RaycastResult hit in hits)
            {
                if (hit.gameObject == null || hit.gameObject.transform.IsChildOf(above.transform)) continue;
                data.pointerCurrentRaycast = data.pointerPressRaycast = hit;
                return ExecuteEvents.ExecuteHierarchy(hit.gameObject, data, ExecuteEvents.pointerClickHandler) != null;
            }
            return false;
        }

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

        public static UiDown Down(Graphic g, Action down)
        {
            g.raycastTarget = true;
            UiDown d = g.gameObject.GetComponent<UiDown>() ?? g.gameObject.AddComponent<UiDown>();
            d.down = down;
            return d;
        }

        public static Image Hit(Transform parent, string name, float x, float y, float w, float h, Edge e = Edge.TL)
        {
            Image img = Image(name, parent, new Color(0, 0, 0, 0));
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

    /// <summary>Gọi <see cref="down"/> lúc chạm xuống (<see cref="UiKit.Down"/>).</summary>
    public sealed class UiDown : MonoBehaviour, IPointerDownHandler
    {
        public Action down;

        public void OnPointerDown(PointerEventData e) => down?.Invoke();
    }
}
