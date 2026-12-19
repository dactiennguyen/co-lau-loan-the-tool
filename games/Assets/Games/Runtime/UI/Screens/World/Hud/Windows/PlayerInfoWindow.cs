using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Social;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using InfoSpec = Games.UI.Specs.HudPlayerMenuSpec.Info;
using SheetSpec = Games.UI.Specs.HudPlayerMenuSpec.Sheet;
using StatsSpec = Games.UI.Specs.HudPlayerMenuSpec.Stats;
using SelfSpec = Games.UI.Specs.HudSelfSpec;
using PortraitSpec = Games.UI.Specs.HudPlayerMenuSpec.Info.Portrait;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bảng "Thông tin" của người chơi khác (<c>com.g.e.sqfe</c>, docs/app/player-menu-ui.md#xem-thông-tin-comgesqfe): khung
    /// 680 × 425, cột trái là bảng nhân vật chỉ xem (<c>sqp</c>, không thanh vàng, không ô Ẩn Nón), cột phải là tab "Chỉ số" và bảng
    /// chỉ số (<c>sqax</c>). Dọc thì khung rộng bằng stage, cột trái 460 × 290 ở trên, khối Chỉ số 460 × 360 ở dưới. Mở thì hiện
    /// "Đang tải thông tin..." và xin bảng; quá 5 giây chưa có, hay server báo không có người đó, thì hiện "Chưa lấy được thông tin.
    /// Hãy thử lại sau." và bảng vẫn mở. Chạm món đang mặc thì mở Chi tiết món chỉ xem (không nút), tính theo người được xem.
    /// </summary>
    sealed class PlayerInfoWindow : HudWindowBase
    {
        public const string Name = "PlayerInfo";

        long _id;
        bool _loading;
        Text _status;
        RectTransform _frame;
        InfoGeo _geo;

        public PlayerInfoWindow(HudWindows host) : base(host) { }

        public bool IsOpen => Current == Name;

        /// <summary>Mã người đang xem (đang tải hay đã vẽ), 0 khi đóng.</summary>
        internal long Showing => IsOpen ? _id : 0;

        internal bool Loading => IsOpen && _loading;

        internal string Status => _status != null ? _status.text : "";

        /// <summary>Chỗ các phần của bảng theo hướng màn hình; toạ độ trong khung, y xuống.</summary>
        internal readonly struct InfoGeo
        {
            public readonly Rect Box, Left, Tab, Pane;
            /// <summary>Rộng phần ô trang bị của cột trái (<c>sqp.s</c> khi dọc, cả cột khi ngang).</summary>
            public readonly float EquipW, IconX, BarX, HpTop;
            public readonly Vector2 Foot;

            public InfoGeo(Rect box, Rect left, Rect tab, Rect pane, float equipW, float iconX, float barX, float hpTop, Vector2 foot)
            {
                (Box, Left, Tab, Pane) = (box, left, tab, pane);
                (EquipW, IconX, BarX, HpTop, Foot) = (equipW, iconX, barX, hpTop, foot);
            }
        }

        // docs/app/player-menu-ui.md#bố-cục-dọc
        internal static InfoGeo Layout((int w, int h) stage)
        {
            if (!StageMode.Portrait)
            {
                var box = new Rect((HudStageSpec.Width - InfoSpec.W) / 2, InfoSpec.Top(HudStageSpec.Height), InfoSpec.W, InfoSpec.H);
                float paneTop = InfoSpec.PadTop + InfoSpec.TabH + InfoSpec.FactionH;
                return new InfoGeo(box, new Rect(InfoSpec.PadLeft, InfoSpec.PadTop, InfoSpec.LeftW, InfoSpec.ColumnH),
                    new Rect(InfoSpec.RightX, InfoSpec.PadTop, InfoSpec.TabW, InfoSpec.TabH),
                    new Rect(InfoSpec.RightX, paneTop, InfoSpec.RightW, InfoSpec.ColumnH - InfoSpec.TabH - InfoSpec.FactionH),
                    InfoSpec.LeftW, SheetSpec.IconX, SheetSpec.BarX, SheetSpec.HpTop, SheetSpec.CharacterFoot);
            }
            float content = PortraitSpec.W(stage.w) - 2 * InfoSpec.PadLeft, blockTop = InfoSpec.PadTop + PortraitSpec.SheetH + PortraitSpec.BlockGap;
            float equipW = content - SheetSpec.BarSlot;
            return new InfoGeo(FromStage(PortraitBox(stage.w, stage.h)), new Rect(InfoSpec.PadLeft, InfoSpec.PadTop, content, PortraitSpec.SheetH),
                new Rect(InfoSpec.PadLeft, blockTop, InfoSpec.TabW, InfoSpec.TabH),
                new Rect(InfoSpec.PadLeft, blockTop + InfoSpec.TabH + InfoSpec.FactionH, content, PortraitSpec.BlockH - InfoSpec.TabH - InfoSpec.FactionH),
                equipW, equipW + SheetSpec.IconDx, equipW + SheetSpec.BarDx, SheetSpec.SlotTop,
                SelfSpec.Figure.Foot((int)equipW));
        }

        /// <summary>Khung dọc trên stage thật (x, đỉnh y xuống), thu 1 vì khung không rộng hơn stage.</summary>
        internal static Rect PortraitBox(int stageW, int stageH)
        {
            float w = PortraitSpec.W(stageW);
            Rect box = HudPortraitDialogSpec.Box(w, PortraitSpec.H, stageW, stageH);
            return new Rect(box.x, box.y, w, PortraitSpec.H);
        }

        /// <param name="from">Mở từ menu người chơi trên bản đồ hay từ dòng Bảng xếp hạng (xem được cả người offline).</param>
        /// <param name="back">Nút đóng của bảng gọi sau khi đóng (mở từ BXH: về lại BXH như game gốc); null: chỉ đóng.</param>
        public void Open(long id, string name, InfoFrom from = InfoFrom.Map, System.Action back = null)
        {
            _geo = Layout(StageSize.Current());
            // Dialog đóng cửa sổ đang mở trước (OnHide xoá trạng thái), nên ghi người đang chờ sau đó.
            _frame = Dialog(Name, L.T("social.info.title"), _geo.Box);
            if (back != null) AfterCloseButton(_frame, back);
            _id = id;
            _loading = true;
            Panel(_frame, "Left", _geo.Left);
            Tab(_frame, L.T("self.tab.stats"), true, _geo.Tab.x, _geo.Tab.y, _geo.Tab.width, _geo.Tab.height, null);
            Rect pane = _geo.Pane;
            Panel(_frame, "Pane", pane);
            float statusW = pane.width - InfoSpec.LoadingInset;
            _status = UiKit.Txt(_frame, "Status", L.T("social.info.loading"), TextStyle.Body(InfoSpec.LoadingSize, Color.black, TextAnchor.MiddleCenter).Wrapped(),
                pane.x + (pane.width - statusW) / 2, pane.y + (pane.height - InfoSpec.LoadingH) / 2, statusW, InfoSpec.LoadingH);
            RectTransform frame = _frame;
            _frame.gameObject.AddComponent<Timer>().done = () =>
            {
                if (frame == _frame) TimedOut(); // hẹn giờ của bảng cũ (mở lại khi chưa xoá xong) không tính
            };
            string error = Hud.RequestPlayerSheet(id, from);
            if (error.Length > 0) Fail();
        }

        void TimedOut()
        {
            if (IsOpen && _loading) Fail();
        }

        void Fail()
        {
            _loading = false;
            if (_status != null) _status.text = L.T("social.info.failed");
        }

        /// <summary>Gói PlayerInfo của người <paramref name="id"/>; null: không có người đó.</summary>
        public void Arrived(long id, SocialState.PlayerSheet sheet)
        {
            if (!IsOpen || id != _id || !_loading) return;
            if (sheet == null)
            {
                Fail();
                return;
            }
            _loading = false;
            SheetColumn(_frame, sheet);
            if (sheet.StatsHidden)
            {
                // Game gốc 1.2.1 (com.g.f.sqfc.b 0x2dd6a88): bảng chỉ số để trống, nhãn "Đang tải" đổi thành câu này.
                _status.text = L.T("social.info.hidden");
                return;
            }
            _status.gameObject.SetActive(false);
            StatsColumn(_frame, sheet);
        }

        // docs/app/player-menu-ui.md#cột-trái-sqp-chỉ-xem
        void SheetColumn(RectTransform f, SocialState.PlayerSheet s)
        {
            InfoGeo g = _geo;
            RectTransform col = UiKit.Node(f, "Sheet", g.Left.x, g.Left.y, g.Left.width, g.Left.height);
            CharacterRecord c = s.Look;
            IReadOnlyList<int> codes = CharacterOptionSpec.ElementIds;
            int element = c.element == codes[0] ? 0 : c.element == codes[1] ? 1 : c.element == codes[2] ? 2 : 3;
            Image icon = UiKit.Img(col, "Element", HudCommonSpec.Elements, SheetSpec.Element);
            if (HudArt.Current != null && HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, element) is Sprite cell) icon.sprite = cell;
            Text level = UiKit.Txt(col, "Level", L.F("social.info.level", ("level", c.level)), TextStyle.Heading(SheetSpec.TextSize, Ink, TextAnchor.MiddleRight),
                0, SheetSpec.TextTop, g.EquipW - SheetSpec.LevelInset, SheetSpec.TextH);
            float nameW = g.EquipW - SheetSpec.NameX - SheetSpec.NameRightPad - TextWidth(level);
            Text name = UiKit.Txt(col, "Name", c.name, TextStyle.Heading(SheetSpec.TextSize, Ink, TextAnchor.MiddleLeft), SheetSpec.NameX, SheetSpec.TextTop,
                Mathf.Max(0, nameW), SheetSpec.TextH);
            name.text = HudInfo.Fit(name, c.name, Mathf.Max(0, nameW));
            for (int i = 0; i < SelfSpec.Equip.Left.Length; i++)
            {
                float y = SheetSpec.SlotTop + SheetSpec.SlotStep * i;
                Slot(col, s, SelfSpec.Equip.Left[i], SheetSpec.SlotLeftX, y);
                Slot(col, s, SelfSpec.Equip.Right[i], g.EquipW - SheetSpec.SlotRightInset, y);
            }
            if (CharacterSheets.Load() is CharacterSheets sheets)
            {
                RectTransform stand = UiKit.Node(col, "Character", g.Foot.x, g.Foot.y, 0, 0);
                var rig = new CharacterRig(stand, sheets, SelfSpec.CharacterScale * HudStageSpec.Scale) { FacingRight = true, WingPoseEnabled = false };
                rig.AddFootShadow();
                rig.Show(c, CharacterOptionSet.Default());
            }
            if (s.StatsHidden)
            {
                BarIcon(col, g, "Hp", SelfSpec.Bar.HpIcon, SelfSpec.Bar.HpIconSize, g.HpTop);
                UiKit.Txt(col, "Hp Hidden", L.T("social.info.hidden"), TextStyle.Heading(SheetSpec.BarTextSize, UiColor.Of(SheetSpec.HiddenInk), TextAnchor.MiddleCenter),
                    g.BarX, g.HpTop, SheetSpec.BarW, SheetSpec.TroughH);
            }
            else Bar(col, g, "Hp", SelfSpec.Bar.HpIcon, SelfSpec.Bar.HpIconSize, SelfSpec.Bar.HpFill, g.HpTop,
                s.MaxHp > 0 ? (float)s.Hp / s.MaxHp : 0, $"{s.Hp}/{s.MaxHp}");
            Bar(col, g, "Exp", SelfSpec.Bar.ExpIcon, SelfSpec.Bar.ExpIconSize, HudCommonSpec.BarExp, g.HpTop + SheetSpec.BarStep, s.ExpPercent / 100f,
                HudInfo.Percent(s.ExpPercent));
        }

        // docs/app/player-menu-ui.md#chạm-món-đang-mặc
        void Slot(RectTransform col, SocialState.PlayerSheet s, int kind, float x, float y)
        {
            ItemStack it = kind < s.Equipped.Length ? s.Equipped[kind] : null;
            if (it == null)
            {
                Image slot = UiKit.Img(col, "Equip " + kind, SelfSpec.Equip.Placeholders, x, y, SheetSpec.SlotSize, SheetSpec.SlotSize);
                if (HudArt.Current != null && HudArt.Current.Cell(SelfSpec.Equip.Placeholders, SelfSpec.Equip.PlaceholderCells, kind) is Sprite cell) slot.sprite = cell;
                return;
            }
            EmptySlot(col, "Equip " + kind, x, y, SheetSpec.SlotSize);
            ItemSlot(col, "Worn " + kind, it, x, y, SheetSpec.SlotSize, () => Host.ItemInfo(it, -1, -1, null, s.BonusOf(kind), s));
        }

        static void BarIcon(RectTransform col, InfoGeo g, string name, string iconKey, Vector2 iconSize, float top) =>
            UiKit.Img(col, name + " Icon", iconKey, g.IconX, top + SheetSpec.TroughH - iconSize.y, iconSize.x, iconSize.y);

        static void Bar(RectTransform col, InfoGeo g, string name, string iconKey, Vector2 iconSize, string fillKey, float top, float ratio, string text)
        {
            float y = top + SheetSpec.FillDy;
            BarIcon(col, g, name, iconKey, iconSize, top);
            UiKit.Img(col, name + " Trough", HudCommonSpec.Trough, g.BarX, top, SheetSpec.BarW, SheetSpec.TroughH);
            Image fill = UiKit.Img(col, name + " Fill", fillKey, g.BarX, y, SheetSpec.BarW, SheetSpec.BarH);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = Mathf.Clamp01(ratio);
            UiKit.Txt(col, name + " Text", text, TextStyle.Heading(SheetSpec.BarTextSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                g.BarX, y, SheetSpec.BarW, SheetSpec.BarTextH);
        }

        // docs/app/player-menu-ui.md#bảng-chỉ-số-sqax
        void StatsColumn(RectTransform f, SocialState.PlayerSheet s)
        {
            Rect pane = _geo.Pane;
            float x0 = pane.x + InfoSpec.PaneInset, y0 = pane.y + InfoSpec.PaneInset, w = pane.width - 2 * InfoSpec.PaneInset;
            RectTransform p = UiKit.Node(f, "Stats", x0, y0, w, pane.height - 2 * InfoSpec.PaneInset);
            float cardW = (w - StatsSpec.CardGap) / 2;
            UiKit.Txt(p, "PotentialTitle", L.T("self.stats.potential_title"), TextStyle.Body(StatsSpec.TitleSize, Ink, TextAnchor.MiddleLeft), 0, 0, w, StatsSpec.LineH);
            IReadOnlyList<string> attrs = AttributeSpec.Names;
            for (int i = 0; i < attrs.Count; i++)
            {
                float x = i % 2 == 0 ? 0 : w - cardW, y = StatsSpec.CardTop + (i < 2 ? 0 : StatsSpec.CardStep);
                Card(p, attrs[i], HudCommonSpec.RowCard, x, y, cardW, StatsSpec.CardH);
                UiKit.Txt(p, attrs[i] + " Name", attrs[i], TextStyle.Body(StatsSpec.TextSize, AttributeRules.IsMain(s.Look.element, i) ? GdxRed : Color.black, TextAnchor.MiddleLeft),
                    x + StatsSpec.NameDx, y + StatsSpec.TextDy, StatsSpec.NameW, StatsSpec.LineH);
                // Người khác: không có dấu cộng, số sát mép phải thẻ (docs/app/player-menu-ui.md#bảng-chỉ-số-sqax).
                UiKit.Txt(p, attrs[i] + " Value", s.Base[i].ToString(), TextStyle.Body(StatsSpec.TextSize, Color.black, TextAnchor.MiddleRight),
                    x + cardW - StatsSpec.OtherValueInset - StatsSpec.ValueW, y + StatsSpec.TextDy, StatsSpec.ValueW, StatsSpec.LineH);
            }
            UiKit.Img(p, "Line1", SelfSpec.Stats.Line, 0, StatsSpec.LineTop, w, 1);
            UiKit.Txt(p, "StatsTitle", L.T("self.stats.title"), TextStyle.Body(StatsSpec.TitleSize, Ink, TextAnchor.MiddleLeft), 0, StatsSpec.StatsTop, w, StatsSpec.LineH);
            List<KeyValuePair<string, string>> stats = s.Stats;
            int half = (stats.Count + 1) / 2;
            for (int i = 0; i < stats.Count; i++)
            {
                bool right = i >= half;
                int row = right ? i - half : i;
                float y = StatsSpec.RowTop + StatsSpec.RowStep * row, x = right ? w - cardW : 0, valueRight = (right ? w : cardW) - StatsSpec.RowValueInset;
                UiKit.Txt(p, stats[i].Key, stats[i].Key, TextStyle.Body(StatsSpec.TextSize, Color.black, TextAnchor.MiddleLeft), x, y, StatsSpec.NameW, StatsSpec.LineH);
                UiKit.Txt(p, stats[i].Key + " Value", stats[i].Value, TextStyle.Heading(StatsSpec.TextSize, Color.black, TextAnchor.MiddleRight),
                    valueRight - StatsSpec.ValueW, y, StatsSpec.ValueW, StatsSpec.LineH);
            }
        }

        protected internal override void OnHide()
        {
            _loading = false;
            _status = null;
            _frame = null;
        }

        /// <summary>Hẹn giờ của <c>com.mh.p.sqp</c> (5000 ms).</summary>
        sealed class Timer : MonoBehaviour
        {
            public System.Action done;
            float _elapsed;

            void Update()
            {
                _elapsed += Time.unscaledDeltaTime;
                if (_elapsed < InfoSpec.TimeoutSeconds || done == null) return;
                System.Action d = done;
                done = null;
                d();
            }
        }

        /// <summary>Hết giờ ngay (test).</summary>
        internal void ExpireForTest() => TimedOut();
    }
}
