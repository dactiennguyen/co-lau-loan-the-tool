using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.Boss;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Welfare;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] HudScreens =
        {
            "hud", "hud-quest-long", "hud-donate", "hud-donate-menu", "hud-donate-window", "hud-donate-typed", "hud-dpad", "hud-collapsed", "hud-chat", "hud-menu", "hud-self", "hud-self-stats", "hud-self-stats-many", "hud-self-skills", "hud-mail",
            "hud-settings", "hud-settings-idle", "hud-settings-pickup", "hud-settings-pickup-epic", "hud-settings-pickup-noitem", "hud-worldmap", "hud-worldmap-select", "hud-zone", "hud-events", "hud-welfare", "hud-baodien", "hud-bachho", "hud-bachho-history", "hud-bachho-session", "hud-todo",
            "hud-nap", "hud-auto", "hud-auto-skill", "hud-auto-mana", "hud-auto-bottom", "hud-auto-bottom-open", "hud-auto-unlimited", "hud-auto-mobs", "hud-auto-mobs-paused", "hud-auto-mobs-stopped", "hud-titles", "hud-titles-online", "hud-titles-all", "hud-self-stats-fame", "hud-quests", "hud-quests-side", "hud-friends", "hud-clan",
            "hud-clan-wait", "hud-clan-create", "hud-clan-member", "hud-clan-leader", "hud-clan-disbanding", "hud-clan-activity", "hud-clan-members",
            "hud-clan-applications", "hud-clan-log", "hud-clan-invite", "hud-clan-detail", "hud-clan-detail-applied", "hud-clan-detail-closed", "hud-clan-logistics", "hud-clan-logistics-end", "hud-clan-logistics-leader",
            "hud-clan-logistics-unpaid", "hud-clan-tactic-detail", "hud-clan-research-confirm", "hud-clan-supplies", "hud-clan-supplies-end", "hud-clan-buy-confirm",
            "hud-clan-camp-zone", "hud-clan-activity-raid", "hud-clan-activity-lair", "hud-clan-activity-warlord", "hud-clan-siege", "hud-clan-siege-switch", "hud-clan-siege-confirm", "hud-clan-siege-fresh",
            "hud-clan-siege-member", "hud-clan-siege-none", "hud-clan-siege-running", "hud-clan-siege-zone", "hud-privilege", "hud-privilege-loading", "hud-logout",
        };

        static async Task<bool> HudAt(GameApp app, LocalAuthService auth, string name)
        {
            await WorldAt(app, auth, "M24+gender=1");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            CharacterRecord c = app.Character;
            c.name = "NhanVat";
            c.level = 121;
            c.element = 2;
            HudState s = hud.State;
            s.Character.Hp = 1003; s.Character.MaxHp = 1003; s.Character.ExpPercent = 56.5f; s.Zone.Current = 0; s.Mail.Dot = true; s.Welfare.Dots = WelfareMessages.DotCheckIn;
            s.Quest.Title = "Chúa Tể Nguyệt Đàm"; s.Quest.Goal = "Tiêu diệt Mầm Yêu (0/10)";
            // Mục tiêu dài nhất của world.toml (nhiệm vụ 14) và tên dài nhất (23 chữ): chữ phải nằm trong nền xám của bảng.
            if (name == "hud-quest-long") (s.Quest.Title, s.Quest.Goal) = ("Người Đứng Đầu Lam Lĩnh", "Gặp Tướng Quân Lê Viễn (đường đi: Vân Sơn - Rìa Hồng Giang)");
            s.Character.Id = 100005016; s.Money.Xu = 9398217; s.Money.Kim = 0; s.Character.GoldBar = 9842; s.Character.GoldBarCap = 10000;
            s.Character.Potential = 0; s.Character.Attributes = new[] { 10, 20, 490, 130 }; s.Items.BagOpen = 42; s.Frame.Ping = 28; s.Character.SkillPoints = 0;
            s.Character.Stats.Clear();
            foreach ((string, string) kv in new[] { ("Cường Lực", "10"), ("Thân Pháp", "615"), ("Tấn Công", "655"), ("Chính Xác", "1845"), ("Sinh Lực", "1003"),
                ("Nội Lực", "61"), ("Thể Lực", "130"), ("P.Thủ", "444"), ("Né Tránh", "922"), ("Chí Mạng", "43%") })
                s.Character.Stats.Add(new KeyValuePair<string, string>(kv.Item1, kv.Item2));
            s.Zone.Population = new[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            s.Mail.Inbox.Clear();
            s.Mail.Inbox.Add(new MailState.Mail { Title = "Quà tham gia Bạch Hổ", Time = "1 giờ trước", Claimed = true });
            s.Mail.Inbox.Add(new MailState.Mail { Title = "Tranh hùng 12 châu", Time = "1 giờ trước", Gift = true });
            s.Mail.Inbox.Add(new MailState.Mail { Title = "Thưởng Tiểu phi", Time = "Hôm qua", Claimed = true, Read = true });
            s.Welfare.LuckyFlips = 1; s.Welfare.CheckinDay = 29; s.Welfare.CheckedIn = true;
            s.TopUp.Enabled = true; // so với game gốc (có nạp); game thật đang tắt, docs/app/hud-windows.md#nút-nạp-ẩn
            // docs/app/hud-windows.md#nút-nạp-kim: như game thật (nút Nạp ẩn), server bật nút Nạp Kim, đang chọn một người chơi.
            s.DonateButton = name.StartsWith("hud-donate");
            if (s.DonateButton) s.TopUp.Enabled = false;
            hud.ShowSelected(s.DonateButton ? c : null, 800, 1003);
            s.BachHo.Status = "Boss đã bị tiêu diệt"; s.BachHo.Session = "Phiên 29/11/2026 21:00"; s.BachHo.Killer = "Kết liễu: NguoiChoiG (Bậc 3)  199.821";
            s.BachHo.Tier = 2; s.BachHo.TierInfo[2] = "Cấp 101 - 150   Ngưỡng 30.000   26 người";
            s.BachHo.Tiers[2].Clear();
            foreach ((string, int, long) r in new[] { ("NguoiChoiA", 145, 1572602L), ("NguoiChoiB", 124, 1021406L), ("NguoiChoiC", 120, 847303L), ("NguoiChoiD", 131, 715932L),
                ("NguoiChoiE", 133, 680202L), ("NguoiChoiF", 114, 570695L) })
                s.BachHo.Tiers[2].Add(new BachHoState.BossRow { Name = r.Item1, Level = r.Item2, Damage = r.Item3 });
            s.BachHo.Mine = "Bạn: Bậc 3, hạng 18"; s.BachHo.MineValue = "178.747";
            MockBachHoHistory(s.BachHoHistory);
            FillHudLists(s);
            hud.CloseAll();
            if (name.StartsWith("hud-auto"))
            {
                // docs/app/auto-fight-original.md#server-trả-s2c1276
                screen.UnlinkAutoSend();
                app.AutoFarm.Clock.Set(false, 0, 0, 0, AutoFarmSpec.DefaultLevel, GameClock.UtcNowMs);
                AfterShot.Add(() => app.AutoFarm.Reset(0));
                AutoWindowMock(app, hud, app.Character, name);
            }
            // Các màn mock dùng chung một HUD: bỏ thông báo nổi của màn trước (vd. hud-welfare-net-checked) để không lọt sang ảnh sau.
            foreach (Games.UI.UiToast old in UiKit.Overlay(screen.Root).GetComponentsInChildren<Games.UI.UiToast>(true))
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            hud.SetQuickRowOpen(name != "hud-collapsed", true);
            typeof(WorldHud).GetMethod("SetControlMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(hud, new object[] { name == "hud-dpad" });
            hud.Refresh();
            // Nhãn FPS | Ping tự đổi mỗi 0,5 s; ảnh mock chụp ngay nên đổi luôn theo Ping giả vừa đặt.
            FindDeep(screen.Root, "Fps")?.GetComponent<Games.UI.FpsPingLabel>()?.Refresh();
            // Danh vọng, danh hiệu (game-server/docs/rules/arena.md#danh-hiệu, giao thức 14): dòng Danh Vọng thứ 6 cột trái như
            // RemoteWorldSource; sổ danh hiệu Online như gói Titles: 726 đang đeo còn 29 ngày, 723 đã có còn 6 ngày, có nút Đeo / Tháo.
            if (name == "hud-self-stats-fame") s.Character.Stats.Insert(5, new KeyValuePair<string, string>(Games.Core.Text.L.T("self.stat.fame"), "1234"));
            // Ô Ẩn Chỉ Số khi server có tính năng này (gói StatsHidden); -fame: đang tích.
            if (name.StartsWith("hud-self-stats")) (s.Character.StatsToggle, s.Character.StatsHidden) = (true, name == "hud-self-stats-fame");
            if (name == "hud-titles-online")
            {
                long now = GameClock.UtcNowMs, until = now + 29L * 86_400_000 + 5 * 3_600_000;
                var book = new Games.Core.Character.TitleBook { ServerNowMs = now, ReceivedMs = now, Worn = 726 };
                book.Rows.Add(new Games.Core.Character.TitleRow { Title = 723, UntilMs = now + 6L * 86_400_000 });
                book.Rows.Add(new Games.Core.Character.TitleRow { Title = 726, UntilMs = until });
                RemoteWorldSource.ApplyTitle(s, new Games.Core.Character.CharacterInfo { Title = 726, TitleUntil = until }, book, now);
            }
            if (name.StartsWith("hud-titles-all"))
            {
                // Đủ 16 danh hiệu (docs/remake/title-art.md), hud-titles-all=N: đang đeo, chọn sẵn cái thứ N (từ 0).
                long now = GameClock.UtcNowMs, until = now + 30L * 86_400_000;
                int worn = Games.Dev.MockPlayers.TitleIds[int.TryParse(name.Substring("hud-titles-all".Length).TrimStart('='), out int n) ? n : 0];
                var book = new Games.Core.Character.TitleBook { ServerNowMs = now, ReceivedMs = now, Worn = worn };
                foreach (int id in Games.Dev.MockPlayers.TitleIds) book.Rows.Add(new Games.Core.Character.TitleRow { Title = id, UntilMs = until });
                RemoteWorldSource.ApplyTitle(s, new Games.Core.Character.CharacterInfo { Title = worn, TitleUntil = until }, book, now);
                name = "hud-titles";
            }
            else if (name == "hud-titles" || name == "hud-quests" || name == "hud-quests-side")
            {
                var a = new HudState();
                OfflineMocks.Registered.World?.Seed(a); // danh hiệu và nhiệm vụ mẫu của nguồn giả
                s.Titles.Entries = a.Titles.Entries; s.Titles.Worn = a.Titles.Worn;
                s.Quest.Id = a.Quest.Id; s.Quest.Name = a.Quest.Name; s.Quest.Description = a.Quest.Description;
                s.Quest.Steps = a.Quest.Steps; s.Quest.StepIndex = a.Quest.StepIndex; s.Quest.Progress = a.Quest.Progress;
            }
            string part = name == "hud" || name == "hud-quest-long" || name == "hud-donate" || name == "hud-dpad" || name == "hud-collapsed" ? null : name.Substring(4);
            Action<WorldHud> clanAfter = null;
            if (part != null && (part == "clan" || part.StartsWith("clan-"))) (part, clanAfter) = ClanAt(hud, part);
            if (part != null && part.StartsWith("privilege"))
            {
                s.Privilege.Enabled = true;
                s.Privilege.Program = part == "privilege" ? MockPrivilege() : null;
                part = "privilege";
            }
            if (part == "world-empty") { s.Chat.Lines.Clear(); part = "world"; }
            if (part == "self-stats-fame") part = "self-stats";
            if (part == "titles-online") part = "titles";
            if (part == "donate-menu") part = "menu";
            bool donateTyped = part == "donate-typed";
            if (donateTyped || part == "donate-window")
            {
                s.Donate = new Games.Core.Donate.DonateInfo
                {
                    Bank = "MB Bank", Bin = "970422", AccountNumber = "0123456789", AccountName = "NGUYEN VAN A", Memo = "TNSQ tester_01",
                    Min = 10000, Step = 1000, Max = 1000000000, Presets = new long[] { 20000, 50000, 100000, 200000, 500000, 1000000 },
                    HasKim = true, KimPerThousand = 1, Bonus = new (long, int)[] { (200000, 10), (500000, 20) },
                    PromoPercent = donateTyped ? 15 : 0, PromoName = donateTyped ? "Tet 2027" : "",
                };
                part = "donate";
            }
            // docs/app/hud-windows.md#nút-tất-cả-của-cộng-nhiều: hộp Cộng nhiều sau khi bấm Tất cả.
            bool addMany = part == "self-stats-many";
            if (addMany) { s.Character.Potential = 25; part = "self-stats"; }
            // Phúc lợi như game thật đang chạy: chưa có nạp, tab Nạp đầu ẩn (docs/app/hud-windows.md#nút-nạp-ẩn).
            if (part == "welfare-notopup") { s.TopUp.Enabled = false; part = "welfare"; }
            if (part != null && (part.StartsWith("auto-mobs") || part == "auto-unlimited")) part = "auto";
            if (part == "auto-bottom-open") part = "auto-bottom";
            if (part != null && part.StartsWith("settings-pickup"))
            {
                // Mặc định của máy mới: bật nhặt, đủ mọi loại (máy mock có thể còn giá trị cũ từ cảnh khác). -epic: chỉ đồ nam Sử Thi;
                // -noitem: bỏ ô Đồ, phần lọc trang bị thu lại.
                bool pick = s.Auto.PickChest;
                int kinds = s.Auto.PickKinds, qualities = s.Auto.PickQualities, genders = s.Auto.PickGenders;
                bool epic = part == "settings-pickup-epic";
                s.Auto.PickChest = true;
                s.Auto.PickKinds = AutoFarmSpec.Window.PickKindsDefault & (part == "settings-pickup-noitem" ? ~AutoPickKinds.Bit(AutoPickKind.Item) : ~0);
                s.Auto.PickGenders = epic ? AutoPickGear.GenderBit(AutoPickGear.Male) : AutoFarmSpec.Window.PickGendersDefault;
                s.Auto.PickQualities = epic ? AutoPickGear.Bit(Quality.Epic) : AutoFarmSpec.Window.PickQualitiesDefault;
                AfterShot.Add(() => { s.Auto.PickChest = pick; s.Auto.PickKinds = kinds; s.Auto.PickQualities = qualities; s.Auto.PickGenders = genders; });
                part = "settings-pickup";
            }
            bool settingsIdle = part == "settings-idle";
            if (settingsIdle) part = "settings";
            if (part != null && part.StartsWith("worldmap-net"))
            {
                MockWorldMapNet(s, c, part);
                hud.ShowWorldMap();
                part = null;
            }
            string milestone = part != null && part.StartsWith("welfare-net-milestone") ? part : null;
            if (part != null && part.StartsWith("welfare-net")) part = MockWelfareNet(hud, part);
            if (part != null && part.StartsWith("welfare-spend")) part = MockSpend(hud, part);
            if (part != null && part.StartsWith("welfare-topup")) part = MockTopup(hud, part);
            if (part != null && part.StartsWith("welfare-referral")) part = MockReferral(hud, part);
            if (part != null && part.StartsWith("stash")) part = MockStash(hud, part);
            if (part != null && part.StartsWith("trials")) part = MockTrialsWindow(hud, part);
            if (part != null && part.StartsWith("pinlock")) part = MockPinLock(hud, part);
            if (part != null && part.StartsWith("security")) part = MockSecurity(hud, part);
            if (part != null && part.StartsWith("profile-")) part = MockProfile(hud, part);
            if (part != null && part.StartsWith("snow-")) part = MockSnow(hud, part);
            // docs/app/hud-windows.md#chạm-dòng-bxh: hud-ranking-tap-<dòng> chạm dòng đó (dòng 0 popup dưới, dòng 3 lật lên).
            int rankTap = -1;
            if (part != null && part.StartsWith("ranking-tap-") && int.TryParse(part.Substring("ranking-tap-".Length), out int tapRow))
            {
                rankTap = tapRow;
                part = "ranking";
            }
            string duel = part != null && part.StartsWith("duel-") ? part : null;
            if (duel != null) part = null;
            string lucky = part != null && part.StartsWith("events-") ? part : null;
            if (lucky != null) part = "events";
            string guideTopic = null;
            if (part != null && part.StartsWith("guide-") && part.LastIndexOf('-') > "guide".Length)
            {
                guideTopic = "Topic " + part.Substring(part.LastIndexOf('-') + 1);
                part = part.Substring(0, part.LastIndexOf('-'));
            }
            if (part == "logout")
            {
                // docs/app/hud-windows.md#hộp-hỏi-comgesqam: Menu › Đăng xuất.
                hud.AskLogout();
                AfterShot.Add(() => UnityEngine.Object.DestroyImmediate(hud._logoutDialog));
                part = null;
            }
            if (part != null && !hud.Open(part)) throw new ArgumentException("WorldHud.Open không biết " + part);
            if (donateTyped) FindDeep(hud.Windows.CurrentRoot, "Custom").GetComponent<UnityEngine.UI.InputField>().text = "150000";
            if (addMany)
            {
                hud.Windows.AddPoint(0);
                ClickDeep(hud.Windows.CurrentRoot, AttributeSpec.AddMany);
                ClickDeep(FindDeep(UiKit.Overlay(screen.Root), "Chat Dialog"), AttributeSpec.AddAll);
                AfterShot.Add(() => UnityEngine.Object.DestroyImmediate(FindDeep(UiKit.Overlay(screen.Root), "Chat Dialog")?.gameObject));
            }
            if (guideTopic != null) ClickDeep(FindDeep(screen.Root, "Topics"), guideTopic);
            // Tìm trong cửa sổ đang mở: gốc BXH của màn mock trước có thể chưa huỷ xong (Destroy cuối khung).
            if (rankTap >= 0) ClickDeep(FindDeep(hud.Windows.CurrentRoot, "Rows"), "Row " + rankTap);
            // docs/app/auto-power-saver.md#cài-đặt: cuộn xuống mục TREO MÁY.
            if (settingsIdle) FindDeep(screen.Root, "Settings").GetComponentInChildren<UnityEngine.UI.ScrollRect>().verticalNormalizedPosition = 0.08f;
            if (lucky != null) LuckyAt(hud, lucky);
            if (duel != null) DuelAt(hud, duel);
            // docs/app/hud-windows.md#quà-mốc-tháng: chạm rương 28 ngày (chưa nhận, hai món) hay 7 ngày (đã nhận).
            if (milestone != null) ClickDeep(hud.Windows.CurrentRoot, milestone.EndsWith("-claimed") ? "Mark Hit 7" : "Mark Hit 28");
            if (milestone != null && milestone.EndsWith("-item")) ClickDeep(hud.Windows.CurrentRoot, "Reward Hit 0");
            clanAfter?.Invoke(hud);
            if (_welfareToast != null)
            {
                UiKit.Toast(screen.Root, _welfareToast);
                _welfareToast = null;
            }
            if (name == "hud-chat")
            {
                Color clan = UiColor.Of(Palette.Chat.Clan);
                hud.AddChat("Sứ quân", "NguoiChoiB", "đi qua bạch hổ đi rồi thành chiến đi nào", clan);
                hud.AddChat("Sứ quân", "NguoiChoiB", "bach nham", clan);
                hud.AddChat("Sứ quân", "", "Sứ quân đứng hạng 2 Bạch Hổ hôm nay: Thanh thế +200, mỗi thành viên đã đánh nhận +3 quân công", clan);
            }
            return true;
        }

        public static readonly string[] HudExtraScreens =
        {
            "hud-world", "hud-chat-near", "hud-community", "hud-market", "hud-market-sell", "hud-market-selling", "hud-ranking",
            "hud-ranking-tap-0", "hud-ranking-tap-3", "hud-ranking-1", "hud-ranking-2", "hud-guide", "hud-guide-1", "hud-guide-2", "hud-guide-3", "hud-guide-3-1", "hud-guide-4", "hud-welfare-online",
            "hud-welfare-notopup", "hud-welfare-giftcode", "hud-welfare-firstcharge", "hud-world-empty", "hud-welfare-calendar", "hud-welfare-month",
            "hud-welfare-spend", "hud-welfare-spend-upcoming", "hud-welfare-spend-done", "hud-welfare-spend-off", "hud-welfare-spend-item",
            "hud-welfare-topup", "hud-welfare-topup-upcoming", "hud-welfare-topup-done", "hud-welfare-topup-off", "hud-welfare-topup-item",
            "hud-welfare-referral", "hud-welfare-referral-done", "hud-welfare-referral-late", "hud-welfare-referral-wait",
            "hud-welfare-online-end", "hud-welfare-giftcode-used", "hud-events-pick", "hud-events-result", "hud-events-x10",
            "hud-events-milestones", "hud-events-milestones-x10", "hud-events-milestones-next", "hud-events-milestones-many", "hud-events-milestones-gift",
            "hud-welfare-net", "hud-welfare-net-checked", "hud-welfare-net-calendar", "hud-welfare-net-online", "hud-welfare-net-loading",
            "hud-welfare-net-milestone", "hud-welfare-net-milestone-claimed", "hud-welfare-net-milestone-item",
            "hud-welfare-net-spin", "hud-welfare-net-spin-blink", "hud-welfare-net-spin-done",
            "hud-worldmap-net", "hud-worldmap-net-hb1", "hud-duel-invite", "hud-duel-incoming", "hud-duel-prize", "hud-duel-prize-help", "hud-duel-prize-incoming", "hud-duel-prize-incoming-kim", "hud-duel-incoming-noskill", "hud-duel-prize-incoming-noskill", "hud-duel-matches", "hud-duel-matches-empty",
            "hud-trials", "hud-trials-guide", "hud-trials-ready", "hud-trials-floor", "hud-trials-high", "hud-trials-next", "hud-trials-hand", "hud-trials-king", "hud-trials-floor-1", "hud-trials-floor-7", "hud-trials-floor-8", "hud-trials-floor-9", "hud-trials-floor-10", "hud-trials-floor-11", "hud-trials-onward", "hud-trials-cards", "hud-trials-cards2", "hud-trials-spin", "hud-trials-spin-hit", "hud-trials-spin-miss", "hud-trials-drop", "hud-trials-camp", "hud-trials-lost", "hud-trials-won", "hud-trials-claimed", "hud-trials-fallen",
            "hud-stash", "hud-stash-withdraw", "hud-stash-quantity", "hud-stash-empty",
            "hud-pinlock-bag", "hud-pinlock-bag-open", "hud-pinlock-bag-kept", "hud-pinlock-bag-unset", "hud-pinlock-stash", "hud-pinlock-market",
            "hud-pinlock", "hud-pinlock-wrong", "hud-pinlock-blocked", "hud-pinlock-set", "hud-pinlock-open", "hud-pinlock-auto", "hud-pinlock-auto-off", "hud-pinlock-mail",
            "hud-security-menu", "hud-security", "hud-security-verified", "hud-security-off", "hud-security-wrong", "hud-security-saved", "hud-security-code",
            "hud-profile-menu", "hud-profile-rename", "hud-profile-rename-xu", "hud-profile-rename-confirm", "hud-profile-rename-wait", "hud-profile-rename-off",
            "hud-profile-look",
            "hud-snow-craft", "hud-snow-craft-quantity", "hud-snow-craft-cleanup", "hud-snow-boxes", "hud-snow-boxes-blue", "hud-snow-build", "hud-snow-ranking",
        };

        /// <summary>
        /// Bản đồ thế giới Online (docs/app/map-travel.md): gói WorldMap như server trả (test Rust
        /// <c>world_map_locks_match_every_captured_m99_packet</c>) cho phamnguyen cấp 2, nhiệm vụ 2 (ảnh MT1
        /// captures/mt1-2026-12-03/w1.png: mọi vùng khoá trừ Thanh Khê) hay hoangbt cấp 146, nhiệm vụ 59 (HB1: M3, M16, M17 khoá).
        /// Đứng ở Thanh Khê như ảnh.
        /// </summary>
        static void MockWorldMapNet(HudState s, CharacterRecord c, string part)
        {
            int[] levels = { 0, 10, 130, 20, 40, 110, 100, 50, 120, 30, 70, 80, 60, 90, 30, 0, 0, 30, 30, 30, 30, 30, 30, 30, 20 };
            bool hb1 = part == "worldmap-net-hb1";
            var locked = hb1 ? new HashSet<int> { 3, 16, 17 } : null;
            c.level = hb1 ? 146 : 2;
            var info = new WorldMapInfo { Open = true, Current = 0 };
            for (int i = 0; i < levels.Length; i++)
                info.Rows.Add(new WorldMapRow(levels[i], locked != null ? locked.Contains(i + 1) : i > 0));
            WorldGate.ApplyWorldMap(s, info, 1);
        }

        /// <summary>
        /// Lịch sử Bạch Hổ mẫu (khác game gốc, chủ game chọn 08/12): trang 1/3 các phiên 21:00 mỗi tối, mới nhất trước, và bảng của
        /// phiên đầu. Đổ qua HudBachHo như gói server để chữ, giờ đúng như khi chạy thật.
        /// </summary>
        static void MockBachHoHistory(BachHoHistoryState h)
        {
            var page = new BossHistoryPage { Spawn = 6, Page = 1, Pages = 3, Total = 47 };
            string[] killers = { "NguoiChoiG", "", "NguoiChoiA", "NguoiChoiB", "", "NguoiChoiC", "NguoiChoiD", "NguoiChoiA", "NguoiChoiE", "" };
            ulong day = 86_400_000, start = 1_795_960_800_000; // 29/11/2026 21:00 giờ Việt Nam
            for (int i = 0; i < killers.Length; i++)
            {
                ulong started = start - day * (ulong)i;
                bool killed = killers[i].Length > 0;
                page.Sessions.Add(new BossHistoryEntry
                {
                    Id = (ulong)(47 - i), Started = started, Ended = started + (killed ? 720_000ul : 1_800_000ul),
                    Outcome = killed ? BossState.Killed : BossState.Escaped, KillerName = killers[i], KillerTier = killed ? 3 : 0,
                    Participants = (uint)(26 + (i * 7) % 19),
                });
            }
            HudBachHo.ApplyHistory(h, page);
            var board = new BossBoard
            {
                Spawn = 6, State = BossState.Killed, Session = 47, Started = start, Hp = 0, MaxHp = 5_400_000, KillerId = 1007, KillerName = "NguoiChoiG",
                KillerTier = 3, KillerDamage = 199_821, MyTier = 3, MyRank = 18, MyDamage = 178_747, MyReached = true,
            };
            int[][] ranges = { new[] { 30, 50 }, new[] { 51, 100 }, new[] { 101, 150 }, new[] { 151, 0 } };
            for (int t = 0; t < ranges.Length; t++)
                board.Tiers.Add(new BossTier { Tier = t + 1, MinLevel = ranges[t][0], MaxLevel = ranges[t][1], Threshold = 3_000ul * (ulong)(t + 1) * 2, Count = 26 });
            foreach ((string, int, ulong) r in new[] { ("NguoiChoiA", 145, 1572602ul), ("NguoiChoiB", 124, 1021406ul), ("NguoiChoiC", 120, 847303ul),
                ("NguoiChoiD", 131, 715932ul), ("NguoiChoiE", 133, 680202ul), ("NguoiChoiF", 114, 570695ul) })
                board.Tiers[2].Rows.Add(new BossBoardRow { Rank = (uint)board.Tiers[2].Rows.Count + 1, Name = r.Item1, Level = r.Item2, Damage = r.Item3 });
            HudBachHo.ApplySession(h, new BossPastSession { Id = 47, Ended = start + 720_000, Board = board });
        }

        static void FillHudLists(HudState s)
        {
            WelfareState.Reward R(int id, int icon, string name, int qty, bool locked = true) =>
                new WelfareState.Reward { ItemId = id, Icon = icon, Name = name, Quantity = qty, Locked = locked };
            WelfareState.Milestone M(long id, int need, int state, params WelfareState.Reward[] rw)
            {
                var m = new WelfareState.Milestone { Id = id, Need = need, State = state };
                m.Rewards.AddRange(rw);
                return m;
            }
            s.Ranking.Lists.Clear();
            var top = new RankingState.RankList { MyRank = 27, MyValue = 121, MyReachedAt = 1795440780000 };
            for (int i = 0; i < 30; i++)
                top.Rows.Add(new RankingState.RankRow
                {
                    Rank = i + 1,
                    Id = 1000 + i,
                    Name = "NguoiChoi" + (char)('A' + i % 26) + (i >= 26 ? "2" : ""),
                    Value = 150 - i / 3,
                    ReachedAt = 1795440780000 - 3600000L * i
                });
            s.Ranking.Lists.Add(top);
            var clans = new RankingState.RankList();
            foreach ((string, int) c in new[] { ("SuQuanA", 11), ("SuQuanB", 9), ("SuQuanC", 8), ("SuQuanD", 5) })
                clans.Rows.Add(new RankingState.RankRow { Rank = clans.Rows.Count + 1, Name = c.Item1, Value = c.Item2 });
            s.Ranking.Lists.Add(clans);
            // Tab 12 châu như server gửi (handlers/clan.rs siege_ranking): châu có chủ một dòng "Châu: Sứ quân", giá trị là cấp map.
            var chau = new RankingState.RankList { MyRank = 2, MyValue = 70, MyReachedAt = 1795440780000 };
            foreach ((string n, string clan, int level, long id) in new[] { ("Bạch Nham", "SuQuanB", 50, 1002L), ("Tiên Cốc", "SuQuanA", 70, 1001L),
                         ("Cổ Phong", "SuQuanC", 130, 1003L) })
                chau.Rows.Add(new RankingState.RankRow
                {
                    Rank = chau.Rows.Count + 1, Id = id, Name = n + ": " + clan, Value = level, ReachedAt = 1795440780000 - 86_400_000L * chau.Rows.Count,
                });
            s.Ranking.Lists.Add(chau);
            s.Ranking.TabIndex = 0;
            s.Chat.Lines.Clear();
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatWorld, Name = "NguoiChoiA", Text = "ai đi Bạch Hổ không" });
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatSystem, Text = "Bạch Hổ sẽ xuất hiện lúc 21:00" });
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatNear, Name = "NguoiChoiB", Text = "chào cả nhà" });
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatClan, Name = "NguoiChoiC", Text = "tối nay tranh châu nhé" });
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatWorld, Name = "NguoiChoiD", Text = "bán đá cấp 9 giá tốt, ai cần nhắn riêng" });
            s.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatPrivate, Name = "NguoiChoiE", Text = "cảm ơn nhé" });
            s.Market.Categories.Clear();
            foreach ((string, int) c in new[] { ("Vũ Khí", 169), ("Nón Nam", 102), ("Nón Nữ", 9), ("Giáp Nam", 50), ("Giáp Nữ", 9), ("Nhẫn", 77),
                ("Vật Phẩm Khác", 139), ("Đá Quý", 16), ("Vật Dụng", 23) })
                s.Market.Categories.Add(new MarketState.MarketCategory { Id = s.Market.Categories.Count, Name = c.Item1, Count = c.Item2 });
            s.Market.CategoryIndex = 0; s.Market.Page = 1; s.Market.Pages = 3;
            s.Market.Items.Clear();
            foreach ((int, int, string, int, string) it in new[] { (419, 175, "Đá cấp 9", 200000, "23h:51m:25s"), (417, 173, "Đá cấp 7", 20000, "23h:51m:5s"),
                (416, 172, "Đá cấp 6", 300000, "23h:13m:58s"), (415, 171, "Đá cấp 5", 15000, "20h:57m:14s"),
                (36, 36, "Bùa bảo vệ trung cấp", 55000, "18h:41m:17s"), (7, 7, "Tăng Kinh Nghiệm", 10000, "17h:46m:36s") })
                s.Market.Items.Add(new MarketState.MarketItem { ItemId = it.Item1, Icon = it.Item2, Name = it.Item3, Seller = "NguoiChoiA", Price = it.Item4, TimeLeft = it.Item5 });
            s.Market.Selling.Clear();
            s.Welfare.OnlineMinutes = 1;
            s.Welfare.LevelUpMilestones.Clear();
            s.Welfare.LevelUpMilestones.Add(M(303, 10, 2, R(40, 189, "Xu", 25000)));
            s.Welfare.LevelUpMilestones.Add(M(304, 21, 2, R(7, 7, "Tăng Kinh Nghiệm", 1)));
            s.Welfare.LevelUpMilestones.Add(M(305, 30, 2, R(0, 0, "Hoàn Linh Dược", 10), R(1, 1, "Kim Đan Dược", 10)));
            s.Welfare.LevelUpMilestones.Add(M(306, 40, 2, R(7, 7, "Tăng Kinh Nghiệm", 1)));
            s.Welfare.LevelUpMilestones.Add(M(307, 51, 2, R(617, 243, "Chuyển hoá trang bị trung cấp", 1)));
            s.Welfare.LevelUpMilestones.Add(M(308, 75, 2, R(419, 175, "Đá cấp 9", 3)));
            s.Welfare.LevelUpMilestones.Add(M(309, 101, 2, R(36, 36, "Bùa bảo vệ trung cấp", 1)));
            s.Welfare.OnlineMilestones.Clear();
            s.Welfare.OnlineMilestones.Add(M(47, 30, 0, R(40, 189, "Xu", 5000, false)));
            s.Welfare.OnlineMilestones.Add(M(48, 60, 0, R(415, 171, "Đá cấp 5", 1)));
            s.Welfare.OnlineMilestones.Add(M(49, 120, 0, R(40, 189, "Xu", 10000, false)));
            s.Welfare.OnlineMilestones.Add(M(50, 180, 0, R(416, 172, "Đá cấp 6", 1)));
            s.Welfare.GiftCodes.Clear();
            s.Welfare.GiftCodes.Add(new WelfareState.GiftCode { Code = "MAQUAMAU1", Note = "Giftcode mẫu", Used = true });
            s.Welfare.CheckinDay = 30; s.Welfare.CheckedIn = false; s.Welfare.Spin.Reset();
            s.Welfare.CheckinYear = 2026; s.Welfare.CheckinMonth = 11; s.Welfare.CheckinDaysInMonth = 30; s.Welfare.CheckinMask = 0;
            for (int d = 21; d <= 29; d++) s.Welfare.CheckinMask |= 1 << (d - 1);
            s.Welfare.CheckinRewards.Clear();
            foreach ((int, int, string, int) r in new[] { (40, 189, "Xu", 1500), (40, 189, "Xu", 3000), (0, 0, "Hoàn Linh Dược", 5), (1, 1, "Kim Đan Dược", 5),
                (2, 2, "Búa Sửa Chữa", 5), (415, 171, "Đá cấp 5", 2), (416, 172, "Đá cấp 6", 1), (417, 173, "Đá cấp 7", 1), (39, 188, "Vé may mắn", 1),
                (7, 7, "Tăng Kinh Nghiệm", 1) })
                s.Welfare.CheckinRewards.Add(R(r.Item1, r.Item2, r.Item3, r.Item4));
            s.Welfare.FirstChargeMilestones.Clear();
            s.Welfare.FirstChargeMilestones.Add(M(1, 20000, 0, R(40, 189, "Xu", 50000), R(415, 171, "Đá cấp 5", 2)));
            s.Welfare.FirstChargeMilestones.Add(M(2, 50000, 0, R(40, 189, "Xu", 150000), R(417, 173, "Đá cấp 7", 3)));
            s.Welfare.FirstChargeMilestones.Add(M(3, 100000, 0, R(40, 189, "Xu", 250000), R(417, 173, "Đá cấp 7", 3), R(7, 7, "Tăng Kinh Nghiệm", 1)));
        }
        /// <summary>Kết quả server vẽ lên mock (toast) sau khi cửa sổ đã mở.</summary>
        static string _welfareToast;

        /// <summary>Phúc lợi chế độ Online: bảng giả lập như WelfareInfo của server (data/world.toml [welfare], mã vật phẩm của server, 30/11/2026, cấp 121,
        /// 95 phút online) đổ qua <see cref="WelfareView"/>, nút gửi vào một handler giả. Trả tên cửa sổ cho WorldHud.Open.</summary>
        static string MockWelfareNet(WorldHud hud, string part)
        {
            HudState s = hud.State;
            hud.WelfareHandler = new MockWelfareHandler();
            bool checkedIn = part == "welfare-net-checked" || part == "welfare-net-calendar" || part == "welfare-net-spin-done";
            WelfareInfo info = part == "welfare-net-loading" ? null : MockWelfareInfo(checkedIn);
            s.Welfare.Spin.Reset(); // HUD dùng chung giữa các màn mock
            WelfareView.Apply(s, info, checkedIn ? WelfareMessages.DotOnline : WelfareMessages.DotOnline | WelfareMessages.DotCheckIn);
            _welfareToast = null;
            if (part == "welfare-net-checked") _welfareToast = "Điểm danh ngày 30: nhận 1 Đá cấp 6";
            // Hiệu ứng xoay ô quà (docs/app/hud-windows.md#điểm-danh-xoay-ô-quà): WelfareResult được, quà ngày 6 (Đá cấp 6). Đồng hồ mock
            // đóng băng nên ảnh đứng đúng mốc: giữa vòng hai (ms 900), lúc ô đích sáng khi nhấp nháy (tổng + 130), xong (lời báo).
            const string spinText = "Điểm danh ngày 30: nhận 1 Đá cấp 6";
            if (part.StartsWith("welfare-net-spin"))
            {
                s.Welfare.Spin.Start(6, s.Welfare.CheckinRewards.Count, spinText);
                if (part == "welfare-net-spin") s.Welfare.Spin.Seek(900);
                if (part == "welfare-net-spin-blink") s.Welfare.Spin.Seek(s.Welfare.Spin.Total + 130);
                if (part == "welfare-net-spin-done") _welfareToast = s.Welfare.Spin.Advance(10f);
            }
            if (part.StartsWith("welfare-net-milestone")) return "welfare-month";
            return part == "welfare-net-online" ? "welfare-online" : part == "welfare-net-calendar" ? "welfare-calendar" : "welfare";
        }

        static WelfareInfo MockWelfareInfo(bool checkedIn)
        {
            WelfareGift G(ulong xu, params (uint id, string name, int qty)[] items)
            {
                var g = new WelfareGift { Xu = xu };
                foreach ((uint id, string name, int qty) in items) g.Items.Add(new WelfareGiftItem(id, name, qty));
                return g;
            }
            WelfareRow Row(uint id, uint need, int status, WelfareGift g) => new WelfareRow { Id = id, Need = need, Status = status, Gift = g };
            uint days = 0;
            for (int d = 21; d <= (checkedIn ? 30 : 29); d++) days |= 1u << (d - 1);
            var info = new WelfareInfo { Month = "2026-11", CheckedToday = checkedIn, Day = 30, MonthDays = 30, Days = days, ResetAt = 1796058000000 };
            info.Gifts.AddRange(new[]
            {
                G(1500), G(3000), G(0, (0, "Hoàn Linh Dược", 5)), G(0, (10001, "Kim Đan Dược", 5)), G(0, (10002, "Búa Sửa Chữa", 5)), G(0, (415, "Đá cấp 5", 2)),
                G(0, (416, "Đá cấp 6", 1)), G(0, (417, "Đá cấp 7", 1)), G(0, (39, "Vé may mắn", 1)), G(0, (7, "Tăng Kinh Nghiệm", 1)),
            });
            var month = new WelfarePart { Part = WelfareMessages.Month, Name = "Điểm danh tháng", Period = "2026-11", Progress = checkedIn ? 10u : 9u };
            month.Rows.Add(Row(299, 7, 2, G(0, (39, "Vé may mắn", 1))));
            month.Rows.Add(Row(300, 14, 0, G(0, (417, "Đá cấp 7", 1))));
            month.Rows.Add(Row(301, 21, 0, G(0, (35, "Bùa bảo vệ sơ cấp", 1))));
            month.Rows.Add(Row(302, 28, 0, G(0, (7, "Tăng Kinh Nghiệm", 1), (39, "Vé may mắn", 1))));
            var level = new WelfarePart { Part = WelfareMessages.Level, Name = "Quà thăng cấp", Period = "-", Progress = 121 };
            level.Rows.Add(Row(303, 10, 2, G(25000)));
            level.Rows.Add(Row(304, 21, 2, G(0, (7, "Tăng Kinh Nghiệm", 1))));
            level.Rows.Add(Row(305, 30, 2, G(0, (0, "Hoàn Linh Dược", 10), (10001, "Kim Đan Dược", 10))));
            level.Rows.Add(Row(306, 40, 2, G(0, (7, "Tăng Kinh Nghiệm", 1))));
            level.Rows.Add(Row(307, 51, 2, G(0, (617, "Chuyển hoá trang bị trung cấp", 1))));
            level.Rows.Add(Row(308, 75, 1, G(0, (419, "Đá cấp 9", 3))));
            level.Rows.Add(Row(309, 101, 1, G(0, (36, "Bùa bảo vệ trung cấp", 1))));
            var online = new WelfarePart { Part = WelfareMessages.Online, Name = "Online mỗi ngày", Period = "2026-11-30", Progress = 95 };
            online.Rows.Add(Row(47, 30, 2, G(5000)));
            online.Rows.Add(Row(48, 60, 1, G(0, (415, "Đá cấp 5", 1))));
            online.Rows.Add(Row(49, 120, 0, G(10000)));
            online.Rows.Add(Row(50, 180, 0, G(0, (416, "Đá cấp 6", 1))));
            info.Parts.AddRange(new[] { month, level, online });
            return info;
        }

        sealed class MockWelfareHandler : IWelfareHandler
        {
            public void Opened() { }
            public string CheckIn() => "";
            public string Claim(int part, uint id) => "";
        }

        static PrivilegeState.PrivilegeProgram MockPrivilege()
        {
            WelfareState.Reward R(int id, int icon, string name, int qty) => new WelfareState.Reward { ItemId = id, Icon = icon, Name = name, Quantity = qty };
            var p = new PrivilegeState.PrivilegeProgram { Open = true, ProgressLoaded = true, Name = "Nạp tích lũy tháng 12", EndsAt = 1798736399000, Progress = 350 };
            (int need, int state, WelfareState.Reward[] rewards)[] rows =
            {
                (100, 2, new[] { R(40, 189, "Xu", 50000), R(415, 171, "Đá cấp 5", 2) }),
                (300, 1, new[] { R(40, 189, "Xu", 150000), R(417, 173, "Đá cấp 7", 3) }),
                (500, 0, new[] { R(40, 189, "Xu", 250000), R(417, 173, "Đá cấp 7", 3), R(7, 7, "Tăng Kinh Nghiệm", 1) }),
                (1000, 0, new[] { R(419, 175, "Đá cấp 9", 2), R(39, 188, "Vé may mắn", 5) }),
                (2000, 0, new[] { R(419, 175, "Đá cấp 9", 5), R(7, 7, "Tăng Kinh Nghiệm", 2), R(39, 188, "Vé may mắn", 10) }),
                (5000, 0, new[] { R(40, 189, "Xu", 2000000), R(419, 175, "Đá cấp 9", 10) }),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var m = new WelfareState.Milestone { Id = 400 + i, Need = rows[i].need, State = rows[i].state };
                m.Rewards.AddRange(rows[i].rewards);
                p.Milestones.Add(m);
            }
            return p;
        }
    }
}
