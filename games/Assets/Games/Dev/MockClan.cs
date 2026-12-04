using Games.UI.Screens;

namespace Games.Dev
{
    public static class MockClan
    {
        public static void Fill(HudState s)
        {
            s.Clan.Name = "SuQuanA"; s.Clan.Level = 3; s.Clan.Flag = 0; s.Clan.Capacity = 30; s.Clan.Leader = "NguoiChoiA";
            s.Clan.Prestige = 12692; s.Clan.PrestigeNext = 9500; s.Clan.Fund = 123011; s.Clan.FundMax = 150000;
            s.Clan.WeekMerit = 30; s.Clan.Donated = 0; s.Clan.DonateMax = 50; s.Clan.Upkeep = 15000;
            s.Clan.Notice = "Tối nay 21:00 đi Bạch Hổ.";
            s.Clan.RaidLeft = 2; s.Clan.RaidMax = 2; s.Clan.BossLeft = 1; s.Clan.BossMax = 1;
            s.Clan.Members.Clear();
            s.Clan.Members.Add(new ClanState.ClanMember { Name = "NguoiChoiA", Level = 124, Role = "Chủ soái", Merit = 36, Online = true });
            s.Clan.Members.Add(new ClanState.ClanMember { Name = "NguoiChoiB", Level = 134, Role = "Tinh binh", Merit = 51, Online = true });
            s.Clan.Members.Add(new ClanState.ClanMember { Name = "NguoiChoiC", Level = 131, Role = "Tinh binh", Merit = 36, Online = true });
            s.Clan.Members.Add(new ClanState.ClanMember { Name = "NguoiChoiD", Level = 121, Role = "Tinh binh", Merit = 36 });
            s.Clan.Members.Add(new ClanState.ClanMember { Name = "NguoiChoiE", Level = 102, Role = "Tinh binh", Merit = 30 });
            s.Clan.Goals.Clear();
            s.Clan.Goals.Add(new ClanState.ClanGoal { Name = "Thắng trận đánh quái", Icon = 1, Progress = 1, Done = true });
            s.Clan.Goals.Add(new ClanState.ClanGoal { Name = "Đi bản đồ", Icon = 2, Progress = 0.4f });
            s.Clan.Logs.Clear();
            s.Clan.Logs.Add(new ClanState.ClanLog { Time = "00:05 30/11", Text = "Mục tiêu tuần 2026W48: đạt 3 / 3 mục, Thanh thế +900" });
            s.Clan.Logs.Add(new ClanState.ClanLog { Time = "00:05 30/11", Text = "Đã trả duy trì tuần này 15.000 Xu" });
            foreach (string n in new[] { "NguoiChoiF", "NguoiChoiE", "NguoiChoiD", "NguoiChoiB" })
                s.Clan.Logs.Add(new ClanState.ClanLog { Time = "00:05 30/11", Text = n + " được phong Tinh binh" });
        }
    }
}
