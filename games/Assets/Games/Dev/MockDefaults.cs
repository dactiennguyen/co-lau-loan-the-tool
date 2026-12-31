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
            // dòng 17–24 (Luyện Ngục 1–6, Hang Bạch Hổ, Rìa Hồng Giang), 25–28 (M26–M29 đóng), 29 M30 Tuyết Lĩnh, 30 M31 Hỏa Diệm Sơn,
            // 31 M32 Chiến Trường Tranh Bá (đóng), 32 M33 Vạn Độc Trạch, 33 M34 Bích Hải Đảo
            (30, false), (30, false), (30, false), (30, false), (30, false), (30, false), (30, false), (20, false),
            (0, true), (0, true), (0, true), (0, true), (190, true), (210, true), (0, true), (230, true), (250, true),
        };

        public static void Seed(HudState s)
        {
            s.WorldMap.Regions = new List<WorldMapState.WorldRegion>();
            foreach ((int level, bool locked) r in WorldRegions) s.WorldMap.Regions.Add(new WorldMapState.WorldRegion { Level = r.level, Locked = r.locked });
            s.WorldMap.CurrentRegion = 0;
            s.TopUp.Packs = new List<TopUpState.TopUpPack>
            {
                new TopUpState.TopUpPack { ProductId = "kim_1", Title = "Gói 1", Kim = 16, Price = "20.000 đ", Sort = 1 },
                new TopUpState.TopUpPack { ProductId = "kim_2", Title = "Gói 2", Kim = 40, Price = "50.000 đ", Sort = 2 },
                new TopUpState.TopUpPack { ProductId = "kim_3", Title = "Gói 3", Kim = 80, Price = "100.000 đ", Sort = 3 },
                new TopUpState.TopUpPack { ProductId = "kim_4", Title = "Gói 4", Kim = 160, Price = "200.000 đ", Sort = 4 },
                new TopUpState.TopUpPack { ProductId = "kim_5", Title = "Gói 5", Kim = 240, Price = "300.000 đ", Sort = 5 },
                new TopUpState.TopUpPack { ProductId = "kim_6", Title = "Gói 6", Kim = 412, Price = "500.000 đ", Sort = 6 },
            };
            s.Titles.Entries = new List<TitleState.TitleEntry>
            {
                new TitleState.TitleEntry { ItemId = 723, Name = "Đấu Trường Vô Song", Icon = 428, Graphic = 9412, Group = 0, Source = "Hạng 1 Đấu Trường trong tuần.", Desc = "Danh hiệu dành cho người đạt hạng 1 Đấu Trường trong tuần. Hạn 7 ngày." },
                new TitleState.TitleEntry { ItemId = 724, Name = "Đấu Trường Á Quân", Icon = 429, Graphic = 9413, Group = 0, Source = "Hạng 2 Đấu Trường trong tuần.", Desc = "Danh hiệu dành cho người đạt hạng 2 Đấu Trường trong tuần. Hạn 7 ngày." },
                new TitleState.TitleEntry { ItemId = 725, Name = "Đấu Trường Quý Quân", Icon = 430, Graphic = 9414, Group = 0, Source = "Hạng 3 Đấu Trường trong tuần.", Desc = "Danh hiệu dành cho người đạt hạng 3 Đấu Trường trong tuần. Hạn 7 ngày." },
                new TitleState.TitleEntry { ItemId = 726, Name = "Dũng Sĩ Lôi Đài", Icon = 431, Graphic = 9415, Group = 0, Owned = true, ExpiresMs = 3L * 86400000 + 5 * 3600000, Source = "Cửa hàng Lôi Đài.", Desc = "Danh hiệu đổi ở Cửa hàng Lôi Đài. Dùng thẻ thì đeo 30 ngày." },
                new TitleState.TitleEntry { ItemId = 804, Name = "Chúa Tể Luyện Ngục", Icon = 416, Graphic = 9400, Group = 0, Source = "Dùng thẻ danh hiệu cùng tên.", Desc = "Danh hiệu dành cho kẻ làm chủ Luyện Ngục." },
                new TitleState.TitleEntry { ItemId = 808, Name = "Đại Gia Anh Hùng", Icon = 420, Graphic = 9404, Group = 0, Source = "Dùng thẻ danh hiệu cùng tên.", Desc = "Danh hiệu dành cho bậc hào phóng của Thập Nhị Sứ Quân." },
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
        }
    }
}
