using Games.Core.Clan;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Sứ quân của server (Online, <see cref="RemoteClan"/>); null: server giả <see cref="OfflineMocks.Clan"/> của Games.Dev.</summary>
        public IClanService ClanService;

        IClanService _offlineClan;
        ClanDialogs _clanInvite;

        /// <summary>Sứ quân đang dùng: server, hay server giả của bản Offline (dựng một lần); null khi không có.</summary>
        internal IClanService Clan => ClanService ?? (_offlineClan ??= Mocks?.Clan?.Invoke());

        /// <summary>Server bảo mở bảng Hậu cần (NPC Hậu Cần Trại, gói Clan loại OpenLogistics).</summary>
        public void OpenLogistics(LogisticsTab tab) => _windows.Logistics(tab);

        /// <summary>Chạm hộp khu (<c>sqfu.f()</c>): bản đồ không đổi khu được thì chỉ báo, còn lại mở cửa sổ Khu vực.</summary>
        void TapZone()
        {
            if (State.Zone.Fixed) UiKit.Toast(_root, Games.Core.Text.L.T("zone.label.fixed"));
            else _windows.Zone();
        }

        /// <summary>Mở bảng Sứ quân ở tab <paramref name="tab"/> (tab không có theo chức thì về Tổng quan).</summary>
        public void OpenClan(ClanTab tab = ClanTab.Overview) => _windows.Clan(tab);

        ClanDialogs ClanInviteBox => _clanInvite ??= new ClanDialogs(() => _windows.HudRoot, text => UiKit.Toast(_root, text));

        /// <summary>Có người mời mình vào sứ quân (gói Clan loại Invite): hộp "Lời mời" đếm ngược; Đồng ý / Từ chối gửi lệnh 10.</summary>
        public void ClanInvited(ClanInvite invite)
        {
            IClanService service = Clan;
            uint id = invite.ClanId;
            ClanInviteBox.Invite(invite, accept =>
            {
                if (service == null || !service.Send(ClanRequest.AnswerInvite(id, accept))) UiKit.Toast(_root, NotConnected);
            });
        }

        /// <summary>Hộp Lời mời đang mở (test, mock); null khi không có.</summary>
        internal UnityEngine.GameObject ClanInviteOpen => _clanInvite?.Current;

        /// <summary>Đăng xuất, đổi bản đồ: đóng hộp Lời mời còn mở.</summary>
        public void CloseClanInvite() => _clanInvite?.Close();
    }
}
