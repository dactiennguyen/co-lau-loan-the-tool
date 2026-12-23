using System;
using Games.Core.Clan;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Spec = Games.UI.Specs.HudClanDetailSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed partial class ClanDialogs
    {
        GameObject _detail;
        uint _detailId;

        /// <summary>Mã sứ quân của hộp chi tiết đang mở; 0 khi hộp đang mở không phải hộp chi tiết.</summary>
        internal uint DetailId => _open != null && _open == _detail ? _detailId : 0;

        /// <summary>
        /// Hộp chi tiết một sứ quân (<c>com.g.r.sqbg</c>; vị trí ở <see cref="HudClanDetailSpec"/>, chữ theo <c>sqbg.b()</c> 0x3651dc4): cờ lớn,
        /// tên, "Cấp d[, hạng m]", Chủ soái; Quân số, Thanh thế, Cách nhận người; ô Cáo thị; nút theo cờ đã xin và cách nhận: đã xin
        /// "Huỷ đơn" + "Đóng" (đều <c>btn-gray-bd-16</c>), chưa xin và không Đóng cửa "Xin vào" (<c>blue-bd-2-16</c>) + "Đóng", Đóng cửa chỉ
        /// "Đóng" (<c>cmp h,2</c> 0x36597fc). Bấm Xin vào / Huỷ đơn giữ hộp; cửa sổ vẽ lại theo Mine mới.
        /// </summary>
        public void Detail(ClanDetail d, bool applied, Action<uint> apply, Action<uint> cancel)
        {
            Close();
            Image block = UiKit.Image("Clan Detail", UiKit.Overlay(_hudRoot()), new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            _open = _detail = block.gameObject;
            _open.AddComponent<UiModal>();
            _detailId = d.Id;
            float h = Spec.ContentH + Spec.Spacer;
            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(Spec.Width, h);
            BagDialog.Shell(block.transform, L.T("clan.window.title"), box, Close);
            RectTransform pane = UiKit.Node(block.transform, "Pane", 0, 0, Spec.Width, h, Edge.C);
            UiKit.Put(pane, Edge.C, box.Pane.x, box.Pane.y, Spec.Width, h);

            UiKit.Img(pane, "Banner", HudClanSpec.BannerPrefix + Mathf.Clamp(d.Flag, 0, HudClanSpec.MaxFlag), Spec.Banner);
            Line(pane, "Name", d.Name, HudFontSpec.Size18, Ink, Spec.Name);
            string level = d.Rank > 0 ? L.F("clan.detail.level_rank", ("level", d.Level), ("rank", d.Rank)) : L.F("clan.detail.level", ("level", d.Level));
            Line(pane, "Level", level, HudFontSpec.Size16, SlateInk, Spec.Level);
            Line(pane, "Leader", L.F("clan.info.leader", ("name", d.Leader)), HudFontSpec.Size16, SlateInk, Spec.Leader);
            Line(pane, "Members", L.F("clan.detail.members", ("members", d.Members), ("capacity", d.Capacity)), HudFontSpec.Size16, SlateInk, Spec.Members);
            Line(pane, "Prestige", L.F("clan.detail.prestige", ("prestige", ClanText.Money(d.Prestige))), HudFontSpec.Size16, SlateInk, Spec.Prestige);
            Line(pane, "Admission", L.F("clan.detail.admission", ("admission", ClanText.Admission(d.Admission)), ("level", d.MinLevel)), HudFontSpec.Size16,
                SlateInk, Spec.Admission);
            UiKit.Nine(pane, "NoticeBox", CommonSpec.RowCard, CommonSpec.RowCardSlice, Spec.NoticeBox);
            // Thông báo do người chơi gõ: NoTags để <size>, <color>… không thành thẻ rich text.
            string notice = string.IsNullOrEmpty(d.Notice) ? L.T("clan.overview.notice_empty") : L.F("clan.overview.notice", ("notice", NoTags(d.Notice)));
            Text n = UiKit.Txt(pane, "Notice", notice, TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.MiddleLeft).Wrapped(), Spec.Notice);
            n.verticalOverflow = VerticalWrapMode.Truncate;

            uint id = d.Id;
            if (applied)
                DetailButtons(pane, L.T("clan.list.cancel"), HudFrameSpec.Button.Gray, () => cancel(id));
            else if (d.Admission != ClanAdmission.Closed)
                DetailButtons(pane, L.T("clan.list.join"), HudFrameSpec.Button.Blue, () => apply(id));
            else
                DetailButtons(pane, null, null, null);
        }

        static void Line(RectTransform pane, string name, string text, float size, Color color, Rect r) =>
            UiKit.Txt(pane, name, text, TextStyle.Body(size, color, TextAnchor.MiddleLeft), r);

        /// <summary>Nút đầu (nếu có) rồi "Đóng", căn giữa hàng nút.</summary>
        void DetailButtons(RectTransform pane, string first, string key, Action click)
        {
            int count = first != null ? 2 : 1;
            float x = (Spec.Width - count * Spec.ButtonW - (count - 1) * Spec.ButtonGap) / 2;
            if (first != null)
            {
                SkinBtn(pane, first, key, x, Spec.ButtonY, Spec.ButtonW, Spec.ButtonH, click, Spec.ButtonFont);
                x += Spec.ButtonW + Spec.ButtonGap;
            }
            SkinBtn(pane, L.T("common.button.close"), HudFrameSpec.Button.Gray, x, Spec.ButtonY, Spec.ButtonW, Spec.ButtonH, Close, Spec.ButtonFont);
        }
    }
}
