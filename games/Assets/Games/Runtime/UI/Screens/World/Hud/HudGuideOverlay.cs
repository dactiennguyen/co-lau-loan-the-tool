using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.NewbieGuideSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Lớp phủ hướng dẫn <c>com.g.u.sqk</c> (vẽ 0x37a4524, chạm 0x37a214c): nền tối 0,65 quanh chỗ sáng (đích nới 6), khung vàng dày 2,
    /// hộp chữ <c>dim_overlay</c>, nút Tiếp tục (chế độ 1) hay bàn tay động (chế độ 0). Chế độ 0 chỉ cho chạm lọt qua trong đích chưa nới.
    /// </summary>
    sealed class HudGuideOverlay
    {
        readonly RectTransform _root;
        readonly Image _block;
        readonly HoleFilter _hole;
        readonly Image[] _dim = new Image[4], _frame = new Image[4];
        readonly Image _box, _button, _hand;
        readonly Text _text, _buttonLabel;
        Sprite[] _handFrames;
        float _shownAt, _laidW;
        int _side;
        int _shownFrame = -1;

        public event Action Continue;

        public HudGuideOverlay(RectTransform parent)
        {
            _root = UiKit.Fill(parent, "NewbieGuide");
            _block = UiKit.Image("Block", _root, new Color(0, 0, 0, 0));
            UiKit.Stretch(_block.rectTransform);
            _hole = _block.gameObject.AddComponent<HoleFilter>();
            _hole.Space = _root;
            for (int i = 0; i < 4; i++)
            {
                _dim[i] = UiKit.Image("Dim" + i, _root, Spec.Dim);
                _dim[i].raycastTarget = false;
            }
            for (int i = 0; i < 4; i++)
            {
                _frame[i] = UiKit.Image("Frame" + i, _root, Spec.Frame);
                _frame[i].raycastTarget = false;
            }
            _box = UiKit.Nine(_root, "Box", HudClusterSpec.DimOverlay, HudClusterSpec.DimSlice, 0, 0, 1, 1);
            _text = UiKit.Txt(_root, "Text", "", TextStyle.Heading(Spec.TextSize, Color.white, TextAnchor.UpperCenter).Wrapped(), 0, 0, 1, 1);
            _text.raycastTarget = false;
            _button = UiKit.Nine(_root, "Continue", HudFrameSpec.Button.Blue, HudFrameSpec.Button.Slice, 0, 0, Spec.ButtonW, Spec.ButtonH);
            _buttonLabel = UiKit.Txt(_button.transform, "Label", Spec.Continue, TextStyle.Heading(Spec.TextSize, Color.white, TextAnchor.MiddleCenter), 0, 0,
                Spec.ButtonW, Spec.ButtonH);
            Button b = UiKit.Click(_button, () => Continue?.Invoke());
            Sprite down = UiKit.Sliced(HudControlsSpec.Action.Down, HudFrameSpec.Button.Slice);
            if (down != null)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { pressedSprite = down };
            }
            _hand = UiKit.Image("Hand", _root, Color.white);
            _hand.raycastTarget = false;
            _root.gameObject.SetActive(false);
        }

        public bool Visible => _root.gameObject.activeSelf;

        /// <summary>Chế độ đang hiện (−1: ẩn).</summary>
        public int Mode { get; private set; } = -1;
        public string Caption => _text.text;
        public Rect Target { get; private set; }
        public Rect BoxRect { get; private set; }
        public Rect ButtonRect { get; private set; }
        public Rect HandRect { get; private set; }
        public bool HandMirrored { get; private set; }

        float StageW => _root.rect.width > 0 ? _root.rect.width / HudStageSpec.Scale : HudStageSpec.Width;

        /// <summary>Cao stage: ngang luôn 500; dọc lấy cao thật của lớp phủ (lấp màn), nền tối và hộp chữ phủ hết màn dọc.</summary>
        float StageH => StageMode.Portrait && _root.rect.height > 0 ? _root.rect.height / HudStageSpec.Scale : HudStageSpec.Height;

        /// <summary><c>sqk.a(mode, rect, actor, text)</c> 0x379f368. <paramref name="target"/>: đích chưa nới, đơn vị stage, y xuống.
        /// Cùng bước gọi lại mỗi khung hình: đồng hồ bàn tay chỉ đặt lại khi bước đổi. <paramref name="side"/>: đối số side của <c>sqa.a15</c>.</summary>
        public void Show(int mode, Rect target, string text, bool restart, int side = Spec.SideBelow)
        {
            if (restart || !Visible) _shownAt = GameClock.UnscaledTime;
            float w = StageW, h = StageH;
            if (Visible && mode == Mode && target == Target && text == _text.text && w == _laidW && side == _side)
            {
                if (_root.GetSiblingIndex() != _root.parent.childCount - 1) _root.SetAsLastSibling();
                return;
            }
            _laidW = w;
            _side = side;
            Mode = mode;
            Target = target;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();

            float hx0 = Clamp(target.x - Spec.HolePad, 0, w), hx1 = Clamp(target.xMax + Spec.HolePad, 0, w);
            float hy0 = Clamp(target.y - Spec.HolePad, 0, h), hy1 = Clamp(target.yMax + Spec.HolePad, 0, h);
            Place(_dim[0], 0, 0, w, hy0);
            Place(_dim[1], 0, hy1, w, h - hy1);
            Place(_dim[2], 0, hy0, hx0, hy1 - hy0);
            Place(_dim[3], hx1, hy0, w - hx1, hy1 - hy0);
            const float t = Spec.FrameThickness;
            Place(_frame[0], hx0 - t, hy0 - t, hx1 - hx0 + 2 * t, t);
            Place(_frame[1], hx0 - t, hy1, hx1 - hx0 + 2 * t, t);
            Place(_frame[2], hx0 - t, hy0, t, hy1 - hy0);
            Place(_frame[3], hx1, hy0, t, hy1 - hy0);

            float bw = NewbieGuide.BoxWidth(w);
            if (_text.text != text) _text.text = text;
            int lines = Lines(_text, bw - 2 * Spec.TextInset);
            float bh = NewbieGuide.BoxHeight(mode, lines);
            (float bx, float by) = NewbieGuide.PlaceBox(target.x, target.y, target.width, target.height, bw, bh, w, h, side);
            BoxRect = new Rect(bx, by, bw, bh);
            UiKit.Put(_box.rectTransform, bx, by, bw, bh);
            UiKit.Put(_text.rectTransform, bx + Spec.TextInset, by + Spec.TextInset, bw - 2 * Spec.TextInset, Spec.LineH * lines);
            _text.lineSpacing = LineSpacing(_text);

            _button.gameObject.SetActive(mode == 1);
            _hand.gameObject.SetActive(mode == 0);
            _hole.Hole = target;
            _hole.PassThrough = mode == 0;
            if (mode == 1)
            {
                ButtonRect = new Rect(bx + (bw - Spec.ButtonW) / 2, by + bh - Spec.ButtonBottom - Spec.ButtonH, Spec.ButtonW, Spec.ButtonH);
                UiKit.Put(_button.rectTransform, ButtonRect);
                _button.transform.SetAsLastSibling();
            }
            else
            {
                float cx = target.center.x, cy = target.center.y;
                float left = cx - Spec.HandDx, top = cy + Spec.HandDy - Spec.HandSize;
                // Sát mép phải game gốc vẽ lật (x = cx + 17, rộng −48); ngưỡng lật còn mở, ở đây: bàn tay lọt ra ngoài màn.
                HandMirrored = left + Spec.HandSize > w;
                HandRect = HandMirrored ? new Rect(cx + Spec.HandDx - Spec.HandSize, top, Spec.HandSize, Spec.HandSize)
                    : new Rect(left, top, Spec.HandSize, Spec.HandSize);
                UiKit.Put(_hand.rectTransform, HandMirrored ? cx + Spec.HandDx : left, top, Spec.HandSize, Spec.HandSize);
                _hand.rectTransform.localScale = new Vector3(HandMirrored ? -1 : 1, 1, 1);
                _shownFrame = -1;
                Animate();
            }
        }

        /// <summary><c>sqk.b()</c>.</summary>
        public void Hide()
        {
            Mode = -1;
            if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false);
        }

        /// <summary>Mỗi khung hình: đổi khung bàn tay (đồng hồ <see cref="GameClock"/>, ảnh mock đứng yên ở khung 0).</summary>
        public void Tick()
        {
            if (Visible && Mode == 0) Animate();
        }

        public int HandFrame => NewbieGuide.HandFrame(GameClock.UnscaledTime - _shownAt);

        void Animate()
        {
            int frame = HandFrame;
            if (frame == _shownFrame) return;
            _shownFrame = frame;
            Sprite[] frames = HandFrames();
            _hand.sprite = frames != null ? frames[frame] : null;
            _hand.color = frames != null ? Color.white : HudColorSpec.MissingSprite;
        }

        // TextureRegion(tex, 0, i·w, w, w): khung i tính từ trên xuống.
        Sprite[] HandFrames()
        {
            if (_handFrames != null) return _handFrames;
            Sprite src = HudArt.Current != null ? HudArt.Current.Get(Spec.Hand) : null;
            if (src == null) return null;
            Rect r = src.rect;
            float side = r.width;
            var frames = new Sprite[Spec.HandFrames];
            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = Sprite.Create(src.texture, new Rect(r.x, r.yMax - side * (i + 1), side, side), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
                frames[i].name = src.name + "#" + i;
            }
            return _handFrames = frames;
        }

        void Place(Image img, float x, float y, float w, float h)
        {
            bool on = w > 0 && h > 0;
            img.gameObject.SetActive(on);
            if (on) UiKit.Put(img.rectTransform, x, y, w, h);
        }

        /// <summary>Số dòng của chữ ngắt ở bề rộng <paramref name="width"/> (stage), như <c>GlyphLayout.runs.size</c>.</summary>
        static int Lines(Text t, float width)
        {
            TextGenerationSettings s = t.GetGenerationSettings(new Vector2(width * HudStageSpec.Scale, 0));
            s.horizontalOverflow = HorizontalWrapMode.Wrap;
            s.verticalOverflow = VerticalWrapMode.Overflow;
            s.lineSpacing = 1;
            var gen = new TextGenerator();
            gen.Populate(t.text ?? "", s);
            return Mathf.Max(1, gen.lineCount);
        }

        /// <summary>Mỗi dòng cao 20 (<c>font.b()</c> của chelthm16).</summary>
        static float LineSpacing(Text t)
        {
            Font f = t.font;
            float natural = f != null && f.fontSize > 0 ? f.lineHeight * t.fontSize / f.fontSize : t.fontSize;
            return natural > 0 ? Spec.LineH * HudStageSpec.Scale / natural : 1;
        }

        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>Chạm của lớp phủ (<c>sqk.hit</c>): chế độ 0 trả null (lọt qua) chỉ trong đích chưa nới; còn lại nuốt hết.</summary>
        sealed class HoleFilter : MonoBehaviour, ICanvasRaycastFilter
        {
            public RectTransform Space;
            public Rect Hole;
            public bool PassThrough;

            public bool IsRaycastLocationValid(Vector2 screen, Camera cam)
            {
                if (!PassThrough || Space == null) return true;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Space, screen, cam, out Vector2 p)) return true;
                Rect r = Space.rect;
                var stage = new Vector2((p.x - r.xMin) / HudStageSpec.Scale, (r.yMax - p.y) / HudStageSpec.Scale);
                return !Hole.Contains(stage);
            }
        }
    }
}
