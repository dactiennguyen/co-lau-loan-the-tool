using System.Collections.Generic;
using Games.UI.Screens;

namespace Games.Dev
{
    static class MockDefaults
    {
        static readonly (int level, bool locked)[] WorldRegions =
        {
            (0, false), (10, false), (130, true), (20, false), (40, false), (110, true), (100, false), (50, false), (120, true),
            (30, false), (70, false), (80, false), (60, false), (90, false), (30, false), (0, true), (0, true),
        };

        public static void Seed(HudState s)
        {
            s.WorldMap.Regions = new List<WorldMapState.WorldRegion>();
            foreach ((int level, bool locked) r in WorldRegions) s.WorldMap.Regions.Add(new WorldMapState.WorldRegion { Level = r.level, Locked = r.locked });
            s.WorldMap.CurrentRegion = 0;
            s.TopUp.Packs = new List<TopUpState.TopUpPack>
            {
                new TopUpState.TopUpPack { ProductId = "luong_1", Title = "Gói 1", Luong = 16, Price = "20.000 đ", Sort = 1 },
                new TopUpState.TopUpPack { ProductId = "luong_2", Title = "Gói 2", Luong = 40, Price = "50.000 đ", Sort = 2 },
                new TopUpState.TopUpPack { ProductId = "luong_3", Title = "Gói 3", Luong = 80, Price = "100.000 đ", Sort = 3 },
                new TopUpState.TopUpPack { ProductId = "luong_4", Title = "Gói 4", Luong = 160, Price = "200.000 đ", Sort = 4 },
                new TopUpState.TopUpPack { ProductId = "luong_5", Title = "Gói 5", Luong = 240, Price = "300.000 đ", Sort = 5 },
                new TopUpState.TopUpPack { ProductId = "luong_6", Title = "Gói 6", Luong = 412, Price = "500.000 đ", Sort = 6 },
            };
            s.Titles.Entries = new List<TitleState.TitleEntry>
            {
                new TitleState.TitleEntry { ItemId = 427, Name = "Tân binh Anh Hùng", Icon = 210, Graphic = 9260, Group = 0, Source = "Tân thủ nhận khi vào game", Desc = "Danh hiệu dành cho tân thủ Anh Hùng Loạn Thế." },
                new TitleState.TitleEntry { ItemId = 428, Name = "Fan Cứng", Icon = 211, Graphic = 9261, Group = 0, Source = "Sự kiện của fanpage.", Desc = "Danh hiệu dành cho Fan Cứng của fanpage Anh Hùng Loạn Thế." },
                new TitleState.TitleEntry { ItemId = 429, Name = "Streamer", Icon = 213, Graphic = 9262, Group = 0, Source = "Dành cho streamer của game.", Desc = "Danh hiệu dành cho streamer của Anh Hùng Loạn Thế." },
                new TitleState.TitleEntry { ItemId = 430, Name = "Anh Hùng Loạn Thế", Icon = 214, Graphic = 9263, Group = 0, Source = "Sự kiện của game.", Desc = "Danh hiệu mang tên game Anh Hùng Loạn Thế." },
                new TitleState.TitleEntry { ItemId = 723, Name = "Vô địch Đấu trường", Icon = 332, Graphic = 9288, Group = 0, Source = "Hạng 1 Đấu trường trong tuần.", Desc = "Danh hiệu dành cho người đạt hạng 1 Đấu trường trong tuần." },
                new TitleState.TitleEntry { ItemId = 724, Name = "Á quân Đấu trường", Icon = 333, Graphic = 9289, Group = 0, Source = "Hạng 2 Đấu trường trong tuần.", Desc = "Danh hiệu dành cho người đạt hạng 2 Đấu trường trong tuần." },
                new TitleState.TitleEntry { ItemId = 646, Name = "Bá Chủ Hồng Giang", Icon = 246, Graphic = 9264, Group = 1, Source = "Chủ soái sứ quân giữ châu Hồng Giang.", Desc = "Danh hiệu dành cho Chủ soái sứ quân giữ châu Hồng Giang." },
                new TitleState.TitleEntry { ItemId = 658, Name = "Hào Kiệt Hồng Giang", Icon = 258, Graphic = 9276, Group = 1, Owned = true, ExpiresMs = 3L * 86400000 + 5 * 3600000, Source = "Thành viên sứ quân giữ châu Hồng Giang.", Desc = "Danh hiệu dành cho thành viên sứ quân giữ châu Hồng Giang." },
            };
            s.Quest.Id = 61;
            s.Quest.StepIndex = 1;
            s.Quest.Name = "Chúa Tể Nguyệt Đàm";
            s.Quest.Description = "Thạch Khôi cuối cùng cũng xuất hiện. Hãy đánh bại hắn để kết thúc cuộc chiến tại Vực Nguyệt Đàm.";
            s.Quest.Steps = new List<QuestState.QuestStep>
            {
                new QuestState.QuestStep { Text = "Đạt cấp độ 109" },
                new QuestState.QuestStep { Text = "Tiêu diệt Mầm Yêu", Required = 10 },
                new QuestState.QuestStep { Text = "Đánh bại Tướng Quân Nguyệt Đàm" },
                new QuestState.QuestStep { Text = "Đánh bại Thạch Khôi" },
                new QuestState.QuestStep { Text = "Báo cáo với Tướng Quân Lê Viễn" },
            };
            s.Friends = new List<HudState.Friend>
            {
                new HudState.Friend { Id = 100000001, Name = "NguoiChoiA", Level = 118, Online = true },
                new HudState.Friend { Id = 100000002, Name = "NguoiChoiB", Level = 97, Online = true },
                new HudState.Friend { Id = 100000003, Name = "NguoiChoiC", Level = 64 },
            };
            s.Clan.Clans = new List<ClanState.Clan>
            {
                new ClanState.Clan { Name = "SuQuanA", Leader = "NguoiChoiA", Level = 5, Members = 11, Flag = 0, Open = true },
                new ClanState.Clan { Name = "SuQuanB", Leader = "NguoiChoiB", Level = 4, Members = 20, Flag = 1 },
                new ClanState.Clan { Name = "SuQuanC", Leader = "NguoiChoiC", Level = 4, Members = 16, Flag = 2, Open = true },
                new ClanState.Clan { Name = "SuQuanD", Leader = "NguoiChoiD", Level = 2, Members = 3, Flag = 3, Open = true },
            };
        }
    }
}
