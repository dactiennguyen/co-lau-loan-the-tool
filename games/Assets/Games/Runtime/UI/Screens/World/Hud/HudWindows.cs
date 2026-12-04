using System;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public static readonly Color Ink = UiColor.Of(Palette.Navy);
        public static readonly Color GroupInk = UiColor.Of(Palette.Blue);
        public static readonly Color Muted = UiColor.Of(Palette.Hud.Muted);

        readonly RectTransform _hudRoot;
        readonly WorldHud _hud;
        RectTransform _layer;
        GameObject _current;
        string _currentName;

        public HudWindows(RectTransform hudRoot, WorldHud hud)
        {
            _hudRoot = hudRoot;
            _hud = hud;
        }

        RectTransform Layer
        {
            get
            {
                if (_layer == null) _layer = HudUi.Fill(_hudRoot, "Windows");
                _layer.SetAsLastSibling();
                return _layer;
            }
        }

        public string Current => _current != null ? _currentName : null;

        internal Transform CurrentRoot => _current != null ? _current.transform : null;

        /// <summary>Thẻ đang chọn của Bản thân, −1 khi Bản thân đóng.</summary>
        internal int SelfTab => Current == "Self" ? _selfTab : -1;

        /// <summary>Bảng "Cộng điểm tiềm năng" (ô <c>AddPoint</c> trong Bản thân) đang mở.</summary>
        internal bool AddPointOpen => Current == "Self" && _current.transform.Find("AddPoint") != null;

        /// <summary>Chỉ số của bảng cộng điểm đang mở, −1 khi đóng.</summary>
        internal int AddPointStat => AddPointOpen ? _addPointStat : -1;

        /// <summary>Mã kỹ năng đang chọn ở thẻ Kỹ năng, −1 khi chưa chọn hay thẻ khác.</summary>
        internal int SkillPickId => Current == "Self" && _selfTab == SkillsTab ? _skillPick : -1;

        int _selfTab, _addPointStat = -1;
        // Kỹ năng đang chọn ở tab Kỹ năng: giữ qua lần dựng lại khi gói Skills/CharacterInfo về sau khi bấm Nâng cấp.
        int _skillPick = -1;
        /// <summary>Self() đang dựng lại vì dữ liệu server đổi, không phải người chơi mở: không gửi OpenPanel.</summary>
        bool _selfRebuild;
        Action<int> _repickSkill;
        bool _selfStale;

        /// <summary>
        /// Dữ liệu server vừa đổi (chế độ Online): vẽ lại cửa sổ Bản thân đang mở ở đúng thẻ, kể cả ô cộng điểm nếu còn mở.
        /// Đang xem một món hay đang có hộp hỏi thì để tới khi đóng (<see cref="RetrySelf"/> mỗi khung hình), khỏi mất popup.
        /// </summary>
        public void RefreshFromServer()
        {
            _selfStale = Current == "Self";
            RetrySelf();
        }

        public void RetrySelf()
        {
            if (!_selfStale) return;
            if (Current != "Self")
            {
                _selfStale = false;
                return;
            }
            Transform t = _current.transform;
            if (t.Find("ItemInfo") != null || UiKit.ModalOpen(t)) return;
            _selfStale = false;
            int stat = t.Find("AddPoint") != null ? _addPointStat : -1;
            int pick = _skillPick;
            _selfRebuild = true;
            try { Self(_selfTab); }
            finally { _selfRebuild = false; }
            if (stat >= 0) AddPoint(stat);
            if (pick >= 0 && _selfTab == SkillsTab) _repickSkill?.Invoke(pick);
        }

        public void Close()
        {
            if (_current != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_current);
                else UnityEngine.Object.DestroyImmediate(_current); // test EditMode, UiMock: dựng lại cửa sổ (nút Mặc định của Cài đặt)
            }
            _current = null;
            _currentName = null;
        }

        RectTransform Begin(string name, bool outsideCloses)
        {
            Close();
            Image block = UiKit.Image(name, Layer, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            if (outsideCloses) HudUi.Click(block, Close).transition = Selectable.Transition.None;
            _current = block.gameObject;
            _currentName = name;
            return block.rectTransform;
        }

        RectTransform Dialog(string name, string title, float x, float y, float w, float h,
            float growL = 0, float growT = 0, float growR = 0, float growB = 0)
        {
            RectTransform root = Begin(name, false);
            float fw = w + growL + growR, fh = h + growT + growB;
            Image frame = HudUi.Nine(root, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x - growL, y - growT, fw, fh, Edge.C);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, fw, fh);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = HudUi.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (fw - plateW) / 2,
                HudFrameSpec.Dialog.PlateTop, plateW, plateH);
            HudUi.Txt(plate.transform, "Title", title, HudFrameSpec.Dialog.TitleSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, plateW, plateH,
                Edge.TL, HudFontSpec.Outline, Color.black);
            RectTransform content = HudUi.Node(f, "Content", growL, growT, w, h);
            const float closeSize = HudFrameSpec.Dialog.CloseSize;
            Image close = HudUi.Img(f, "Close", HudFrameSpec.Dialog.Close, fw - closeSize, 0, closeSize, closeSize);
            HudUi.Click(close, Close);
            return content;
        }

        /// <summary>Đổi ô viết theo stage dọc thật (x, y từ góc trên trái) sang toạ độ <see cref="Dialog(string, string, Rect, Vector4)"/>
        /// (neo giữa, khung thiết kế ngang 1068×500).</summary>
        static Rect FromStage(Rect r)
        {
            (int sw, int sh) = StageSize.Current();
            return new Rect(r.x + (HudStageSpec.Width - sw) / 2f, r.y + (HudStageSpec.Height - sh) / 2f, r.width, r.height);
        }

        RectTransform Dialog(string name, string title, Rect box, Vector4 grow = default) =>
            Dialog(name, title, box.x, box.y, box.width, box.height, grow.x, grow.y, grow.z, grow.w);

        void Corners(RectTransform f, float w, float h)
        {
            const float c = HudFrameSpec.Corner.Size;
            HudUi.Img(f, "CornerTL", HudFrameSpec.Corner.TL, 0, 0, c, c);
            HudUi.Img(f, "CornerTR", HudFrameSpec.Corner.TR, w - c, 0, c, c);
            HudUi.Img(f, "CornerBL", HudFrameSpec.Corner.BL, 0, h - c, c, c);
            HudUi.Img(f, "CornerBR", HudFrameSpec.Corner.BR, w - c, h - c, c, c);
        }

        static Image Panel(Transform parent, string name, float x, float y, float w, float h) =>
            HudUi.Nine(parent, name, HudFrameSpec.Panel.Key, HudFrameSpec.Panel.Slice, x, y, w, h);

        static Image Panel(Transform parent, string name, Rect r) => Panel(parent, name, r.x, r.y, r.width, r.height);

        static Image Card(Transform parent, string name, string key, float x, float y, float w, float h) =>
            HudUi.Nine(parent, name, key, HudCommonSpec.RowCardSlice, x, y, w, h);

        static Image Card(Transform parent, string name, string key, Rect r) => Card(parent, name, key, r.x, r.y, r.width, r.height);

        static Text Label(Transform parent, string name, string text, float size, Color color, bool bold, TextAnchor align,
            float x, float y, float w, float h) => HudUi.Txt(parent, name, text, size, color, bold, align, x, y, w, h);

        static Text Label(Transform parent, string name, string text, float size, Color color, bool bold, TextAnchor align,
            Rect r) => HudUi.Txt(parent, name, text, size, color, bold, align, r.x, r.y, r.width, r.height);

        static Button Btn(Transform parent, string label, bool blue, float x, float y, float w, float h, Action click)
        {
            string key = blue ? HudFrameSpec.Button.Blue : HudFrameSpec.Button.Gray;
            Image bg = HudUi.Nine(parent, label, key, HudFrameSpec.Button.Slice, x, y, w, h);
            HudUi.Txt(bg.transform, "Label", label, HudFrameSpec.Button.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL,
                HudFontSpec.Outline, Color.black);
            return HudUi.Click(bg, click);
        }

        static Button Btn(Transform parent, string label, bool blue, Rect r, Action click) =>
            Btn(parent, label, blue, r.x, r.y, r.width, r.height, click);

        static Image Tab(Transform parent, string label, bool active, float x, float y, float w, float h, Action click)
        {
            Image bg = HudUi.Nine(parent, label, active ? HudFrameSpec.Tab.Active : HudFrameSpec.Tab.Normal, HudFrameSpec.Tab.Slice, x, y, w, h);
            HudUi.Txt(bg.transform, "Label", label, HudFrameSpec.Tab.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL,
                HudFontSpec.Outline, Color.black);
            HudUi.Click(bg, click);
            return bg;
        }

        static Image Tab(Transform parent, string label, bool active, Rect r, Action click) =>
            Tab(parent, label, active, r.x, r.y, r.width, r.height, click);

        static void SetTab(Image tab, bool active)
        {
            tab.sprite = HudUi.Sliced(active ? HudFrameSpec.Tab.Active : HudFrameSpec.Tab.Normal, HudFrameSpec.Tab.Slice);
            Outline o = tab.GetComponentInChildren<Outline>();
            if (o != null) o.effectColor = Color.black;
        }

        static RectTransform Scroll(Transform parent, string name, float x, float y, float w, float h, out ScrollRect scroll)
        {
            RectTransform view = HudUi.Node(parent, name, x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, h * HudStageSpec.Scale);
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
            return content;
        }

        static RectTransform Scroll(Transform parent, string name, Rect r, out ScrollRect scroll) =>
            Scroll(parent, name, r.x, r.y, r.width, r.height, out scroll);

        static void ContentHeight(RectTransform content, float h) => content.sizeDelta = new Vector2(0, h * HudStageSpec.Scale);
    }
}
