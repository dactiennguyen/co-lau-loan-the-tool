using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using InfoSpec = Games.UI.Specs.HudPlayerMenuSpec.Info;
using SheetSpec = Games.UI.Specs.HudPlayerMenuSpec.Sheet;
using StatsSpec = Games.UI.Specs.HudPlayerMenuSpec.Stats;
using SelfSpec = Games.UI.Specs.HudSelfSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bảng "Thông tin" của người chơi khác (<c>com.g.e.sqfe</c>, docs/app/player-menu-ui.md#xem-thông-tin-comgesqfe): khung
    /// 680 × 425, cột trái là bảng nhân vật chỉ xem (<c>sqp</c>, không thanh vàng, không ô Ẩn Nón), cột phải là tab "Chỉ số" và bảng
    /// chỉ số (<c>sqax</c>). Mở thì hiện "Đang tải thông tin..." và xin bảng; quá 5 giây chưa có, hay server báo không có người đó,
    /// thì hiện "Chưa lấy được thông tin. Hãy thử lại sau." và bảng vẫn mở.
    /// </summary>
    sealed class PlayerInfoWindow : HudWindowBase
    {
        public const string Name = "PlayerInfo";

        long _id;
        bool _loading;
        Text _status;
        RectTransform _frame;

        public PlayerInfoWindow(HudWindows host) : base(host) { }

        public bool IsOpen => Current == Name;

        /// <summary>Mã người đang xem (đang tải hay đã vẽ), 0 khi đóng.</summary>
        internal long Showing => IsOpen ? _id : 0;

        internal bool Loading => IsOpen && _loading;

        internal string Status => _status != null ? _status.text : "";

        public static Rect Box((int w, int h) stage)
        {
            if (StageMode.Portrait) return FromStage(HudPortraitDialogSpec.Box(InfoSpec.W, InfoSpec.H, stage.w, stage.h));
            return new Rect((HudStageSpec.Width - InfoSpec.W) / 2, InfoSpec.Top(HudStageSpec.Height), InfoSpec.W, InfoSpec.H);
        }

        public void Open(long id, string name)
        {
            // Dialog đóng cửa sổ đang mở trước (OnHide xoá trạng thái), nên ghi người đang chờ sau đó.
            _frame = Dialog(Name, L.T("social.info.title"), Box(StageSize.Current()));
            _id = id;
            _loading = true;
            Panel(_frame, "Left", InfoSpec.PadLeft, InfoSpec.PadTop, InfoSpec.LeftW, InfoSpec.ColumnH);
            Tab(_frame, L.T("self.tab.stats"), true, InfoSpec.RightX, InfoSpec.PadTop, InfoSpec.TabW, InfoSpec.TabH, null);
            Rect pane = Pane();
            Panel(_frame, "Pane", pane);
            _status = UiKit.Txt(_frame, "Status", L.T("social.info.loading"), TextStyle.Body(InfoSpec.LoadingSize, Color.black, TextAnchor.MiddleCenter).Wrapped(),
                pane.x + (pane.width - InfoSpec.LoadingW) / 2, pane.y + (pane.height - InfoSpec.LoadingH) / 2, InfoSpec.LoadingW, InfoSpec.LoadingH);
            RectTransform frame = _frame;
            _frame.gameObject.AddComponent<Timer>().done = () =>
            {
                if (frame == _frame) TimedOut(); // hẹn giờ của bảng cũ (mở lại khi chưa xoá xong) không tính
            };
            string error = Hud.RequestPlayerSheet(id);
            if (error.Length > 0) Fail();
        }

        static Rect Pane() => new Rect(InfoSpec.RightX, InfoSpec.PadTop + InfoSpec.TabH + InfoSpec.FactionH, InfoSpec.RightW,
            InfoSpec.ColumnH - InfoSpec.TabH - InfoSpec.FactionH);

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
            _status.gameObject.SetActive(false);
            SheetColumn(_frame, sheet);
            StatsColumn(_frame, sheet);
        }

        // docs/app/player-menu-ui.md#cột-trái-sqp-chỉ-xem
        void SheetColumn(RectTransform f, SocialState.PlayerSheet s)
        {
            RectTransform col = UiKit.Node(f, "Sheet", InfoSpec.PadLeft, InfoSpec.PadTop, InfoSpec.LeftW, InfoSpec.ColumnH);
            CharacterRecord c = s.Look;
            IReadOnlyList<int> codes = CharacterOptionSpec.ElementIds;
            int element = c.element == codes[0] ? 0 : c.element == codes[1] ? 1 : c.element == codes[2] ? 2 : 3;
            Image icon = UiKit.Img(col, "Element", HudCommonSpec.Elements, SheetSpec.Element);
            if (HudArt.Current != null && HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, element) is Sprite cell) icon.sprite = cell;
            Text level = UiKit.Txt(col, "Level", L.F("social.info.level", ("level", c.level)), TextStyle.Heading(SheetSpec.TextSize, Ink, TextAnchor.MiddleRight),
                0, SheetSpec.TextTop, SheetSpec.LevelRight, SheetSpec.TextH);
            float nameW = InfoSpec.LeftW - SheetSpec.NameX - SheetSpec.NameRightPad - TextWidth(level);
            Text name = UiKit.Txt(col, "Name", c.name, TextStyle.Heading(SheetSpec.TextSize, Ink, TextAnchor.MiddleLeft), SheetSpec.NameX, SheetSpec.TextTop,
                Mathf.Max(0, nameW), SheetSpec.TextH);
            name.text = HudInfo.Fit(name, c.name, Mathf.Max(0, nameW));
            for (int i = 0; i < SelfSpec.Equip.Left.Length; i++)
            {
                float y = SheetSpec.SlotTop + SheetSpec.SlotStep * i;
                Slot(col, s, SelfSpec.Equip.Left[i], SheetSpec.SlotLeftX, y);
                Slot(col, s, SelfSpec.Equip.Right[i], SheetSpec.SlotRightX, y);
            }
            if (CharacterSheets.Load() is CharacterSheets sheets)
            {
                RectTransform stand = UiKit.Node(col, "Character", SheetSpec.CharacterFoot.x, SheetSpec.CharacterFoot.y, 0, 0);
                new CharacterRig(stand, sheets, SelfSpec.CharacterScale * HudStageSpec.Scale) { FacingRight = true }.Show(c, CharacterOptionSet.Default());
            }
            Bar(col, "Hp", SelfSpec.Bar.HpIcon, SelfSpec.Bar.HpIconSize, SelfSpec.Bar.HpFill, SheetSpec.HpTop,
                s.MaxHp > 0 ? (float)s.Hp / s.MaxHp : 0, $"{s.Hp}/{s.MaxHp}");
            Bar(col, "Exp", SelfSpec.Bar.ExpIcon, SelfSpec.Bar.ExpIconSize, HudCommonSpec.BarExp, SheetSpec.ExpTop, s.ExpPercent / 100f,
                HudInfo.Percent(s.ExpPercent));
        }

        static void Slot(RectTransform col, SocialState.PlayerSheet s, int kind, float x, float y)
        {
            ItemStack it = kind < s.Equipped.Length ? s.Equipped[kind] : null;
            if (it == null)
            {
                Image slot = UiKit.Img(col, "Equip " + kind, SelfSpec.Equip.Placeholders, x, y, SheetSpec.SlotSize, SheetSpec.SlotSize);
                if (HudArt.Current != null && HudArt.Current.Cell(SelfSpec.Equip.Placeholders, SelfSpec.Equip.PlaceholderCells, kind) is Sprite cell) slot.sprite = cell;
                return;
            }
            EmptySlot(col, "Equip " + kind, x, y, SheetSpec.SlotSize);
            // Bảng chỉ xem: chạm món của người khác không mở gì (game gốc chưa đo).
            ItemSlot(col, "Worn " + kind, it, x, y, SheetSpec.SlotSize, null);
        }

        static void Bar(RectTransform col, string name, string iconKey, Vector2 iconSize, string fillKey, float top, float ratio, string text)
        {
            UiKit.Img(col, name + " Icon", iconKey, SheetSpec.IconX, top + SheetSpec.BarH - iconSize.y, iconSize.x, iconSize.y);
            UiKit.Img(col, name + " Trough", HudCommonSpec.Trough, SheetSpec.BarX, top, SheetSpec.BarW, SheetSpec.BarH);
            Image fill = UiKit.Img(col, name + " Fill", fillKey, SheetSpec.BarX, top, SheetSpec.BarW, SheetSpec.BarH);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = Mathf.Clamp01(ratio);
            float w = SheetSpec.BarW;
            UiKit.Txt(col, name + " Text", text, TextStyle.Heading(SheetSpec.BarTextSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                SheetSpec.BarTextCenterX - w / 2, top, w, SheetSpec.BarH);
        }

        // docs/app/player-menu-ui.md#bảng-chỉ-số-sqax
        void StatsColumn(RectTransform f, SocialState.PlayerSheet s)
        {
            Rect pane = Pane();
            float x0 = pane.x + InfoSpec.PaneInset, y0 = pane.y + InfoSpec.PaneInset, w = pane.width - 2 * InfoSpec.PaneInset;
            RectTransform p = UiKit.Node(f, "Stats", x0, y0, w, pane.height - 2 * InfoSpec.PaneInset);
            float cardW = (w - StatsSpec.CardGap) / 2;
            UiKit.Txt(p, "PotentialTitle", L.T("self.stats.potential_title"), TextStyle.Body(StatsSpec.TitleSize, Ink, TextAnchor.MiddleLeft), 0, 0, w, StatsSpec.LineH);
            // Điểm tiềm năng chưa cộng của người khác: server không gửi (game gốc gửi 0, [Đo CS1]).
            UiKit.Txt(p, "Potential", "0", TextStyle.Body(StatsSpec.TitleSize, Ink, TextAnchor.MiddleRight), 0, 0, w, StatsSpec.LineH);
            IReadOnlyList<string> attrs = AttributeSpec.Names;
            for (int i = 0; i < attrs.Count; i++)
            {
                float x = i % 2 == 0 ? 0 : w - cardW, y = StatsSpec.CardTop + (i < 2 ? 0 : StatsSpec.CardStep);
                Card(p, attrs[i], HudCommonSpec.RowCard, x, y, cardW, StatsSpec.CardH);
                UiKit.Txt(p, attrs[i] + " Name", attrs[i], TextStyle.Body(StatsSpec.TextSize, AttributeRules.IsMain(s.Look.element, i) ? GdxRed : Color.black, TextAnchor.MiddleLeft),
                    x + StatsSpec.NameDx, y + StatsSpec.TextDy, StatsSpec.NameW, StatsSpec.LineH);
                UiKit.Txt(p, attrs[i] + " Value", s.Base[i].ToString(), TextStyle.Body(StatsSpec.TextSize, Color.black, TextAnchor.MiddleRight),
                    x + cardW - StatsSpec.ValueInset - StatsSpec.ValueW, y + StatsSpec.TextDy, StatsSpec.ValueW, StatsSpec.LineH);
                // sqax vẽ dấu cộng cả khi xem người khác; không bấm được.
                UiKit.Img(p, attrs[i] + " Plus", HudCommonSpec.IconPlus, x + cardW - StatsSpec.PlusInset, y + StatsSpec.PlusDy, StatsSpec.PlusSize,
                    StatsSpec.PlusSize).raycastTarget = false;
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
