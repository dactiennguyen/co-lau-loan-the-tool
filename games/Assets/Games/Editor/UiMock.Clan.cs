using System;
using Games.Core.Clan;
using Games.Core.Text;
using Games.Dev;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Bảng Sứ quân trên server giả <see cref="MockClanServer"/> (docs/app/hud-windows.md#sứ-quân-comgpsqi):
        /// <c>hud-clan</c> chưa vào (danh sách, một đơn đã gửi), <c>hud-clan-wait</c> vừa rời còn chờ, <c>hud-clan-create</c> hộp Lập sứ
        /// quân, <c>hud-clan-member</c> Tổng quan của Tinh binh (2 nút), <c>hud-clan-leader</c> Tổng quan của Chủ soái (4 nút),
        /// <c>hud-clan-disbanding</c> Chủ soái đang giải tán, <c>hud-clan-activity</c> / <c>-members</c> / <c>-applications</c> / <c>-log</c>
        /// các tab của Chủ soái (Thành viên chọn sẵn dòng 2), <c>hud-clan-invite</c> hộp Lời mời.
        /// Trả tên để <see cref="WorldHud.Open"/> mở (null: không mở cửa sổ) và việc làm sau khi mở.
        /// </summary>
        static (string part, Action<WorldHud> after) ClanAt(WorldHud hud, string part)
        {
            MockClanServer server = part switch
            {
                "clan" or "clan-create" or "clan-invite" => MockClanServer.NotJoined(),
                "clan-wait" => MockClanServer.NotJoined(waitMinutes: 23 * 60 + 15),
                "clan-member" => MockClanServer.Joined(ClanRole.Soldier),
                "clan-disbanding" => MockClanServer.Joined(ClanRole.Leader, disbanding: true),
                _ => MockClanServer.Joined(ClanRole.Leader),
            };
            hud.ClanService = server.Client;
            AfterShot.Add(() =>
            {
                hud.CloseClanInvite();
                hud.ClanService = null;
            });
            switch (part)
            {
                case "clan-invite":
                    hud.ClanInvited(MockClanServer.SampleInvite());
                    return (null, null);
                case "clan-create":
                    return ("clan", h => ClickDeep(h.Windows.CurrentRoot, L.T("clan.list.create")));
                case "clan-members":
                    return (part, h => ClickDeep(FindDeep(h.Windows.CurrentRoot, "Rows"), "Row 2"));
                case "clan-wait":
                case "clan-member":
                case "clan-leader":
                case "clan-disbanding":
                    return ("clan", null);
                default:
                    return (part, null);
            }
        }
    }
}
