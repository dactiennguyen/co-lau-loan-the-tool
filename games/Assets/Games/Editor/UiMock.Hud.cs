using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Specs;
using Games.Dev;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] HudScreens =
        {
            "hud", "hud-dpad", "hud-collapsed", "hud-chat", "hud-menu", "hud-self", "hud-self-stats", "hud-self-skills", "hud-mail",
            "hud-settings", "hud-worldmap", "hud-zone", "hud-events", "hud-welfare", "hud-baodien", "hud-bachho", "hud-todo",
            "hud-nap", "hud-auto", "hud-auto-bottom", "hud-titles", "hud-quests", "hud-quests-side", "hud-friends", "hud-clan",
            "hud-clan-member", "hud-clan-activity", "hud-clan-members", "hud-clan-log",
        };

        static async Task<bool> HudAt(GameApp app, LocalAuthService auth, string name)
        {
            await WorldAt(app, auth, "M24+gender=1");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            CharacterRecord c = app.Character;
            c.name = "NhanVat";
            c.level = 121;
            c.element = 2;
            HudState s = hud.State;
            s.hp = 1003; s.maxHp = 1003; s.expPercent = 56.5f; s.zone = 0; s.mailDot = true; s.welfareDot = true;
            s.questTitle = "Chúa Tể Nguyệt Đàm"; s.questGoal = "Tiêu diệt Mầm Yêu (0/10)";
            s.id = 100005016; s.xu = 5943; s.xuLock = 9392274; s.luong = 0; s.stamina = 9842; s.maxStamina = 10000;
            s.potential = 0; s.attributes = new[] { 10, 20, 490, 130 }; s.bagOpen = 42; s.ping = 28; s.skillPoints = 0;
            s.stats.Clear();
            foreach (var kv in new[] { ("Cường Lực", "10"), ("Thân Pháp", "615"), ("Tấn Công", "655"), ("Chính Xác", "1845"), ("Sinh Lực", "1003"),
                ("Nội Lực", "61"), ("Thể Lực", "130"), ("P.Thủ", "444"), ("Né Tránh", "922"), ("Chí Mạng", "43%") })
                s.stats.Add(new KeyValuePair<string, string>(kv.Item1, kv.Item2));
            s.zonePopulation = new[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            s.mails.Clear();
            s.mails.Add(new HudState.Mail { title = "Quà tham gia Bạch Hổ", time = "1 giờ trước", claimed = true });
            s.mails.Add(new HudState.Mail { title = "Tranh hùng 12 châu", time = "1 giờ trước", gift = true });
            s.mails.Add(new HudState.Mail { title = "Thưởng Tiểu phi", time = "Hôm qua", claimed = true, read = true });
            s.luckyFlips = 1; s.checkinDay = 29; s.checkedIn = true;
            s.bossStatus = "Boss đã bị tiêu diệt"; s.bossSession = "Phiên 29/11/2026 21:00"; s.bossKiller = "Kết liễu: NguoiChoiG (Bậc 3)  199.821";
            s.bossTier = 2; s.bossTierInfo[2] = "Cấp 101 - 150   Ngưỡng 30.000   26 người";
            s.bossTiers[2].Clear();
            foreach (var r in new[] { ("NguoiChoiA", 145, 1572602L), ("NguoiChoiB", 124, 1021406L), ("NguoiChoiC", 120, 847303L), ("NguoiChoiD", 131, 715932L),
                ("NguoiChoiE", 133, 680202L), ("NguoiChoiF", 114, 570695L) })
                s.bossTiers[2].Add(new HudState.BossRow { name = r.Item1, level = r.Item2, damage = r.Item3 });
            s.bossMine = "Bạn: Bậc 3, hạng 18"; s.bossMineValue = "178.747";
            FillHudLists(s);
            hud.CloseAll();
            hud.SetQuickRowOpen(name != "hud-collapsed", true);
            typeof(WorldHud).GetMethod("SetControlMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(hud, new object[] { name == "hud-dpad" });
            hud.Refresh();
            if (name == "hud-titles" || name == "hud-quests" || name == "hud-quests-side")
            {
                var a = new HudState();
                s.titles = a.titles; s.titleWorn = a.titleWorn;
                s.questId = a.questId; s.questName = a.questName; s.questDescription = a.questDescription;
                s.questSteps = a.questSteps; s.questStep = a.questStep; s.questProgress = a.questProgress;
            }
            string part = name == "hud" || name == "hud-dpad" || name == "hud-collapsed" ? null : name.Substring(4);
            if (part != null && part.StartsWith("clan-")) MockClan.Fill(s);
            if (part == "clan-member") part = "clan";
            if (part == "world-empty") { s.chatLines.Clear(); part = "world"; }
            if (part != null && !hud.Open(part)) throw new ArgumentException("WorldHud.Open không biết " + part);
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
            "hud-ranking-1", "hud-ranking-2", "hud-guide", "hud-guide-1", "hud-guide-4", "hud-welfare-online", "hud-welfare-thanks",
            "hud-welfare-groupbuy", "hud-welfare-giftcode", "hud-welfare-firstcharge", "hud-world-empty", "hud-welfare-calendar",
            "hud-welfare-online-end",
        };

        static void FillHudLists(HudState s)
        {
            HudState.Reward R(int id, int icon, string name, int qty, bool locked = true) =>
                new HudState.Reward { itemId = id, icon = icon, name = name, quantity = qty, locked = locked };
            HudState.Milestone M(long id, int need, int state, params HudState.Reward[] rw)
            {
                var m = new HudState.Milestone { id = id, need = need, state = state };
                m.rewards.AddRange(rw);
                return m;
            }
            s.rankLists.Clear();
            var top = new HudState.RankList { myRank = 27, myValue = 121, myReachedAt = 1795440780000 };
            for (int i = 0; i < 30; i++)
                top.rows.Add(new HudState.RankRow { rank = i + 1, id = 1000 + i, name = "NguoiChoi" + (char)('A' + i % 26) + (i >= 26 ? "2" : ""),
                    value = 150 - i / 3, reachedAt = 1795440780000 - 3600000L * i });
            s.rankLists.Add(top);
            var clans = new HudState.RankList();
            foreach (var c in new[] { ("SuQuanA", 11), ("SuQuanB", 9), ("SuQuanC", 8), ("SuQuanD", 5) })
                clans.rows.Add(new HudState.RankRow { rank = clans.rows.Count + 1, name = c.Item1, value = c.Item2 });
            s.rankLists.Add(clans);
            var chau = new HudState.RankList();
            foreach (string n in new[] { "Hồng Giang", "Vân Sơn", "Thanh Khê", "Lạc Cốc", "Luyện Ngục", "Bạch Nham" })
                chau.rows.Add(new HudState.RankRow { rank = chau.rows.Count + 1, name = n + ": chưa có chủ" });
            s.rankLists.Add(chau);
            s.rankTab = 0;
            s.chatLines.Clear();
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatWorld, name = "NguoiChoiA", text = "ai đi Bạch Hổ không" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatSystem, text = "Bạch Hổ sẽ xuất hiện lúc 21:00" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatNear, name = "NguoiChoiB", text = "chào cả nhà" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatClan, name = "NguoiChoiC", text = "tối nay tranh châu nhé" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatWorld, name = "NguoiChoiD", text = "bán đá cấp 9 giá tốt, ai cần nhắn riêng" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatPrivate, name = "NguoiChoiE", text = "cảm ơn nhé" });
            s.marketCategories.Clear();
            foreach (var c in new[] { ("Vũ Khí", 169), ("Nón Nam", 102), ("Nón Nữ", 9), ("Giáp Nam", 50), ("Giáp Nữ", 9), ("Nhẫn", 77),
                ("Vật Phẩm Khác", 139), ("Đá Quý", 16), ("Vật Dụng", 23) })
                s.marketCategories.Add(new HudState.MarketCategory { id = s.marketCategories.Count, name = c.Item1, count = c.Item2 });
            s.marketCategory = 0; s.marketPage = 1; s.marketPages = 3;
            s.marketItems.Clear();
            foreach (var it in new[] { (419, 175, "Đá cấp 9", 200000, "23h:51m:25s"), (417, 173, "Đá cấp 7", 20000, "23h:51m:5s"),
                (416, 172, "Đá cấp 6", 300000, "23h:13m:58s"), (415, 171, "Đá cấp 5", 15000, "20h:57m:14s"),
                (36, 36, "Bùa bảo vệ trung cấp", 55000, "18h:41m:17s"), (7, 7, "Tăng Kinh Nghiệm", 10000, "17h:46m:36s") })
                s.marketItems.Add(new HudState.MarketItem { itemId = it.Item1, icon = it.Item2, name = it.Item3, seller = "NguoiChoiA", price = it.Item4, timeLeft = it.Item5 });
            s.marketSelling.Clear();
            s.onlineMinutes = 1;
            s.levelUpMilestones.Clear();
            s.levelUpMilestones.Add(M(303, 10, 2, R(41, 190, "Xu khóa", 25000)));
            s.levelUpMilestones.Add(M(304, 21, 2, R(7, 7, "Tăng Kinh Nghiệm", 1)));
            s.levelUpMilestones.Add(M(305, 30, 2, R(0, 0, "Hoàn Linh Dược", 10), R(1, 1, "Kim Đan Dược", 10)));
            s.levelUpMilestones.Add(M(306, 40, 2, R(7, 7, "Tăng Kinh Nghiệm", 1)));
            s.levelUpMilestones.Add(M(307, 51, 2, R(617, 243, "Chuyển hoá trang bị trung cấp", 1)));
            s.levelUpMilestones.Add(M(308, 75, 2, R(419, 175, "Đá cấp 9", 3)));
            s.levelUpMilestones.Add(M(309, 101, 2, R(36, 36, "Bùa bảo vệ trung cấp", 1)));
            s.onlineMilestones.Clear();
            s.onlineMilestones.Add(M(47, 30, 0, R(41, 190, "Xu khóa", 5000, false)));
            s.onlineMilestones.Add(M(48, 60, 0, R(415, 171, "Đá cấp 5", 1)));
            s.onlineMilestones.Add(M(49, 120, 0, R(41, 190, "Xu khóa", 10000, false)));
            s.onlineMilestones.Add(M(50, 180, 0, R(416, 172, "Đá cấp 6", 1)));
            s.rechargeTotal = 0; s.spendTotal = 0;
            s.rechargeMilestones.Clear();
            s.spendMilestones.Clear();
            int[] needs = { 40, 120, 400, 2000, 4000, 10000, 20000 }, xu = { 3000, 10000, 35000, 180000, 400000, 750000, 1500000 };
            string[] notes = { "", "", "+10% EXP\n+5% Xu khóa", "+20% EXP\n+10% Xu khóa", "+30% EXP\n+15% Xu khóa", "+35% EXP\n+17% Xu khóa", "+40% EXP\n+20% Xu khóa" };
            for (int i = 0; i < needs.Length; i++)
            {
                HudState.Milestone m = M(100 + i, needs[i], 0, R(41, 190, "Xu khóa", xu[i]));
                m.note = notes[i];
                s.rechargeMilestones.Add(m);
                s.spendMilestones.Add(M(200 + i, needs[i], 0, R(41, 190, "Xu khóa", xu[i] / 2)));
            }
            s.groupBuyers = 526; s.groupBuyUntil = "04-12-2026";
            s.groupPacks.Clear();
            foreach (string name in new[] { "Tân thủ", "Cường hoá" })
            {
                var pack = new HudState.GroupPack { name = name, price = 50 };
                pack.rewards.Add(R(39, 188, "Vé may mắn", 10));
                pack.rewards.Add(R(41, 190, "Xu khóa", 500000));
                pack.milestones.Add(M(10, 20, 0, R(7, 7, "Tăng Kinh Nghiệm", 1)));
                pack.milestones.Add(M(11, 50, 0, R(41, 190, "Xu khóa", 50000)));
                pack.milestones.Add(M(12, 100, 0, R(417, 173, "Đá cấp 7", 2)));
                pack.milestones.Add(M(13, 200, 0, R(41, 190, "Xu khóa", 150000)));
                pack.milestones.Add(M(14, 500, 0, R(416, 172, "Đá cấp 6", 2)));
                pack.milestones.Add(M(15, 700, 0, R(419, 175, "Đá cấp 9", 1)));
                s.groupPacks.Add(pack);
            }
            s.giftCodes.Clear();
            s.giftCodes.Add(new HudState.GiftCode { code = "MAQUAMAU1", note = "Giftcode mẫu", used = true });
            s.checkinDay = 30; s.checkedIn = false; s.checkinRewardIndex = -1;
            s.checkinYear = 2026; s.checkinMonth = 11; s.checkinDaysInMonth = 30; s.checkinMask = 0;
            for (int d = 21; d <= 29; d++) s.checkinMask |= 1 << (d - 1);
            s.checkinRewards.Clear();
            foreach (var r in new[] { (41, 190, "Xu khóa", 1500), (41, 190, "Xu khóa", 3000), (0, 0, "Hoàn Linh Dược", 5), (1, 1, "Kim Đan Dược", 5),
                (2, 2, "Búa Sửa Chữa", 5), (415, 171, "Đá cấp 5", 2), (416, 172, "Đá cấp 6", 1), (417, 173, "Đá cấp 7", 1), (39, 188, "Vé may mắn", 1),
                (7, 7, "Tăng Kinh Nghiệm", 1) })
                s.checkinRewards.Add(R(r.Item1, r.Item2, r.Item3, r.Item4));
            s.firstChargeMilestones.Clear();
            s.firstChargeMilestones.Add(M(1, 20000, 0, R(41, 190, "Xu khóa", 50000), R(415, 171, "Đá cấp 5", 2)));
            s.firstChargeMilestones.Add(M(2, 50000, 0, R(41, 190, "Xu khóa", 150000), R(417, 173, "Đá cấp 7", 3)));
            s.firstChargeMilestones.Add(M(3, 100000, 0, R(41, 190, "Xu khóa", 250000), R(417, 173, "Đá cấp 7", 3), R(7, 7, "Tăng Kinh Nghiệm", 1)));
        }
    }
}
