using System.Collections.Generic;
using Games.UI.Screens;

namespace Games.Dev
{
    static class MockDefaults
    {
        public static void Seed(HudState s)
        {
            s.topUpPacks = new List<HudState.TopUpPack>
            {
                new HudState.TopUpPack { productId = "luong_1", title = "Gói 1", luong = 16, price = "20.000 đ", sort = 1 },
                new HudState.TopUpPack { productId = "luong_2", title = "Gói 2", luong = 40, price = "50.000 đ", sort = 2 },
                new HudState.TopUpPack { productId = "luong_3", title = "Gói 3", luong = 80, price = "100.000 đ", sort = 3 },
                new HudState.TopUpPack { productId = "luong_4", title = "Gói 4", luong = 160, price = "200.000 đ", sort = 4 },
                new HudState.TopUpPack { productId = "luong_5", title = "Gói 5", luong = 240, price = "300.000 đ", sort = 5 },
                new HudState.TopUpPack { productId = "luong_6", title = "Gói 6", luong = 412, price = "500.000 đ", sort = 6 },
            };
            s.titles = new List<HudState.TitleEntry>
            {
                new HudState.TitleEntry { itemId = 427, name = "Tân binh Cờ Lau", icon = 210, graphic = 9260, group = 0, source = "Tân thủ nhận khi vào game", desc = "Danh hiệu dành cho tân thủ Cờ Lau Loạn Thế." },
                new HudState.TitleEntry { itemId = 428, name = "Fan Cứng", icon = 211, graphic = 9261, group = 0, source = "Sự kiện của fanpage.", desc = "Danh hiệu dành cho Fan Cứng của fanpage Cờ Lau Loạn Thế." },
                new HudState.TitleEntry { itemId = 429, name = "Streamer", icon = 213, graphic = 9262, group = 0, source = "Dành cho streamer của game.", desc = "Danh hiệu dành cho streamer của Cờ Lau Loạn Thế." },
                new HudState.TitleEntry { itemId = 430, name = "Cờ Lau Loạn Thế", icon = 214, graphic = 9263, group = 0, source = "Sự kiện của game.", desc = "Danh hiệu mang tên game Cờ Lau Loạn Thế." },
                new HudState.TitleEntry { itemId = 723, name = "Vô địch Đấu trường", icon = 332, graphic = 9288, group = 0, source = "Hạng 1 Đấu trường trong tuần.", desc = "Danh hiệu dành cho người đạt hạng 1 Đấu trường trong tuần." },
                new HudState.TitleEntry { itemId = 724, name = "Á quân Đấu trường", icon = 333, graphic = 9289, group = 0, source = "Hạng 2 Đấu trường trong tuần.", desc = "Danh hiệu dành cho người đạt hạng 2 Đấu trường trong tuần." },
                new HudState.TitleEntry { itemId = 646, name = "Bá Chủ Hồng Giang", icon = 246, graphic = 9264, group = 1, source = "Chủ soái sứ quân giữ châu Hồng Giang.", desc = "Danh hiệu dành cho Chủ soái sứ quân giữ châu Hồng Giang." },
                new HudState.TitleEntry { itemId = 658, name = "Hào Kiệt Hồng Giang", icon = 258, graphic = 9276, group = 1, owned = true, expiresMs = 3L * 86400000 + 5 * 3600000, source = "Thành viên sứ quân giữ châu Hồng Giang.", desc = "Danh hiệu dành cho thành viên sứ quân giữ châu Hồng Giang." },
            };
            s.questId = 61;
            s.questStep = 1;
            s.questName = "Chúa Tể Nguyệt Đàm";
            s.questDescription = "Thạch Khôi cuối cùng cũng xuất hiện. Hãy đánh bại hắn để kết thúc cuộc chiến tại Vực Nguyệt Đàm.";
            s.questSteps = new List<HudState.QuestStep>
            {
                new HudState.QuestStep { text = "Đạt cấp độ 109" },
                new HudState.QuestStep { text = "Tiêu diệt Mầm Yêu", required = 10 },
                new HudState.QuestStep { text = "Đánh bại Tướng Quân Nguyệt Đàm" },
                new HudState.QuestStep { text = "Đánh bại Thạch Khôi" },
                new HudState.QuestStep { text = "Báo cáo với Tướng Quân Lê Viễn" },
            };
            s.friends = new List<HudState.Friend>
            {
                new HudState.Friend { id = 100000001, name = "NguoiChoiA", level = 118, online = true },
                new HudState.Friend { id = 100000002, name = "NguoiChoiB", level = 97, online = true },
                new HudState.Friend { id = 100000003, name = "NguoiChoiC", level = 64 },
            };
            s.clans = new List<HudState.Clan>
            {
                new HudState.Clan { name = "SuQuanA", leader = "NguoiChoiA", level = 5, members = 11, flag = 0, open = true },
                new HudState.Clan { name = "SuQuanB", leader = "NguoiChoiB", level = 4, members = 20, flag = 1 },
                new HudState.Clan { name = "SuQuanC", leader = "NguoiChoiC", level = 4, members = 16, flag = 2, open = true },
                new HudState.Clan { name = "SuQuanD", leader = "NguoiChoiD", level = 2, members = 3, flag = 3, open = true },
            };
        }
    }
}
