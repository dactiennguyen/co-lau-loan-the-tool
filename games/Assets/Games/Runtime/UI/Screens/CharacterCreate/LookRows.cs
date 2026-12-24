using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using LookSpec = Games.UI.Specs.HudProfileSpec.Look;
using ProfileSpec = Games.UI.Specs.HudProfileSpec;
using SwatchSpec = Games.UI.Specs.HudProfileSpec.Look.Swatch;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hàng chọn ngoại hình dùng chung của cửa sổ Ngoại hình và màn Tạo nhân vật (số đo ở <see cref="LookSpec"/>): hàng mũi tên
    /// (nhãn, ô tên lựa chọn, hai mũi tên <c>pointer_arrow</c>) và hàng ô màu tròn (nhãn, tên màu đang chọn bên dưới, các ô màu). Ô màu xếp
    /// lưới nhiều hàng (<see cref="Swatches"/>), hoặc một dòng cuộn ngang giữa hai mũi tên (<see cref="Strip"/>): kéo để xem thêm, chạm
    /// ô để chọn, mũi tên sang màu bên cạnh.
    /// </summary>
    static class LookRows
    {
        static readonly Color RingInk = UiColor.Of(SwatchSpec.RingInk), PickedInk = UiColor.Of(SwatchSpec.SelectedInk);

        /// <summary>Hàng mũi tên: tên lựa chọn đang chọn nằm giữa hai mũi tên; mũi tên ẩn ở đầu và cuối danh sách.</summary>
        internal sealed class ArrowRow
        {
            readonly Text _value;

            public ArrowRow(Text value, Image prev, Image next)
            {
                _value = value;
                Prev = prev;
                Next = next;
            }

            public Image Prev { get; }
            public Image Next { get; }

            /// <summary>Chữ tên lựa chọn, nằm giữa hai mũi tên.</summary>
            public Text Value => _value;

            public void Bind(string value, bool canPrev, bool canNext)
            {
                _value.text = value;
                Show(Prev, canPrev);
                Show(Next, canNext);
            }
        }

        static void Show(Image arrow, bool on)
        {
            arrow.enabled = on;
            arrow.raycastTarget = on;
        }

        /// <summary>Hàng ô màu: vành vàng bật ở ô đang chọn, tên màu đang chọn ghi dưới nhãn.</summary>
        internal sealed class SwatchRow
        {
            readonly Text _value;
            readonly List<Image> _picked;
            readonly float _viewWidth;

            public SwatchRow(Text value, List<Image> picked)
            {
                _value = value;
                _picked = picked;
            }

            /// <summary>Dãy một dòng: khung cuộn rộng <paramref name="viewWidth"/> (null khi mọi ô nằm vừa) và hai mũi tên ở hai đầu.</summary>
            public SwatchRow(Text value, List<Image> picked, ScrollRect scroll, float viewWidth, Image prev, Image next) : this(value, picked)
            {
                Scroll = scroll;
                _viewWidth = viewWidth;
                Prev = prev;
                Next = next;
            }

            /// <summary>Khung cuộn của dãy một dòng; null khi dãy xếp lưới hay mọi ô đã nằm vừa bề rộng.</summary>
            public ScrollRect Scroll { get; }

            /// <summary>Mũi tên sang màu bên cạnh của dãy một dòng; null khi dãy xếp lưới.</summary>
            public Image Prev { get; }
            public Image Next { get; }

            public int Count => _picked.Count;

            public void Bind(string value, int index)
            {
                _value.text = value;
                for (int i = 0; i < _picked.Count; i++) _picked[i].enabled = i == index;
                if (Prev != null) Show(Prev, index > 0);
                if (Next != null) Show(Next, index < _picked.Count - 1);
                Reveal(index);
            }

            /// <summary>Cuộn vừa đủ để ô <paramref name="index"/> nằm trọn trong khung; ô đang thấy trọn thì không cuộn.</summary>
            void Reveal(int index)
            {
                if (Scroll == null || index < 0 || index >= _picked.Count) return;
                RectTransform content = Scroll.content;
                float scrolled = -content.anchoredPosition.x / HudStageSpec.Scale;
                float to = SwatchSpec.StripScroll(index, _picked.Count, _viewWidth, scrolled);
                if (Mathf.Approximately(to, scrolled)) return;
                Scroll.StopMovement();
                content.anchoredPosition = new Vector2(-to * HudStageSpec.Scale, content.anchoredPosition.y);
            }
        }

        static Text Label(RectTransform node, string label, float y, float h) =>
            UiKit.Txt(node, "Label", label, TextStyle.Heading(ProfileSpec.LabelSize, ProfileParts.LabelInk, TextAnchor.MiddleLeft), 0, y, LookSpec.LabelW, h);

        /// <summary>Hàng mũi tên trong ô <paramref name="r"/>; <paramref name="step"/> nhận −1 (mũi trái) hay +1 (mũi phải).
        /// <paramref name="boxed"/>: có ô nền viền xanh sau tên lựa chọn và hai mũi tên.</summary>
        internal static ArrowRow Arrows(Transform parent, string name, string label, Rect r, Action<int> step, bool boxed = true)
        {
            RectTransform node = UiKit.Node(parent, name, r);
            Label(node, label, 0, r.height);
            float boxW = r.width - LookSpec.LabelW;
            if (boxed) UiKit.Nine(node, "Box", CommonSpec.Field.Background, Vector4.one * CommonSpec.Field.Slice, LookSpec.LabelW, 0, boxW, r.height);
            float arrowSpace = LookSpec.ArrowInset + LookSpec.Arrow.x / 2;
            Text value = UiKit.Txt(node, "Value", "", TextStyle.Body(ProfileSpec.NoteSize + 1, HudChrome.Ink, TextAnchor.MiddleCenter), LookSpec.LabelW + arrowSpace, 0,
                boxW - 2 * arrowSpace, r.height);
            Image prev = Arrow(node, "Prev", LookSpec.LabelW + LookSpec.ArrowInset, r.height, true, () => step(-1));
            Image next = Arrow(node, "Next", r.width - LookSpec.ArrowInset, r.height, false, () => step(1));
            return new ArrowRow(value, prev, next);
        }

        /// <summary>Hàng ô màu xếp lưới theo bề rộng ô <paramref name="r"/>; mỗi màu của <paramref name="fills"/> một ô tên "Swatch i".</summary>
        internal static SwatchRow Swatches(Transform parent, string name, string label, Rect r, IReadOnlyList<Color> fills, Action<int> pick)
        {
            RectTransform node = UiKit.Node(parent, name, r);
            Text value = Caption(node, label, 0);
            List<Image> picked = Cells(node, LookSpec.LabelW, 0, SwatchSpec.Columns(r.width - LookSpec.LabelW), fills, pick);
            return new SwatchRow(value, picked);
        }

        /// <summary>
        /// Hàng ô màu một dòng trong ô <paramref name="r"/>, không có ô nền: hai mũi tên đặt như ở hàng mũi tên (<paramref name="step"/> nhận
        /// −1 hay +1), giữa hai mũi tên là khung "Strip" chứa các ô màu "Swatch i" trên một dòng, cuộn ngang khi không nằm vừa.
        /// </summary>
        internal static SwatchRow Strip(Transform parent, string name, string label, Rect r, IReadOnlyList<Color> fills, Action<int> pick, Action<int> step)
        {
            RectTransform node = UiKit.Node(parent, name, r);
            float lift = (r.height - SwatchSpec.Pitch) / 2;
            Text value = Caption(node, label, lift);
            float boxW = r.width - LookSpec.LabelW;
            float arrowSpace = LookSpec.ArrowInset + LookSpec.Arrow.x / 2;
            float width = boxW - 2 * arrowSpace, contentW = SwatchSpec.StripWidth(fills.Count);
            RectTransform view = UiKit.Node(node, "Strip", LookSpec.LabelW + arrowSpace, lift, width, SwatchSpec.Pitch);
            view.gameObject.AddComponent<RectMask2D>();
            // Dãy ngắn hơn khung thì nằm giữa khung.
            RectTransform content = UiKit.Node(view, "Content", Mathf.Max(0, (width - contentW) / 2), 0, contentW, SwatchSpec.Pitch);
            ScrollRect scroll = null;
            if (contentW > width)
            {
                // Nền trong suốt nhận chạm: kéo ở khe giữa hai ô cũng cuộn.
                view.gameObject.AddComponent<Image>().color = Color.clear;
                scroll = view.gameObject.AddComponent<ScrollRect>();
                scroll.content = content;
                scroll.viewport = view;
                scroll.horizontal = true;
                scroll.vertical = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
            }
            List<Image> picked = Cells(content, 0, 0, Mathf.Max(1, fills.Count), fills, pick);
            Image prev = Arrow(node, "Prev", LookSpec.LabelW + LookSpec.ArrowInset, r.height, true, () => step(-1));
            Image next = Arrow(node, "Next", r.width - LookSpec.ArrowInset, r.height, false, () => step(1));
            return new SwatchRow(value, picked, scroll, width, prev, next);
        }

        /// <summary>Nhãn của hàng màu và tên màu đang chọn ngay dưới nhãn; <paramref name="lift"/> đẩy cả hai xuống (hàng cao hơn một ô màu).</summary>
        static Text Caption(RectTransform node, string label, float lift)
        {
            float labelY = lift + LookSpec.SwatchLabelGap - LookSpec.SwatchGap;
            Label(node, label, labelY, LookSpec.NameY);
            return UiKit.Txt(node, "Value", "", TextStyle.Body(LookSpec.NameSize, ProfileParts.NoteInk, TextAnchor.MiddleLeft), 0, labelY + LookSpec.NameY,
                LookSpec.LabelW, LookSpec.NameH);
        }

        /// <summary>Các ô màu "Swatch i" xếp <paramref name="columns"/> cột từ (<paramref name="left"/>, <paramref name="top"/>); trả vành vàng của từng ô.</summary>
        static List<Image> Cells(Transform parent, float left, float top, int columns, IReadOnlyList<Color> fills, Action<int> pick)
        {
            var picked = new List<Image>(fills.Count);
            for (int i = 0; i < fills.Count; i++)
            {
                int index = i;
                Vector2 at = SwatchSpec.Center(i, columns);
                // Vùng chạm rộng cả bước ô (44) cho dễ bấm; hình tròn nằm giữa.
                Image hit = UiKit.SpriteImg(parent, "Swatch " + i, null, 0, 0, 0, 0);
                hit.color = Color.clear;
                UiKit.CenterAt(hit.rectTransform, left + at.x, top + at.y, SwatchSpec.Pitch, SwatchSpec.Pitch);
                picked.Add(Disc(hit.transform, "Picked", SwatchSpec.Selected, PickedInk));
                Disc(hit.transform, "Ring", SwatchSpec.Ring, RingInk);
                Disc(hit.transform, "Fill", SwatchSpec.Fill, fills[i]);
                UiKit.Click(hit, () => pick(index));
            }
            return picked;
        }

        /// <summary>Đĩa tròn đường kính <paramref name="d"/> giữa ô cha.</summary>
        static Image Disc(Transform parent, string name, float d, Color color)
        {
            Image disc = UiKit.SpriteImg(parent, name, UiKit.Circle, 0, 0, d, d);
            disc.color = color;
            UiKit.CenterAt(disc.rectTransform, SwatchSpec.Pitch / 2, SwatchSpec.Pitch / 2, d, d);
            return disc;
        }

        /// <summary>Mũi tên <c>pointer_arrow</c> động; mũi trái là mũi phải lật ngang.</summary>
        static Image Arrow(RectTransform node, string name, float centerX, float rowH, bool mirrored, Action click)
        {
            Vector2 size = LookSpec.Arrow;
            Image arrow = UiKit.Img(node, name, LookSpec.ArrowSheet, centerX - size.x / 2, (rowH - size.y) / 2, size.x, size.y);
            if (arrow.sprite != null)
            {
                Sprite[] frames = UiKit.Strip(arrow.sprite);
                arrow.sprite = frames[0];
                UiFrames anim = arrow.gameObject.AddComponent<UiFrames>();
                anim.frames = frames;
                anim.seconds = LookSpec.ArrowSeconds;
            }
            // Lật quanh tâm (pivot giữa), không thì mũi trái nhảy sang trái một bề rộng.
            UiKit.CenterAt(arrow.rectTransform, centerX, rowH / 2, size.x, size.y);
            if (mirrored) arrow.rectTransform.localScale = new Vector3(-1, 1, 1);
            UiKit.Click(arrow, click);
            return arrow;
        }
    }
}
