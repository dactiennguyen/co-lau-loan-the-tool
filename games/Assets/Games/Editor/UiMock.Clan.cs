using System;
using Games.Core.Clan;
using Games.Core.Text;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Bảng Sứ quân trên server giả <see cref="MockClanServer"/> (docs/app/hud-windows.md#sứ-quân-comgpsqi):
        /// <c>hud-clan</c> chưa vào (danh sách, một đơn đã gửi), <c>hud-clan-wait</c> vừa rời còn chờ, <c>hud-clan-create</c> hộp Lập sứ
        /// quân, <c>hud-clan-member</c> Tổng quan của Tinh binh (2 nút), <c>hud-clan-leader</c> Tổng quan của Chủ soái (4 nút),
        /// <c>hud-clan-disbanding</c> Chủ soái đang giải tán, <c>hud-clan-activity</c> / <c>-members</c> / <c>-applications</c> / <c>-log</c>
        /// các tab của Chủ soái (Thành viên chọn sẵn dòng 2), <c>hud-clan-invite</c> hộp Lời mời, <c>hud-clan-detail</c> hộp chi tiết của dòng 1
        /// (Tự duyệt, chưa xin, hạng 1), <c>hud-clan-detail-applied</c> dòng 3 (đã xin, có cáo thị), <c>hud-clan-detail-closed</c> dòng 5 (Đóng).
        /// Bảng Hậu cần (docs/app/events/21-doanh-trai.md#bảng-hậu-cần; so với <c>captures/arena-2026-12-04/dt-15..dt-18.png</c>, Tinh binh
        /// như ảnh): <c>hud-clan-logistics</c> / <c>-end</c> Binh pháp đầu / cuối danh sách, <c>-leader</c> Chủ soái (nút Nghiên cứu),
        /// <c>-unpaid</c> sứ quân thiếu lương, <c>hud-clan-tactic-detail</c> hộp chi tiết Luyện binh, <c>hud-clan-research-confirm</c> hỏi
        /// nghiên cứu, <c>hud-clan-supplies</c> / <c>-end</c> Quân nhu, <c>hud-clan-buy-confirm</c> hỏi mua, <c>hud-clan-camp-zone</c> hộp khu
        /// ở doanh trại (tên sứ quân). Tiễu phỉ (docs/app/events/23-danh-phi.md#bản-làm-lại): <c>hud-clan-activity-raid</c> tab Hoạt động khi
        /// sứ quân đang đánh ải 1 (Chủ soái khởi binh), <c>hud-clan-activity-lair</c> Tinh binh xem lúc đã tới sào huyệt,
        /// <c>hud-clan-activity-warlord</c> Tinh binh xem lượt Phỉ tướng (khí lực còn / tổng).
        /// Trả tên để <see cref="WorldHud.Open"/> mở (null: không mở cửa sổ) và việc làm sau khi mở.
        /// </summary>
        static (string part, Action<WorldHud> after) ClanAt(WorldHud hud, string part)
        {
            MockClanServer server = part switch
            {
                "clan" or "clan-create" or "clan-invite" or "clan-detail" or "clan-detail-applied" or "clan-detail-closed" => MockClanServer.NotJoined(),
                "clan-wait" => MockClanServer.NotJoined(waitMinutes: 23 * 60 + 15),
                "clan-member" => MockClanServer.Joined(ClanRole.Soldier),
                "clan-disbanding" => MockClanServer.Joined(ClanRole.Leader, disbanding: true),
                "clan-logistics" or "clan-logistics-end" or "clan-tactic-detail" or "clan-supplies" or "clan-supplies-end" or "clan-buy-confirm" =>
                    MockClanServer.Camp(ClanRole.Elite),
                "clan-logistics-unpaid" => MockClanServer.Camp(ClanRole.Leader, unpaid: true),
                "clan-logistics-leader" or "clan-research-confirm" or "clan-camp-zone" => MockClanServer.Camp(ClanRole.Leader),
                "clan-activity-raid" => MockClanServer.Raiding(ClanRole.Leader),
                "clan-activity-lair" => MockClanServer.Raiding(ClanRole.Soldier, lair: true),
                "clan-activity-warlord" => MockClanServer.Warlord(ClanRole.Elite),
                _ => MockClanServer.Joined(ClanRole.Leader),
            };
            hud.ClanService = server.Client;
            AfterShot.Add(() =>
            {
                hud.CloseClanInvite();
                hud.ClanService = null;
                // Hộp chi tiết Binh pháp, hộp hỏi Nghiên cứu / Mua nằm trên lớp phủ của HUD.
                foreach (Transform t in UiKit.Overlay(hud.Windows.HudRoot))
                    if (t.name == "Ask" || t.name == "Tactic Detail") UnityEngine.Object.DestroyImmediate(t.gameObject);
                hud.State.Zone.Label = null;
                hud.State.Zone.Fixed = false;
                hud.State.Zone.Arrow = true;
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
                case "clan-detail":
                case "clan-detail-applied":
                case "clan-detail-closed":
                    string row = part == "clan-detail" ? "Row 0" : part == "clan-detail-applied" ? "Row 2" : "Row 4";
                    return ("clan", h => ClickDeep(FindDeep(h.Windows.CurrentRoot, "Rows"), row));
                case "clan-logistics":
                case "clan-logistics-leader":
                case "clan-logistics-unpaid":
                    return ("clan-logistics", null);
                case "clan-logistics-end":
                    return ("clan-logistics", h => ScrollToEnd(h));
                case "clan-tactic-detail":
                    return ("clan-logistics", h => ClickDeep(FindDeep(h.Windows.CurrentRoot, "Rows"), "Row 0"));
                case "clan-research-confirm":
                    return ("clan-logistics", h => ClickDeep(FindDeep(h.Windows.CurrentRoot, "Row 0"), L.T("clan.tactics.research")));
                case "clan-supplies":
                    return ("clan-supplies", null);
                case "clan-supplies-end":
                    return ("clan-supplies", h => ScrollToEnd(h));
                case "clan-buy-confirm":
                    return ("clan-supplies", h => ClickDeep(FindDeep(h.Windows.CurrentRoot, "Row 0"), L.T("clan.supplies.buy")));
                case "clan-camp-zone":
                    server.Client.Send(ClanRequest.Mine());
                    hud.State.Zone.Label = server.Client.Mine?.Name ?? "";
                    hud.State.Zone.Fixed = true;
                    hud.State.Zone.Arrow = false;
                    hud.Refresh();
                    return (null, null);
                case "clan-activity-raid":
                case "clan-activity-lair":
                case "clan-activity-warlord":
                    return ("clan-activity", null);
                case "clan-wait":
                case "clan-member":
                case "clan-leader":
                case "clan-disbanding":
                    return ("clan", null);
                default:
                    return (part, null);
            }
        }

        /// <summary>Cuộn danh sách của bảng đang mở xuống cuối (ảnh dt-16, dt-18).</summary>
        static void ScrollToEnd(WorldHud h)
        {
            UnityEngine.UI.ScrollRect scroll = FindDeep(h.Windows.CurrentRoot, "Rows").GetComponent<UnityEngine.UI.ScrollRect>();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0;
        }
    }
}
