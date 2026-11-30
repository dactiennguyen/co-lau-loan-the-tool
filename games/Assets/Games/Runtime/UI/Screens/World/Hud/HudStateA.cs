using System.Collections.Generic;

namespace Games.UI.Screens
{
    /// <summary>
    /// Số liệu tạm cho các cửa sổ nhóm A (Nạp Lượng, Tự động, Sổ danh hiệu, Nhiệm vụ, Bạn bè, Sứ quân). Hình dạng theo lớp dữ
    /// liệu của game (jadx 1.1.2) và gói server khi đã biết; giá trị là dữ liệu giả (tên người chơi, sứ quân là chỗ giữ chỗ). Xem
    /// docs/app/hud-windows.md.
    /// </summary>
    public sealed partial class HudState
    {
        // ------------------------------------------------------------------------------------------------ Nạp Lượng

        /// <summary>
        /// Một gói nạp: com.mh.iap.sqc(String sản phẩm, int lượng, int tặng thêm, String tên, String nhãn, int thứ tự, bool hot,
        /// bool đã mua). Danh sách đến trong gói s2c/1249 (com.mh.iap.sqb.f7959a = 1249: bool mở, sqc[], String ghi chú) [Đo-bin
        /// hằng số; thứ tự trường trong gói: CÒN MỞ]. Giá lấy từ cửa hàng Google Play, chưa có thì game ghi "Chưa có giá".
        /// </summary>
        public sealed class TopUpPack
        {
            public string productId = "", title = "", price = "";
            public int luong, bonus, sort;
            public bool hot, bought;
        }

        /// <summary>s2c/1249: cửa hàng mở; false thì "Cửa hàng nạp tạm đóng, vui lòng quay lại sau."</summary>
        public bool topUpOpen = true;
        /// <summary>Các gói (tạm: 6 gói, giá trống vì remake không nối cửa hàng).</summary>
        public List<TopUpPack> topUpPacks = new List<TopUpPack>
        {
            // Tạm, giống ảnh p16-nap (30/11): tên "Gói n", số Lượng, giá cửa hàng.
            new TopUpPack { productId = "luong_1", title = "Gói 1", luong = 16, price = "20.000 đ", sort = 1 },
            new TopUpPack { productId = "luong_2", title = "Gói 2", luong = 40, price = "50.000 đ", sort = 2 },
            new TopUpPack { productId = "luong_3", title = "Gói 3", luong = 80, price = "100.000 đ", sort = 3 },
            new TopUpPack { productId = "luong_4", title = "Gói 4", luong = 160, price = "200.000 đ", sort = 4 },
            new TopUpPack { productId = "luong_5", title = "Gói 5", luong = 240, price = "300.000 đ", sort = 5 },
            new TopUpPack { productId = "luong_6", title = "Gói 6", luong = 412, price = "500.000 đ", sort = 6 },
        };
        /// <summary>Số giao dịch đang xử lý (" giao dịch đang xử lý, Lượng sẽ về hộp thư.") và nợ Lượng do hoàn tiền.</summary>
        public int topUpPending;
        public long topUpDebt;

        // ------------------------------------------------------------------------------------------------ Khu vực

        /// <summary>
        /// Trạng thái từng khu, trường g của com.mh.squd (f số khu, g trạng thái, h số người, i sức chứa) trong danh sách com.g.t.sqgc.f
        /// [Đo Frida 30/11 heap]. g = 2: số khu và "n/20" vẽ RED (khu 0 16/20 và khu 1 15/20 đều đỏ, nên không theo số người); g = 0:
        /// trắng / BLACK. g = 1 (thấy ở lần đọc khác, chưa đọc màu cùng lúc): CÒN MỞ. Thiếu phần tử thì coi 0.
        /// </summary>
        public int[] zoneStatus = new int[0];

        // ------------------------------------------------------------------------------------------------ Tự động

        /// <summary>Quái thường của bản đồ đang đứng cho cửa sổ Tự động (tên, cấp, đã chọn). Tạm: ba loài cấp 105–114.</summary>
        public sealed class AutoMob
        {
            public string name = "";
            public int level;
            public bool selected;
        }

