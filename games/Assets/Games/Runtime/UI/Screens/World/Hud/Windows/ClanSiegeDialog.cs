using System;
using System.Collections.Generic;
using Games.Core.Clan;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Spec = Games.UI.Specs.HudClanSpec.Siege;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bảng Tranh hùng 12 châu (<c>com.g.r.sqb</c>, khung <c>sqbb</c>; docs/app/events/22-su-quan.md#sqa--sqb-12-châu-lệnh-31): hàng đầu lịch +
    /// trạng thái khởi binh, danh sách 12 châu, ô quyền lợi của châu đang chọn, hàng nút (Khởi binh / Đổi sang châu này / Huỷ khởi binh,
    /// hay lý do không có nút). Mở từ nút "12 châu" (chưa vào sứ quân) và nút "Xem" của khối Tranh hùng 12 châu (tab Hoạt động); bảng gửi
    /// lệnh 31 rồi chờ gói SiegeBoard, bấm nút hỏi lại (<c>sqd</c>) rồi gửi lệnh 30. Số đo ở <see cref="HudClanSpec.Siege"/>.
    /// </summary>
    sealed class ClanSiegeDialog
    {
        static readonly Color Alert = UiColor.Of(Palette.Hud.Alert);

        readonly Func<Transform> _hudRoot;
        readonly Action<ClanRequest> _send;
        IClanService _service;
        GameObject _root;
        RectTransform _pane, _head, _rows, _detail, _buttons;
        /// <summary>Đã nhận bảng sau lần mở này (game gốc hiện "Đang tải..." tới khi gói tới).</summary>
        bool _loaded;
        int _chau;

        public ClanSiegeDialog(Func<Transform> hudRoot, Action<ClanRequest> send)
        {
            _hudRoot = hudRoot;
            _send = send;
        }

        /// <summary>Bảng đang mở (test, mock); null khi không có.</summary>
        internal GameObject Current => _root != null ? _root : null;

        /// <summary>Mã châu đang chọn (test).</summary>
        internal int Chau => _chau;

        public void Close()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _pane = _head = _rows = _detail = _buttons = null;
            _service = null;
        }

        /// <summary>Mở bảng (<c>sqb.b(Stage)</c>): "Đang tải..." tới khi gói SiegeBoard tới; người gọi gửi lệnh 31.</summary>
        public void Open(IClanService service)
        {
            Close();
            _service = service;
            _loaded = false;
            // Game gốc tạo sqb mới mỗi lần mở (trường m = 0): chọn lại từ đầu (châu đang khởi binh, không thì hàng đầu).
            _chau = 0;
            Image block = UiKit.Image("Clan Siege", UiKit.Overlay(_hudRoot()), new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            _root = block.gameObject;
            _root.AddComponent<UiModal>();
            float h = Spec.ContentH + Spec.Spacer;
            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(Spec.W, h);
            BagDialog.Shell(block.transform, L.T("clan.activity.war"), box, Close);
            _pane = UiKit.Node(block.transform, "Pane", 0, 0, Spec.W, h, Edge.C);
            UiKit.Put(_pane, Edge.C, box.Pane.x, box.Pane.y, Spec.W, h);

            _head = UiKit.Node(_pane, "Head", Spec.HeadX, Spec.HeadY, Spec.HeadW, Spec.HeadH);
            Panel(_pane, "List", Spec.List);
            _rows = Scroll(_pane, "Rows", Spec.Rows, out _);
            Panel(_pane, "Detail", Spec.Detail);
            _detail = Scroll(_pane, "DetailRows", Spec.DetailRows, out _);
            _buttons = UiKit.Node(_pane, "Buttons", 0, Spec.ButtonRowY, Spec.W, Spec.ButtonH);
            Draw();
        }

        /// <summary>Gói SiegeBoard tới (sau lệnh 31, hay sau lệnh 30 của mình): vẽ lại, giữ châu đang chọn.</summary>
        public void BoardArrived()
        {
            if (_root == null) return;
            _loaded = true;
            Draw();
        }

        /// <summary>Mine đổi (vào / rời sứ quân): vẽ lại trạng thái "Đang giữ".</summary>
        public void Refresh()
        {
            if (_root != null) Draw();
        }

        SiegeBoard Board => _loaded ? _service?.Board : null;

        uint MyClanId => _service?.Mine is ClanMine m && m.Joined ? m.Id : 0;

        static TimeSpan Offset => TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow);

        void Draw()
        {
            SiegeBoard b = Board;
            if (b != null) _chau = ClanSiege.Selected(b, _chau);
            DrawHead(b);
            DrawRows(b);
            DrawDetail(b);
            DrawButtons(b);
        }

        /// <summary>Hàng đầu (<c>sqb.h</c>, <c>sqcx.b/a</c>): lịch (giai đoạn khác Khởi binh: chữ của project) rồi trạng thái khởi binh.</summary>
        void DrawHead(SiegeBoard b)
        {
            _head.ClearChildren(detach: true, immediateOutsidePlay: true);
            float y = (Spec.HeadH - Spec.HeadLine1H - Spec.HeadLine2H) / 2;
            string line1 = b != null ? ClanSiege.PhaseLine(b, Offset) : ClanSiege.Schedule(null, Offset);
            UiKit.Txt(_head, "Schedule", line1, TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.MiddleLeft), 0, y, Spec.HeadW, Spec.HeadLine1H);
            UiKit.Txt(_head, "Status", b != null ? ClanSiege.Status(b) : "", TextStyle.Heading(HudFontSpec.Size16, Ink, TextAnchor.MiddleLeft), 0,
                y + Spec.HeadLine1H, Spec.HeadW, Spec.HeadLine2H);
        }

        /// <summary>Vẽ lại danh sách, giữ chỗ đang cuộn rồi cuộn tới hàng đang chọn nếu nó khuất.</summary>
        void DrawRows(SiegeBoard b)
        {
            Vector2 keep = _rows.anchoredPosition;
            _rows.ClearChildren(detach: true, immediateOutsidePlay: true);
            if (b == null || b.Rows.Count == 0)
            {
                // Bảng trống: server tắt 12 châu (game gốc: lỗi tải thì "Chưa tải được thông tin châu.").
                string text = b == null ? L.T("common.text.loading") : L.T("clan.siege.failed");
                UiKit.Txt(_rows, "Empty", text, TextStyle.Body(HudFontSpec.Size16, Muted, TextAnchor.MiddleCenter), Spec.Empty);
                ContentHeight(_rows, Spec.MinContentH);
                return;
            }
            uint myClan = MyClanId;
            int selectedIndex = 0;
            new ScrollList<SiegeChau>(_rows, Spec.RowTop, Spec.RowStep, Spec.ContentPad, Spec.MinContentH, (content, i, top, c) =>
            {
                bool selected = c.Id == _chau;
                if (selected) selectedIndex = i;
                Image card = Card(content, "Row " + i, selected ? CommonSpec.RowCardSelected : CommonSpec.RowCard, Spec.RowX, top, Spec.RowW, Spec.RowH);
                int id = c.Id;
                UiKit.Click(card, () => Select(id)).transition = Selectable.Transition.None;
                Transform t = card.transform;
                float left = Spec.CellY + (Spec.CellH - Spec.NameH - Spec.InfoH) / 2;
                Line(t, "Name", ClanSiege.RowTitle(c), true, HudFontSpec.Size16, Ink, TextAnchor.MiddleLeft, Spec.LeftX, left, Spec.LeftW, Spec.NameH);
                Line(t, "Info", ClanSiege.RowInfo(c), false, HudFontSpec.Size14, Muted, TextAnchor.MiddleLeft, Spec.LeftX, left + Spec.NameH, Spec.LeftW, Spec.InfoH);
                float right = Spec.CellY + (Spec.CellH - 2 * Spec.RightLineH) / 2;
                Line(t, "Declared", ClanSiege.RowDeclared(c), false, HudFontSpec.Size14, SlateInk, TextAnchor.MiddleRight, Spec.RightX, right, Spec.RightW,
                    Spec.RightLineH);
                Line(t, "State", ClanSiege.RowStatus(b, c, myClan), false, HudFontSpec.Size14, OwnedInk, TextAnchor.MiddleRight, Spec.RightX,
                    right + Spec.RightLineH, Spec.RightW, Spec.RightLineH);
            }).Fill(b.Rows);
            _rows.anchoredPosition = keep;
            ShowRow(selectedIndex, b.Rows.Count);
        }

        /// <summary>Cuộn danh sách cho thấy hàng đang chọn (châu đang khởi binh có thể ở cuối danh sách) [project đặt].</summary>
        void ShowRow(int index, int count)
        {
            float scrollable = Mathf.Max(Spec.MinContentH, Spec.ContentPad + Spec.RowStep * count) - Spec.Rows.height;
            float top = Spec.RowTop + Spec.RowStep * index,
                current = Mathf.Clamp(_rows.anchoredPosition.y / HudStageSpec.Scale, 0, Mathf.Max(0, scrollable));
            _rows.anchoredPosition = new Vector2(0, current * HudStageSpec.Scale);
            if (scrollable <= 0) return;
            if (top >= current && top + Spec.RowH <= current + Spec.Rows.height) return;
            _rows.anchoredPosition = new Vector2(0, Mathf.Clamp(top - Spec.RowTop, 0, scrollable) * HudStageSpec.Scale);
        }

        /// <summary>Ô chi tiết (<c>sqb.h</c>): "Quyền lợi giữ châu (một tuần): " + tên (chelthm16 <c>sqcj.a</c>), "- Riêng châu: …" (regular14
        /// <c>sqcj.d</c>), các dòng "- …" (regular14 <c>sqcj.b</c>), xuống hàng.</summary>
        void DrawDetail(SiegeBoard b)
        {
            _detail.ClearChildren(detach: true, immediateOutsidePlay: true);
            SiegeChau c = b?.Find(_chau);
            if (c == null)
            {
                ContentHeight(_detail, Spec.DetailRows.height);
                return;
            }
            float y = Spec.DetailTextTop;
            void Add(string name, string text, bool heading, float size, Color color, float lineH)
            {
                TextStyle style = (heading ? TextStyle.Heading(size, color, TextAnchor.UpperLeft) : TextStyle.Body(size, color, TextAnchor.UpperLeft)).Wrapped();
                Text l = UiKit.Txt(_detail, name, text, style, Spec.DetailTextX, y, Spec.DetailTextW, lineH);
                float h = Mathf.Max(lineH, Mathf.Ceil(l.preferredHeight / HudStageSpec.Scale));
                UiKit.Put(l.rectTransform, Spec.DetailTextX, y, Spec.DetailTextW, h);
                y += h;
            }
            Add("Title", L.F("clan.siege.detail.title", ("name", c.Name)), true, HudFontSpec.Size16, Ink, Spec.DetailTitleH);
            string perk = ClanSiege.Perk(c);
            if (perk.Length > 0) Add("Perk", L.F("clan.siege.detail.perk", ("perk", perk)), false, HudFontSpec.Size14, AmberInk, Spec.DetailLineH);
            IReadOnlyList<string> lines = ClanSiege.Benefits(b, c);
            for (int i = 0; i < lines.Count; i++)
                Add("Line " + i, L.F("clan.siege.detail.line", ("text", lines[i])), false, HudFontSpec.Size14, SlateInk, Spec.DetailLineH);
            ContentHeight(_detail, Mathf.Max(Spec.DetailRows.height, y + Spec.DetailPad));
            _detail.anchoredPosition = Vector2.zero;
        }

        /// <summary>Hàng nút (<c>sqb.h</c>): có hành động thì một nút 200 × 40 giữa hàng, không thì lý do chữ đỏ.</summary>
        void DrawButtons(SiegeBoard b)
        {
            _buttons.ClearChildren(detach: true, immediateOutsidePlay: true);
            if (b == null || b.Find(_chau) == null) return;
            SiegeAction action = ClanSiege.Action(b, _chau);
            if (action == SiegeAction.None)
            {
                UiKit.Txt(_buttons, "Reason", ClanSiege.Reason(b), TextStyle.Body(HudFontSpec.Size14, Alert, TextAnchor.MiddleLeft), Spec.Reason.x, 0,
                    Spec.Reason.width, Spec.Reason.height);
                return;
            }
            int chau = _chau;
            string ask = ClanSiege.Confirm(action, b, chau, Offset);
            ColorBtn(_buttons, ClanSiege.Button(action), ClanSiege.RedButton(action) ? CommonSpec.Button.Red : CommonSpec.Button.Yellow, (Spec.W - Spec.ButtonW) / 2,
                0, Spec.ButtonW, Spec.ButtonH, () => UiKit.Ask(_hudRoot(), ask, () =>
                {
                    ClanRequest request = ClanSiege.Request(action, chau);
                    if (request != null) _send(request);
                }), Spec.ButtonFont);
        }

        /// <summary>Chạm một hàng (<c>sqc.a(int)</c> → <c>sqb.a(int)</c>): chọn châu, vẽ lại hàng, ô chi tiết và nút.</summary>
        void Select(int chau)
        {
            if (_root == null || chau == _chau) return;
            _chau = chau;
            SiegeBoard b = Board;
            DrawRows(b);
            DrawDetail(b);
            DrawButtons(b);
        }

        static Text Line(Transform parent, string name, string text, bool heading, float size, Color color, TextAnchor anchor, float x, float y, float w, float h)
        {
            Text t = UiKit.Txt(parent, name, text, heading ? TextStyle.Heading(size, color, anchor) : TextStyle.Body(size, color, anchor), x, y, w, h);
            t.raycastTarget = false;
            return t;
        }
    }
}
