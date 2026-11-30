using Games.UI.Screens;

namespace Games.Dev
{
    public static class MockClan
    {
        public static void Fill(HudState s)
        {
            s.clanName = "SuQuanA"; s.clanLevel = 3; s.clanFlag = 0; s.clanCapacity = 30; s.clanLeader = "NguoiChoiA";
            s.clanPrestige = 12692; s.clanPrestigeNext = 9500; s.clanFund = 123011; s.clanFundMax = 150000;
            s.clanWeekMerit = 30; s.clanDonated = 0; s.clanDonateMax = 50; s.clanUpkeep = 15000;
            s.clanNotice = "Tối nay 21:00 đi Bạch Hổ.";
            s.clanRaidLeft = 2; s.clanRaidMax = 2; s.clanBossLeft = 1; s.clanBossMax = 1;
            s.clanMembers.Clear();
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiA", level = 124, role = "Chủ soái", merit = 36, online = true });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiB", level = 134, role = "Tinh binh", merit = 51, online = true });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiC", level = 131, role = "Tinh binh", merit = 36, online = true });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiD", level = 121, role = "Tinh binh", merit = 36 });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiE", level = 102, role = "Tinh binh", merit = 30 });
            s.clanGoals.Clear();
            s.clanGoals.Add(new HudState.ClanGoal { name = "Thắng trận đánh quái", icon = 1, progress = 1, done = true });
            s.clanGoals.Add(new HudState.ClanGoal { name = "Đi bản đồ", icon = 2, progress = 0.4f });
            s.clanLogs.Clear();
            s.clanLogs.Add(new HudState.ClanLog { time = "00:05 30/11", text = "Mục tiêu tuần 2026W48: đạt 3 / 3 mục, Thanh thế +900" });
            s.clanLogs.Add(new HudState.ClanLog { time = "00:05 30/11", text = "Đã trả duy trì tuần này 15.000 Xu" });
            foreach (string n in new[] { "NguoiChoiF", "NguoiChoiE", "NguoiChoiD", "NguoiChoiB" })
                s.clanLogs.Add(new HudState.ClanLog { time = "00:05 30/11", text = n + " được phong Tinh binh" });
        }
    }
}