        public List<AutoMob> autoMobs = new List<AutoMob>(); // M24 Hang Bạch Hổ không có quái thường (ảnh p18-tudong)
        /// <summary>Giờ tự động còn lại (giây; "Giờ tự động còn: ..."), đang chạy, kỹ năng chọn (-1: không dùng).</summary>
        public int autoSeconds;
        /// <summary>Kỹ năng đã học hiện trong dải chọn (mã kỹ năng; icon = ô mã % 1000 của skills/skill&lt;mã / 1000&gt;). Tạm: 7 kỹ năng Lôi như ảnh p18 (không có 2005).</summary>
        public List<int> autoSkillIds = new List<int> { 2000, 2001, 2002, 2003, 2004, 2006, 2007 };
        /// <summary>Dòng hai của com.mh.a.sqf: lượt miễn phí hôm nay (a / b), -1 nếu không có (game ghi "Mua thêm giờ: …").</summary>
        public int autoFreeUsed = -1, autoFreeMax;
        public bool autoRunning;
        public int autoSkill = -1;
        /// <summary>"Dùng bình máu khi HP dưới n %" (com.mh.a.sqc: potion, pct).</summary>
        public bool autoPotion = true;
        public int autoPotionPct = 30;
        /// <summary>Thứ tự ăn quân (com.mh.a.sqs; mã quân 0 kiếm, 1 tim, 2 âm dương, 3 đào, 4 nước, 5 sao, 6 vàng), hai ô tích.</summary>
        public int[] autoPieceOrder = { 0, 1, 2, 3, 4, 5, 6 };
        public bool autoRows45 = true, autoHeartWhenLow = true;
        /// <summary>Tự nhặt rương, tự sửa đồ, và bit các ô được sửa (1 &lt;&lt; i theo com.mh.a.sqo: Nón, Áo, Vũ khí, Nhẫn, Cánh, Giày, Dây chuyền).</summary>
        public bool autoPickChest = true, autoRepair;
        public int autoRepairMask = 0x7F;

        // ------------------------------------------------------------------------------------------------ Sổ danh hiệu

        /// <summary>
        /// Một danh hiệu trong sổ: com.mh.ae.sqb(int mã vật phẩm, int nhóm, bool đã có, long hạn (ms, 0 = vĩnh viễn), String cách
        /// lấy). Nhóm theo com.mh.ae.sqa: 0 Chung, 1 Sứ quân / Châu, 2 Sự kiện, 3 Mùa [Đo-bin]. Gói server: com.g.r.sqi.a(sqm, int)
        /// đọc sổ, opcode [Chưa rõ].
        /// </summary>
        public sealed class TitleEntry
        {
            public int itemId, group;
            public bool owned;
            public long expiresMs;
            public string source = "";
            /// <summary>Tên và số icon (items/i&lt;icon&gt;) game tra trong bảng vật phẩm it1 theo mã (sqa.b, sqr.f8680e); ở đây ghi sẵn.</summary>
            public string name = "";
            public int icon = -1;
            /// <summary>Mô tả và hình danh hiệu (bảng vật phẩm: desc, graphic = sheet vfx/battle/&lt;graphic&gt;, khung đầu, vẽ ×0,45).</summary>
            public string desc = "";
            public int graphic = -1;
        }

        /// <summary>Mã vật phẩm danh hiệu đang đeo (com.mh.ae.sqa.f7388e), -1 nếu không đeo.</summary>
        public int titleWorn = -1;
        public List<TitleEntry> titles = new List<TitleEntry>
        {
            // Tạm: nhóm Chung như ảnh p10-danhhieu (chưa có), một danh hiệu đã có ở nhóm Sứ quân / Châu.
            new TitleEntry { itemId = 427, name = "Tân binh Cờ Lau", icon = 210, graphic = 9260, group = 0, source = "Tân thủ nhận khi vào game", desc = "Danh hiệu dành cho tân thủ Cờ Lau Loạn Thế." },
            new TitleEntry { itemId = 428, name = "Fan Cứng", icon = 211, graphic = 9261, group = 0, source = "Sự kiện của fanpage.", desc = "Danh hiệu dành cho Fan Cứng của fanpage Cờ Lau Loạn Thế." },
            new TitleEntry { itemId = 429, name = "Streamer", icon = 213, graphic = 9262, group = 0, source = "Dành cho streamer của game.", desc = "Danh hiệu dành cho streamer của Cờ Lau Loạn Thế." },
            new TitleEntry { itemId = 430, name = "Cờ Lau Loạn Thế", icon = 214, graphic = 9263, group = 0, source = "Sự kiện của game.", desc = "Danh hiệu mang tên game Cờ Lau Loạn Thế." },
            new TitleEntry { itemId = 723, name = "Vô địch Đấu trường", icon = 332, graphic = 9288, group = 0, source = "Hạng 1 Đấu trường trong tuần.", desc = "Danh hiệu dành cho người đạt hạng 1 Đấu trường trong tuần." },
            new TitleEntry { itemId = 724, name = "Á quân Đấu trường", icon = 333, graphic = 9289, group = 0, source = "Hạng 2 Đấu trường trong tuần.", desc = "Danh hiệu dành cho người đạt hạng 2 Đấu trường trong tuần." },
            new TitleEntry { itemId = 646, name = "Bá Chủ Hồng Giang", icon = 246, graphic = 9264, group = 1, source = "Chủ soái sứ quân giữ châu Hồng Giang.", desc = "Danh hiệu dành cho Chủ soái sứ quân giữ châu Hồng Giang." },
            new TitleEntry { itemId = 658, name = "Hào Kiệt Hồng Giang", icon = 258, graphic = 9276, group = 1, owned = true, expiresMs = 3L * 86400000 + 5 * 3600000, source = "Thành viên sứ quân giữ châu Hồng Giang.", desc = "Danh hiệu dành cho thành viên sứ quân giữ châu Hồng Giang." },
        };

