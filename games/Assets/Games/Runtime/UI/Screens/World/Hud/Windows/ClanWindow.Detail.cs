using Games.Core.Clan;

namespace Games.UI.Screens
{
    sealed partial class ClanWindow
    {
        /// <summary>Detail tới (sau khi chạm một dòng): mở hộp chi tiết; đã ở sứ quân thì thôi.</summary>
        void ShowDetail()
        {
            ClanDetail d = Service.Detail;
            ClanMine mine = Service.Mine;
            if (d == null || (mine != null && mine.Joined)) return;
            OpenDetail(d, d.Applied);
        }

        /// <summary>
        /// Mine mới khi hộp chi tiết đang mở (vừa Xin vào / Huỷ đơn): đã vào sứ quân thì đóng hộp, không thì vẽ lại nút theo đơn trong Mine
        /// (game gốc <c>sqct.a(sqv)</c>: hộp đang hiện mà đã vào thì ẩn, không thì vẽ lại).
        /// </summary>
        void RefreshDetail()
        {
            ClanDetail d = Service.Detail;
            ClanMine mine = Service.Mine;
            if (_dialogs.DetailId == 0 || d == null || mine == null || d.Id != _dialogs.DetailId) return;
            if (mine.Joined)
            {
                _dialogs.Close();
                return;
            }
            OpenDetail(d, mine.Applied.Contains(d.Id));
        }

        void OpenDetail(ClanDetail d, bool applied) =>
            _dialogs.Detail(d, applied, id => Send(ClanRequest.Apply(id)), id => Send(ClanRequest.CancelApply(id)));
    }
}
