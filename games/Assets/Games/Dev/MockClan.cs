using Games.UI.Screens;

namespace Games.Dev
{
    public static class MockClan
    {
        public static void Fill(HudState s)
        {
            s.ClanName = "SuQuanA"; s.ClanLevel = 3; s.ClanFlag = 0; s.ClanCapacity = 30; s.ClanLeader = "NguoiChoiA";
            s.ClanPrestige = 12692; s.ClanPrestigeNext = 9500; s.ClanFund = 123011; s.ClanFundMax = 150000;
            s.ClanWeekMerit = 30; s.ClanDonated = 0; s.ClanDonateMax = 50; s.ClanUpkeep = 15000;
            s.ClanNotice = "Tối nay 21:00 đi Bạch Hổ.";
            s.ClanRaidLeft = 2; s.ClanRaidMax = 2; s.ClanBossLeft = 1; s.ClanBossMax = 1;
            s.ClanMembers.Clear();
            s.ClanMembers.Add(new HudState.ClanMember { Name = "NguoiChoiA", Level = 124, Role = "Chủ soái", Merit = 36, Online = true });
            s.ClanMembers.Add(new HudState.ClanMember { Name = "NguoiChoiB", Level = 134, Role = "Tinh binh", Merit = 51, Online = true });
            s.ClanMembers.Add(new HudState.ClanMember { Name = "NguoiChoiC", Level = 131, Role = "Tinh binh", Merit = 36, Online = true });
            s.ClanMembers.Add(new HudState.ClanMember { Name = "NguoiChoiD", Level = 121, Role = "Tinh binh", Merit = 36 });
            s.ClanMembers.Add(new HudState.ClanMember { Name = "NguoiChoiE", Level = 102, Role = "Tinh binh", Merit = 30 });
            s.ClanGoals.Clear();
            s.ClanGoals.Add(new HudState.ClanGoal { Name = "Thắng trận đánh quái", Icon = 1, Progress = 1, Done = true });
            s.ClanGoals.Add(new HudState.ClanGoal { Name = "Đi bản đồ", Icon = 2, Progress = 0.4f });
            s.ClanLogs.Clear();
            s.ClanLogs.Add(new HudState.ClanLog { Time = "00:05 30/11", Text = "Mục tiêu tuần 2026W48: đạt 3 / 3 mục, Thanh thế +900" });
            s.ClanLogs.Add(new HudState.ClanLog { Time = "00:05 30/11", Text = "Đã trả duy trì tuần này 15.000 Xu" });
            foreach (string n in new[] { "NguoiChoiF", "NguoiChoiE", "NguoiChoiD", "NguoiChoiB" })
                s.ClanLogs.Add(new HudState.ClanLog { Time = "00:05 30/11", Text = n + " được phong Tinh binh" });
        }
    }
}