        // ------------------------------------------------------------------------------------------------ Nhiệm vụ

        /// <summary>Một bước của nhiệm vụ (s2c/39: i32 stt; string nộiDung; i32 thamSố; i32 cần; i32 npcId).</summary>
        public sealed class QuestStep
        {
            public string text = "";
            public int required = 1;
        }

        /// <summary>
        /// Nhiệm vụ chính đang làm, đúng các trường s2c/39 (10-quests.md#s2c-39): i32 questId; string tên; string môTả; string loại;
        /// i32 bướcHiệnTại; i32 tiếnĐộ; bước. Tạm: nhiệm vụ trong ảnh 00-map ("Tiêu diệt Mầm Yêu (0/10)").
        /// </summary>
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

        // ------------------------------------------------------------------------------------------------ Bạn bè

        /// <summary>Một người bạn: com.mh.sqfd(int id, String tên, int cấp, bool online); danh sách s2c/1196 (trả c2s/1196).</summary>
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

        // ------------------------------------------------------------------------------------------------ Sứ quân

        /// <summary>Một sứ quân trong danh sách (c2s/1265 01 → s2c/1265 lệnh 1: tên, cấp, số người/20, kiểu duyệt).</summary>
        public sealed class Clan
        {
            public string name = "", leader = "";
            public int level, members, capacity = 20, flag;
            public bool open;
        }

        /// <summary>Sứ quân của mình (s2c/1265 lệnh 0; 16 byte 0 = chưa vào). Rỗng: hiện danh sách để xin vào.</summary>
        public string clanName = "";
        public int clanLevel, clanPrestige, clanFund, clanWeekMerit, clanUpkeep, clanFlag;
        public string clanNotice = "";
        /// <summary>Tổng quan (ảnh p13-suquan): chủ soái, sức chứa, mốc Thanh thế lên cấp, trần Quân lương, quân công đã góp / trần tuần.</summary>
        public string clanLeader = "";
        public int clanCapacity = 30, clanPrestigeNext, clanFundMax, clanDonated, clanDonateMax = 50;
        /// <summary>Hoạt động: lượt Tiễu phỉ / Phỉ tướng còn trong tuần (còn / tối đa).</summary>
        public int clanRaidLeft, clanRaidMax, clanBossLeft, clanBossMax;

        /// <summary>Một mục tiêu tuần của sứ quân (icon sq_goal_n, tên, phần mình góp, tiến độ 0–1, đã đạt).</summary>
        public sealed class ClanGoal
        {
            public string name = "";
            public int icon = 1, mine;
            public float progress;
            public bool done;
        }

        public List<ClanGoal> clanGoals = new List<ClanGoal>();

        /// <summary>Một dòng Nhật ký sứ quân (giờ "HH:mm dd/MM", nội dung).</summary>
        public sealed class ClanLog
        {
            public string time = "", text = "";
        }

        public List<ClanLog> clanLogs = new List<ClanLog>();

        /// <summary>Thành viên sứ quân (Thành viên, Cấp, Chức, Quân công).</summary>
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
