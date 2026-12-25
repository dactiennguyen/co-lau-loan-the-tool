using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;
using Games.Core.Social;
using Games.UI.Screens;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Menu người chơi và hai hộp của nó (docs/app/player-menu-ui.md), so với captures/arena-2026-12-04: social-menu = kc-menu.png
        /// (5 nút, Khiêu chiến xám ngoài Đấu Trường), social-menu-arena (M29, cả 5 nút sáng), social-menu-blocked (Bỏ chặn chat),
        /// social-info = cs-chiso.png (bảng Thông tin đã có dữ liệu), social-info-loading, social-info-item (chạm Vũ khí: Chi tiết vật phẩm
        /// chỉ xem), social-info-hidden (người đó Ẩn Chỉ Số), social-report, social-report-pick. social-info-gem: vũ khí người đó có lỗ, đá, sao
        /// (bảng chi tiết xem được như của mình); -item chạm vũ khí, -end cuộn xuống cuối, -tap chạm viên đá đầu (thông báo tên đá), -full 10 sao 6 lỗ (dòng dài nhất).
        /// </summary>
        public static readonly string[] SocialScreens =
        {
            "social-menu", "social-menu-arena", "social-menu-blocked", "social-info", "social-info-fame", "social-info-hidden", "social-info-loading", "social-info-item", "social-info-costume", "social-info-costume-hidden", "social-report", "social-report-pick",
            "social-info-gem", "social-info-gem-item", "social-info-gem-end", "social-info-gem-tap", "social-info-gem-full",
        };

        static async Task<bool> SocialAt(GameApp app, LocalAuthService auth, string name)
        {
            await HudAt(app, auth, "hud");
            WorldScreen screen = app.Get<WorldScreen>();
            const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Instance;
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", Any).GetValue(screen);
            var other = new CharacterRecord { name = "NguoiChoiA", level = 105, element = 2 };
            hud.ShowSelected(other, 8120, 8120);
            var target = new PlayerMenuTarget { Id = 1001, Name = other.name, Level = other.level, MapId = name == "social-menu-arena" ? PlayerMenu.ArenaMapId : 1, MyLevel = 121 };
            if (name == "social-menu-blocked") hud.State.Social.BlockedChat.Add(new SocialState.BlockedPlayer { Id = 1001, Name = other.name });
            hud.SocialHandler = new MockSocial(); // Online giả: xin bảng "được gửi", bảng giả vẽ ngay sau
            MethodInfo run = typeof(WorldHud).GetMethod("RunPlayerAction", Any);
            switch (name)
            {
                case "social-info":
                case "social-info-fame":
                case "social-info-hidden":
                case "social-info-loading":
                case "social-info-item":
                case "social-info-costume":
                case "social-info-costume-hidden":
                case "social-info-gem":
                case "social-info-gem-item":
                case "social-info-gem-end":
                case "social-info-gem-tap":
                case "social-info-gem-full":
                    run.Invoke(hud, new object[] { PlayerAction.ViewInfo, target });
                    SocialState.PlayerSheet sheet = Sheet(other);
                    // Danh Vọng dòng 6 cột trái như RemoteSocialHandler.Sheet (giao thức 13); người đó đeo danh hiệu 723.
                    if (name == "social-info-fame")
                    {
                        sheet.Stats.Insert(5, new KeyValuePair<string, string>(Games.Core.Text.L.T("self.stat.fame"), "1234"));
                        sheet.Look.title = 723;
                    }
                    // Người đó đang Ẩn Chỉ Số: server gửi số 0 (gói StatsHidden trước PlayerInfo).
                    if (name == "social-info-hidden")
                    {
                        (sheet.StatsHidden, sheet.Hp, sheet.MaxHp) = (true, 0, 0);
                        sheet.Stats.Clear();
                    }
                    // Người đó mặc cải trang 800; -hidden: đang Ẩn Cải Trang, server gửi áo thường, món vẫn ở ô Cải trang.
                    if (name.StartsWith("social-info-costume"))
                    {
                        (sheet.Look.hat, sheet.Look.clothing, sheet.Look.weapon) = (91100, 71300, 83100);
                        if (name == "social-info-costume") sheet.Look.costume = 140800;
                        sheet.Equipped[2] = new ItemStack { ItemId = 800, Durability = -1, Plus = 4, Locked = true, Quality = Quality.Rare }.Stat(15, 7).Stat(14, 5).Stat(11, 3);
                    }
                    // Vũ khí người đó: 6 sao, 4 lỗ, 3 viên (lỗ 3 trống).
                    if (name.StartsWith("social-info-gem"))
                    {
                        RememberGems();
                        ItemStack w = sheet.Equipped[4].Stat(5, 96).Stat(3, 18).Stat(8, 4).Stat(16, 25); // tấn công, thân pháp, % chí mạng, chính xác
                        (w.Holes, w.Stars, w.Locked) = (4, 6, true);
                        w.Gems.AddRange(new[] { new GemSocket(GemKind.Attack, 4), new GemSocket(GemKind.Crit, 3),
                            GemSocket.Empty, new GemSocket(GemKind.Accuracy, 2) });
                        // -full: dòng dài nhất (10 sao, 6 lỗ đủ đá).
                        if (name == "social-info-gem-full")
                        {
                            (w.Holes, w.Stars) = (6, GemSpec.MaxStars);
                            w.Gems[2] = new GemSocket(GemKind.Vitality, 5);
                            w.Gems.AddRange(new[] { new GemSocket(GemKind.Defense, 6), new GemSocket(GemKind.Power, 1) });
                        }
                    }
                    if (name != "social-info-loading") hud.ShowPlayerSheet(1001, sheet);
                    if (name == "social-info-item" || (name.StartsWith("social-info-gem") && name != "social-info-gem"))
                        foreach (Button b in UnityEngine.Object.FindObjectsOfType<Button>())
                            if (b.name == "Worn 4") b.onClick.Invoke();
                    if (name == "social-info-gem-tap")
                    {
                        await Task.Delay(100); // bảng chi tiết dựng lại sau câu trả lời thưởng hệ: chạm ô của bảng còn lại
                        foreach (Button b in UnityEngine.Object.FindObjectsOfType<Button>())
                            if (b.name == "GemIcon 0" && b.gameObject.activeInHierarchy)
                            {
                                b.onClick.Invoke();
                                break;
                            }
                    }
                    if (name == "social-info-gem-end")
                    {
                        await Task.Delay(100);
                        FindDeep(screen.Root, "ItemInfo").GetComponentInChildren<ScrollRect>().verticalNormalizedPosition = 0;
                    }
                    break;
                case "social-report":
                case "social-report-pick":
                    run.Invoke(hud, new object[] { PlayerAction.Report, target });
                    if (name == "social-report-pick")
                    {
                        object windows = typeof(WorldHud).GetField("_windows", Any).GetValue(hud);
                        object report = windows.GetType().GetField("_report", Any).GetValue(windows);
                        var checks = (List<Button>)report.GetType().GetProperty("Checks", Any).GetValue(report);
                        checks[1].onClick.Invoke();
                    }
                    break;
                default:
                    hud.OpenPlayerMenu(target, null);
                    break;
            }
            await Task.Yield();
            return true;
        }

        /// <summary>Server giả cho mock: mọi gói "đã gửi", không trả lời.</summary>
        sealed class MockSocial : ISocialHandler
        {
            public string RequestInfo(long id, InfoFrom from) => "";
            public string Block(long id, string name) => "";
            public string Unblock(long id) => "";
            public string Report(long id, string name, ReportReason reason) => "";
            public void ReportTimedOut() { }
        }

        /// <summary>Bảng giả cấp 105 hệ 2 (số theo dạng cs-chiso.png, không phải số thật của ai).</summary>
        static SocialState.PlayerSheet Sheet(CharacterRecord look)
        {
            var s = new SocialState.PlayerSheet
            {
                Id = 1001, Look = look, Hp = 8120, MaxHp = 8120, ExpPercent = 37.4f, Base = new[] { 10, 15, 520, 115 }, Total = new[] { 10, 61, 615, 130 },
            };
            foreach ((string, string) kv in new[] { ("Cường Lực", "10"), ("Thân Pháp", "615"), ("Tấn Công", "655"), ("Chính Xác", "1845"), ("Sinh Lực", "8120"),
                ("Nội Lực", "61"), ("Thể Lực", "130"), ("P.Thủ", "444"), ("Né Tránh", "922"), ("Chí Mạng", "43%") })
                s.Stats.Add(new KeyValuePair<string, string>(kv.Item1, kv.Item2));
            s.Equipped[4] = new ItemStack { ItemId = 286, Element = 2, Plus = 6, Quality = Quality.Rare, Durability = 34, Uid = "mock-social-286" };
            return s;
        }
    }
}
