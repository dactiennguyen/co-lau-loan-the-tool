using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class TopUpPack
        {
            public string productId = "", title = "", price = "";
            public int luong, bonus, sort;
            public bool hot, bought;
        }

        public bool topUpOpen = true;
        public List<TopUpPack> topUpPacks = new List<TopUpPack>
        {
            new TopUpPack { productId = "luong_1", title = "Gói 1", luong = 16, price = "20.000 đ", sort = 1 },
            new TopUpPack { productId = "luong_2", title = "Gói 2", luong = 40, price = "50.000 đ", sort = 2 },
            new TopUpPack { productId = "luong_3", title = "Gói 3", luong = 80, price = "100.000 đ", sort = 3 },
            new TopUpPack { productId = "luong_4", title = "Gói 4", luong = 160, price = "200.000 đ", sort = 4 },
            new TopUpPack { productId = "luong_5", title = "Gói 5", luong = 240, price = "300.000 đ", sort = 5 },
            new TopUpPack { productId = "luong_6", title = "Gói 6", luong = 412, price = "500.000 đ", sort = 6 },
        };
        public int topUpPending;
        public long topUpDebt;

        public int[] zoneStatus = new int[0];

        public sealed class AutoMob
        {
            public string name = "";
            public int level;
            public bool selected;
        }

        public List<AutoMob> autoMobs = new List<AutoMob>();
        public int autoSeconds;
        public List<int> autoSkillIds = new List<int> { 2000, 2001, 2002, 2003, 2004, 2006, 2007 };
        public int autoFreeUsed = -1, autoFreeMax;
        public bool autoRunning;
        public int autoSkill = -1;
        public bool autoPotion = true;
        public int autoPotionPct = 30;
        public int[] autoPieceOrder = { 0, 1, 2, 3, 4, 5, 6 };
        public bool autoRows45 = true, autoHeartWhenLow = true;
        public bool autoPickChest = true, autoRepair;
        public int autoRepairMask = 0x7F;

        public sealed class TitleEntry
        {
            public int itemId, group;
            public bool owned;
            public long expiresMs;
            public string source = "";
            public string name = "";
            public int icon = -1;
            public string desc = "";
            public int graphic = -1;
        }

        public int titleWorn = -1;
        public List<TitleEntry> titles = new List<TitleEntry>
        {
            new TitleEntry { itemId = 427, name = "Tân binh Cờ Lau", icon = 210, graphic = 9260, group = 0, source = "Tân thủ nhận khi vào game", desc = "Danh hiệu dành cho tân thủ Cờ Lau Loạn Thế." },
            new TitleEntry { itemId = 428, name = "Fan Cứng", icon = 211, graphic = 9261, group = 0, source = "Sự kiện của fanpage.", desc = "Danh hiệu dành cho Fan Cứng của fanpage Cờ Lau Loạn Thế." },
            new TitleEntry { itemId = 429, name = "Streamer", icon = 213, graphic = 9262, group = 0, source = "Dành cho streamer của game.", desc = "Danh hiệu dành cho streamer của Cờ Lau Loạn Thế." },
            new TitleEntry { itemId = 430, name = "Cờ Lau Loạn Thế", icon = 214, graphic = 9263, group = 0, source = "Sự kiện của game.", desc = "Danh hiệu mang tên game Cờ Lau Loạn Thế." },
            new TitleEntry { itemId = 723, name = "Vô địch Đấu trường", icon = 332, graphic = 9288, group = 0, source = "Hạng 1 Đấu trường trong tuần.", desc = "Danh hiệu dành cho người đạt hạng 1 Đấu trường trong tuần." },
            new TitleEntry { itemId = 724, name = "Á quân Đấu trường", icon = 333, graphic = 9289, group = 0, source = "Hạng 2 Đấu trường trong tuần.", desc = "Danh hiệu dành cho người đạt hạng 2 Đấu trường trong tuần." },
            new TitleEntry { itemId = 646, name = "Bá Chủ Hồng Giang", icon = 246, graphic = 9264, group = 1, source = "Chủ soái sứ quân giữ châu Hồng Giang.", desc = "Danh hiệu dành cho Chủ soái sứ quân giữ châu Hồng Giang." },
            new TitleEntry { itemId = 658, name = "Hào Kiệt Hồng Giang", icon = 258, graphic = 9276, group = 1, owned = true, expiresMs = 3L * 86400000 + 5 * 3600000, source = "Thành viên sứ quân giữ châu Hồng Giang.", desc = "Danh hiệu dành cho thành viên sứ quân giữ châu Hồng Giang." },
        };

        public sealed class QuestStep
        {
            public string text = "";
            public int required = 1;
        }

        public int questId = 61, questStep = 1, questProgress;
        public string questName = "Chúa Tể Nguyệt Đàm";
        public string questDescription = "Thạch Khôi cuối cùng cũng xuất hiện. Hãy đánh bại hắn để kết thúc cuộc chiến tại Vực Nguyệt Đàm.";
        public List<QuestStep> questSteps = new List<QuestStep>
        {
            new QuestStep { text = "Đạt cấp độ 109" },
            new QuestStep { text = "Tiêu diệt Mầm Yêu", required = 10 },
            new QuestStep { text = "Đánh bại Tướng Quân Nguyệt Đàm" },
            new QuestStep { text = "Đánh bại Thạch Khôi" },
            new QuestStep { text = "Báo cáo với Tướng Quân Lê Viễn" },
        };

        public sealed class Friend
        {
            public int id, level;
            public string name = "";
            public bool online;
        }

        public List<Friend> friends = new List<Friend>
        {
            new Friend { id = 100000001, name = "NguoiChoiA", level = 118, online = true },
            new Friend { id = 100000002, name = "NguoiChoiB", level = 97, online = true },
            new Friend { id = 100000003, name = "NguoiChoiC", level = 64 },
        };

        public sealed class Clan
        {
            public string name = "", leader = "";
            public int level, members, capacity = 20, flag;
            public bool open;
        }

        public string clanName = "";
        public int clanLevel, clanPrestige, clanFund, clanWeekMerit, clanUpkeep, clanFlag;
        public string clanNotice = "";
        public string clanLeader = "";
        public int clanCapacity = 30, clanPrestigeNext, clanFundMax, clanDonated, clanDonateMax = 50;
        public int clanRaidLeft, clanRaidMax, clanBossLeft, clanBossMax;

        public sealed class ClanGoal
        {
            public string name = "";
            public int icon = 1, mine;
            public float progress;
            public bool done;
        }

        public List<ClanGoal> clanGoals = new List<ClanGoal>();

        public sealed class ClanLog
        {
            public string time = "", text = "";
        }

        public List<ClanLog> clanLogs = new List<ClanLog>();

        public sealed class ClanMember
        {
            public string name = "", role = "";
            public int level, merit;
            public bool online;
        }

        public List<ClanMember> clanMembers = new List<ClanMember>();

        public List<Clan> clans = new List<Clan>
        {
            new Clan { name = "SuQuanA", leader = "NguoiChoiA", level = 5, members = 11, flag = 0, open = true },
            new Clan { name = "SuQuanB", leader = "NguoiChoiB", level = 4, members = 20, flag = 1 },
            new Clan { name = "SuQuanC", leader = "NguoiChoiC", level = 4, members = 16, flag = 2, open = true },
            new Clan { name = "SuQuanD", leader = "NguoiChoiD", level = 2, members = 3, flag = 3, open = true },
        };
    }
}
