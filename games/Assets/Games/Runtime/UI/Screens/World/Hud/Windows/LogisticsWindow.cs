using System.Collections.Generic;
using Games.Core.Clan;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using DetailSpec = Games.UI.Specs.HudLogisticsSpec.Detail;
using Spec = Games.UI.Specs.HudLogisticsSpec;
using SuppliesSpec = Games.UI.Specs.HudLogisticsSpec.Supplies;
using TacticsSpec = Games.UI.Specs.HudLogisticsSpec.Tactics;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bảng Hậu cần của Doanh Trại (<c>com.g.r.sqcl</c>; docs/app/events/21-doanh-trai.md#bảng-hậu-cần): thẻ Binh pháp (<c>sqcp</c>) và
    /// Quân nhu (<c>sqcf</c>). Mở (NPC Hậu Cần Trại, gói Clan loại OpenLogistics) thì như <c>sqcl.a(Stage, tab)</c>: hiện "Đang tải...",
    /// gửi Mine rồi lệnh của thẻ; đổi thẻ gửi lại lệnh của thẻ. Nghiên cứu, Mua hỏi lại bằng hộp xác nhận một câu (<c>com.g.e.sqan</c>);
    /// chạm hàng Binh pháp mở hộp chi tiết (<c>sqco</c>), chạm hàng Quân nhu mở bảng chi tiết món. Lời báo của server là Notice.
    /// </summary>
    sealed class LogisticsWindow : HudWindowBase
    {
        static readonly Color Ink = UiColor.Of(Palette.Navy), Body = UiColor.Of(Palette.Hud.Slate), Gray = UiColor.Of(Palette.Hud.Muted),
            Alert = UiColor.Of(Palette.Hud.Alert), Green = UiColor.Of(Palette.Hud.OwnedGreen);

        IClanService _service;
        RectTransform _body, _page;
        LogisticsTab _tab;
        GameObject _detail;
        /// <summary>Vùng cuộn của thẻ đang vẽ: vẽ lại cùng thẻ (sau Nghiên cứu, Mua) giữ chỗ cuộn.</summary>
        ScrollRect _scroll;
        LogisticsTab _scrollTab;

        public LogisticsWindow(HudWindows host) : base(host) { }

        /// <summary>Thẻ đang xem (test, mock).</summary>
        internal LogisticsTab Tab => _tab;

        /// <summary>Hộp chi tiết Binh pháp đang mở (test, mock); null khi không có.</summary>
        internal GameObject Detail => _detail != null ? _detail : null;

        /// <summary>Vùng cuộn danh sách của thẻ đang xem (test, mock).</summary>
        internal ScrollRect Rows => _scroll;

        public void Open(LogisticsTab tab)
        {
            IClanService service = Hud.Clan;
            if (service == null)
            {
                HudToast(WorldHud.NotConnected);
                return;
            }
            Rect box = Spec.Box;
            float scale = 1;
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                box = FromStage(HudPortraitDialogSpec.Box(Spec.W, Spec.H, sw, sh));
                scale = HudPortraitDialogSpec.Scale(Spec.W, sw);
            }
            RectTransform f = Win("Logistics", L.T("clan.logistics.title"), box, scale);
            _body = UiKit.Node(f, "Body", 0, 0, Spec.W, Spec.H);
            _service = service;
            _tab = tab;
            _service.Changed += OnChanged;
            _service.Told += HudToast;
            Draw();
            if (Send(ClanRequest.Mine())) Send(ClanRequest.ForTab(_tab));
        }

        /// <summary>Gửi lệnh; mất kết nối thì báo như <see cref="ClanWindow"/>.</summary>
        bool Send(ClanRequest request)
        {
            if (_service != null && _service.Send(request)) return true;
            HudToast(WorldHud.NotConnected);
            return false;
        }

        protected internal override void OnHide()
        {
            if (_service != null)
            {
                _service.Changed -= OnChanged;
                _service.Told -= HudToast;
            }
            CloseDetail();
            _body = _page = null;
            _scroll = null;
        }

        void OnChanged(ClanKind kind)
        {
            if (_body == null) return;
            switch (kind)
            {
                case ClanKind.Mine:
                case ClanKind.Tactics when _tab == LogisticsTab.Tactics:
                case ClanKind.Research when _tab == LogisticsTab.Tactics:
                case ClanKind.Supplies when _tab == LogisticsTab.Supplies:
                case ClanKind.Buy when _tab == LogisticsTab.Supplies:
                    DrawPage();
                    break;
            }
        }

        void Draw()
        {
            _body.ClearChildren(detach: true, immediateOutsidePlay: true);
            var names = new[] { L.T("clan.logistics.tab.tactics"), L.T("clan.logistics.tab.supplies") };
            TabRow(_body, "Tabs", names, (int)_tab, Spec.TabX(names.Length), Spec.TabY, names.Length * (Spec.TabW + Spec.TabGap), Spec.TabH, Spec.TabW, Spec.TabGap,
                k =>
                {
                    _tab = (LogisticsTab)k;
                    DrawPage();
                    Send(ClanRequest.ForTab(_tab));
                });
            _page = UiKit.Node(_body, "Page", 0, 0, Spec.W, Spec.H);
            DrawPage();
        }

        void DrawPage()
        {
            if (_page == null) return;
            float? keep = _scroll != null && _scrollTab == _tab ? _scroll.verticalNormalizedPosition : (float?)null;
            _page.ClearChildren(detach: true, immediateOutsidePlay: true);
            _scroll = null;
            _scrollTab = _tab;
            if (_tab == LogisticsTab.Supplies) DrawSupplies(_page);
            else DrawTactics(_page);
            if (keep is float at && _scroll != null) _scroll.verticalNormalizedPosition = at;
        }

        static Text Line(Transform parent, string name, string text, bool heading, float size, Color color, float x, float y, float w, float h) =>
            UiKit.Txt(parent, name, text, heading ? TextStyle.Heading(size, color, TextAnchor.MiddleLeft) : TextStyle.Body(size, color, TextAnchor.MiddleLeft), x, y, w, h);

        void DisableButton(Button b)
        {
            b.interactable = false;
            Tint(b.transform, Spec.DisabledTint);
        }

        // ---- Binh pháp ----

        void DrawTactics(RectTransform page)
        {
            ClanMine mine = _service.Mine;
            IReadOnlyList<ClanTactic> rows = _service.Tactics;
            UiKit.Img(page, "FundIcon", Spec.FundIcon, Spec.HeadX, Spec.HeadY + (TacticsSpec.HeadH - Spec.IconSize) / 2, Spec.IconSize, Spec.IconSize);
            string fund = mine != null && mine.Joined ? ClanText.Money(mine.Fund) : "...";
            Line(page, "Fund", L.F("clan.tactics.fund", ("fund", fund)), false, HudFontSpec.Size16, Ink, Spec.HeadTextX, Spec.HeadY, Spec.HeadTextW, TacticsSpec.HeadH);
            if (mine != null && mine.UnpaidWeeks > 0)
                UiKit.Txt(page, "Warning", L.T("clan.tactics.unpaid"), TextStyle.Body(HudFontSpec.Size14, Alert, TextAnchor.MiddleLeft), TacticsSpec.Warning);
            Panel(page, "List", TacticsSpec.List);
            RectTransform list = Scroll(page, "Rows", TacticsSpec.Rows, out _scroll);
            if (rows == null || mine == null)
            {
                UiKit.Txt(list, "Loading", L.T("common.text.loading"), TextStyle.Body(HudFontSpec.Size16, Gray, TextAnchor.MiddleCenter), TacticsSpec.Empty);
                return;
            }
            int level = mine.Level;
            bool manager = ClanCamp.ShowsResearch(mine.MyRole);
            new ScrollList<ClanTactic>(list, TacticsSpec.RowTop, TacticsSpec.RowStep, TacticsSpec.ContentPad, TacticsSpec.MinContentH, (content, i, top, t) =>
            {
                Image card = Card(content, "Row " + i, CommonSpec.RowCard, TacticsSpec.RowX, top, TacticsSpec.RowW, TacticsSpec.RowH);
                UiKit.Click(card, () => OpenDetail(t)).transition = Selectable.Transition.None;
                Transform c = card.transform;
                UiKit.Img(c, "Icon", TacticsSpec.IconPrefix + t.Id, TacticsSpec.IconX, TacticsSpec.IconY, TacticsSpec.Icon, TacticsSpec.Icon).raycastTarget = false;
                float w = TacticsSpec.TextW - (manager ? TacticsSpec.ButtonCell : 0);
                float y1 = TacticsSpec.TextY + (TacticsSpec.TextH - TacticsSpec.Line1H - TacticsSpec.Line2H) / 2;
                Line(c, "Name", ClanText.TacticTitle(t), true, HudFontSpec.Size16, Ink, TacticsSpec.TextX, y1, w, TacticsSpec.Line1H).raycastTarget = false;
                Line(c, "Note", ClanText.TacticNote(t, level), false, HudFontSpec.Size14, ClanCamp.Suspended(t) ? Alert : Gray, TacticsSpec.TextX,
                    y1 + TacticsSpec.Line1H, w, TacticsSpec.Line2H).raycastTarget = false;
                if (!manager) return;
                ClanTactic shown = t;
                Button research = ColorBtn(c, L.T("clan.tactics.research"), CommonSpec.Button.Blue, TacticsSpec.Button, () =>
                    UiKit.Ask(Host.HudRoot, ClanText.ResearchConfirm(shown, _service.Mine?.Fund ?? 0), () => Send(ClanRequest.Research(shown.Id))),
                    Spec.ButtonFont);
                if (!ClanCamp.CanResearch(t, level)) DisableButton(research);
            }).Fill(rows);
        }

        void CloseDetail()
        {
            if (_detail != null) Object.Destroy(_detail);
            _detail = null;
        }

        /// <summary>Hộp chi tiết (<c>sqco.a(Stage, sqah)</c>): cấp hiện tại, mô tả, từng cấp (đã có xanh lá), dòng cuối; chỉ có nút đóng.</summary>
        void OpenDetail(ClanTactic t)
        {
            CloseDetail();
            Image block = UiKit.Image("Tactic Detail", UiKit.Overlay(Host.HudRoot), new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            _detail = block.gameObject;
            _detail.AddComponent<UiModal>();
            RectTransform pane = UiKit.Node(block.transform, "Pane", 0, 0, DetailSpec.PaneW, 0, Edge.C);
            Image back = Panel(pane, "List", 0, 0, DetailSpec.PaneW, 0);
            RectTransform text = Scroll(pane, "Text", 0, 0, DetailSpec.PaneW, 0, out ScrollRect scroll);
            float x = DetailSpec.BackPad + DetailSpec.TextPad, y = DetailSpec.BackPad + DetailSpec.TextPad;
            Text Add(string name, string s, bool heading, float size, Color color, float lineH)
            {
                Text l = UiKit.Txt(text, name, s, (heading ? TextStyle.Heading(size, color, TextAnchor.UpperLeft) : TextStyle.Body(size, color, TextAnchor.UpperLeft)).Wrapped(),
                    x, y, DetailSpec.TextW, lineH);
                float h = Mathf.Max(lineH, Mathf.Ceil(l.preferredHeight / HudStageSpec.Scale));
                UiKit.Put(l.rectTransform, x, y, DetailSpec.TextW, h);
                y += h;
                return l;
            }
            Add("Level", L.F("clan.tactics.detail_level", ("level", t.Level), ("max", t.Max)), true, HudFontSpec.Size16, Ink, DetailSpec.Line16);
            bool none = string.IsNullOrEmpty(t.Description);
            Add("Description", none ? L.T("clan.tactics.no_description") : t.Description, false, HudFontSpec.Size16, none ? Gray : Body, DetailSpec.Line16);
            for (int k = 1; k <= t.Effects.Count; k++)
                Add("Effect " + k, ClanText.TacticEffect(t, k), false, HudFontSpec.Size16, k <= t.Level ? Green : Gray, DetailSpec.Line16);
            Add("Footer", L.T("clan.tactics.footer"), false, HudFontSpec.Size14, Gray, DetailSpec.Line14);
            float textH = y - DetailSpec.BackPad - DetailSpec.TextPad;
            float paneH = Mathf.Min(DetailSpec.MaxH, textH + 2 * (DetailSpec.TextPad + DetailSpec.BackPad));
            ContentHeight(text, textH + 2 * (DetailSpec.TextPad + DetailSpec.BackPad));
            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(DetailSpec.PaneW, paneH);
            BagDialog.Shell(block.transform, t.Name, box, CloseDetail);
            UiKit.Put(pane, Edge.C, box.Pane.x, box.Pane.y, DetailSpec.PaneW, paneH);
            UiKit.Put(back.rectTransform, 0, 0, DetailSpec.PaneW, paneH);
            UiKit.Put((RectTransform)scroll.transform, 0, 0, DetailSpec.PaneW, paneH);
            pane.SetAsLastSibling();
            scroll.verticalNormalizedPosition = 1;
        }

        // ---- Quân nhu ----

        void DrawSupplies(RectTransform page)
        {
            ClanSupplies s = _service.Supplies;
            UiKit.Img(page, "MeritIcon", Spec.MeritIcon, Spec.HeadX, Spec.HeadY + (SuppliesSpec.HeadH - Spec.IconSize) / 2, Spec.IconSize, Spec.IconSize);
            string merit = s == null ? L.T("clan.supplies.merit_loading") : L.F("clan.supplies.merit", ("merit", ClanText.Money(s.Merit)));
            Line(page, "Merit", merit, false, HudFontSpec.Size16, Ink, Spec.HeadTextX, Spec.HeadY, Spec.HeadTextW, SuppliesSpec.HeadH);
            Panel(page, "List", SuppliesSpec.List);
            RectTransform list = Scroll(page, "Rows", SuppliesSpec.Rows, out _scroll);
            UiKit.Txt(page, "Footer", L.F("clan.supplies.stay", ("days", s?.StayDays ?? new ClanSupplies().StayDays)),
                TextStyle.Body(HudFontSpec.Size14, Gray, TextAnchor.MiddleCenter), SuppliesSpec.Footer);
            if (s == null || s.Rows.Count == 0)
            {
                UiKit.Txt(list, "Empty", s == null ? L.T("common.text.loading") : L.T("clan.supplies.empty"), TextStyle.Body(HudFontSpec.Size16, Gray,
                    TextAnchor.MiddleCenter), SuppliesSpec.Empty);
                if (s == null) return;
            }
            new ScrollList<ClanSupply>(list, SuppliesSpec.RowTop, SuppliesSpec.RowStep, SuppliesSpec.ContentPad, SuppliesSpec.MinContentH, (content, i, top, row) =>
            {
                Image card = Card(content, "Row " + i, CommonSpec.RowCard, SuppliesSpec.RowX, top, SuppliesSpec.RowW, SuppliesSpec.RowH);
                Transform c = card.transform;
                var it = new ItemStack { ItemId = ServerItemIds.ClientItemId(row.Item), Locked = true };
                UiKit.Click(card, () => Host.ItemInfo(it, -1, -1)).transition = Selectable.Transition.None;
                // Ô của sqcf không ghi số lượng [Đo ảnh dt-17]: ô vẽ bản sao số lượng 0, bảng chi tiết vẫn là 1 món.
                ItemStack shown = it.Clone();
                shown.Quantity = 0;
                Image cell = ItemSlot(c, "Item", shown, SuppliesSpec.IconX, SuppliesSpec.IconY, SuppliesSpec.Icon, null);
                if (!row.Open) Tint(cell.transform, SuppliesSpec.Dim);
                string name = Items.Get(it.ItemId)?.name ?? L.F("item.info.unknown_name", ("id", it.ItemId));
                float y = SuppliesSpec.TextY;
                Line(c, "Name", name, true, HudFontSpec.Size16, Ink, SuppliesSpec.TextX, y, SuppliesSpec.TextW, SuppliesSpec.Line1H).raycastTarget = false;
                y += SuppliesSpec.Line1H;
                Line(c, "Price", L.F("clan.supplies.price", ("price", ClanText.Money(row.Price)), ("bought", row.Bought), ("week", row.Week)), false, HudFontSpec.Size14,
                    Body, SuppliesSpec.TextX, y, SuppliesSpec.TextW, SuppliesSpec.Line2H).raycastTarget = false;
                y += SuppliesSpec.Line2H;
                string status = ClanText.SupplyLine(row, s.Merit);
                Line(c, "Status", status, false, HudFontSpec.Size14, Alert, SuppliesSpec.TextX, y, SuppliesSpec.TextW, SuppliesSpec.Line2H).raycastTarget = false;
                uint id = row.Row;
                string ask = L.F("clan.supplies.confirm", ("name", name), ("price", ClanText.Money(row.Price)));
                Button buy = ColorBtn(c, L.T("clan.supplies.buy"), CommonSpec.Button.Yellow, SuppliesSpec.Button,
                    () => UiKit.Ask(Host.HudRoot, ask, () => Send(ClanRequest.Buy(id))), Spec.ButtonFont);
                if (status.Length > 0) DisableButton(buy);
            }).Fill(s.Rows);
        }
    }
}
