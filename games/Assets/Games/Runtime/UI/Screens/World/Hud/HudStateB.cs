using System.Collections.Generic;

namespace Games.UI.Screens
{
    /// <summary>
    /// Số liệu tạm cho các cửa sổ nhóm B (Thế Giới, Cộng đồng, Bảo Các, BXH, Cẩm nang, các tab Phúc lợi), xếp theo hình gói
    /// server sẽ đổ vào (ghi gói ở từng trường). Mặc định rỗng, trừ những thứ server gửi cố định lúc vào game (link Cộng đồng
    /// s2c/1271, tab BXH s2c/1254 kiểu 0). Đổ số giả rồi mở cửa sổ; cửa sổ đọc lúc mở.
    /// </summary>
    public sealed partial class HudState
    {
        // ------------------------------------------------------------------------------------------------ BXH (s2c/1254)

        /// <summary>Một tab BXH (s2c/1254 kiểu 0: u8 tab; string tên; string cột).</summary>
        public sealed class RankTab
        {
            public int id;
            public string name = "", column = "";
        }

        /// <summary>Một dòng BXH (s2c/1254 kiểu 1: i32 hạng; i32 id; string tên; i32 0; i32 giá trị; 0.0.7 thêm i64 "Đạt lúc").</summary>
        public sealed class RankRow
        {
            public int rank, id, value;
            public string name = "";
            /// <summary>Mốc đạt (ms từ 1970, giờ VN); 0 = không có (tab 12 châu).</summary>
            public long reachedAt;
        }

        /// <summary>Danh sách một tab: các dòng rồi ba số của mình (hạng −1 = "Bạn chưa có tên trong bảng").</summary>
        public sealed class RankList
        {
            public List<RankRow> rows = new List<RankRow>();
            public int myRank = -1, myValue;
            public long myReachedAt;
        }

        /// <summary>Tab BXH theo RK1 (game 1.1.1, khai 0.0.7): 7 tab, tên và tên cột do server gửi. [Đo RK1]</summary>
        public List<RankTab> rankTabs = new List<RankTab>
        {
            new RankTab { id = 0, name = "Cao thủ", column = "Cấp độ" },
            new RankTab { id = 1, name = "Sứ quân", column = "Cấp" },
            new RankTab { id = 2, name = "12 châu", column = "Cấp" },
            new RankTab { id = 3, name = "Cường hoá", column = "Tổng cấp" },
            new RankTab { id = 4, name = "Hỏa", column = "Cấp độ" },
            new RankTab { id = 5, name = "Lôi", column = "Cấp độ" },
            new RankTab { id = 6, name = "Thủy", column = "Cấp độ" },
        };

        /// <summary>Danh sách theo chỉ số tab (thiếu = "Chưa có dữ liệu xếp hạng."). Đổi tab: c2s/1254 <c>01 &lt;tab&gt;</c>.</summary>
        public List<RankList> rankLists = new List<RankList>();
        public int rankTab;

        // ------------------------------------------------------------------------------------------------ Thế Giới (Trò chuyện)

        /// <summary>Kênh chat theo thứ tự tab của cửa sổ Trò chuyện (com.mh.d, chuỗi "Chung", "Lân cận"…). Số kênh 0…5 = com.mh.d.sqf.a(int) lúc chạy [Đo Frida]</summary>
        public static readonly string[] ChatChannels = { "Chung", "Lân cận", "Thế giới", "Sứ quân", "Riêng", "Hệ thống" };
        public const int ChatAll = 0, ChatNear = 1, ChatWorld = 2, ChatClan = 3, ChatPrivate = 4, ChatSystem = 5;

        /// <summary>Một tin: Lân cận s2c/1174, Thế giới s2c/1205 (id, tên, nội dung), Riêng s2c/1199, Hệ thống s2c/1256.</summary>
        public sealed class ChatLine
        {
            public int channel;
            public string name = "", text = "";
        }

        public List<ChatLine> chatLines = new List<ChatLine>();
        /// <summary>Lượng mỗi tin Thế giới (gợi ý ô nhập "Chat thế giới mất N lượng / tin"; ảnh p06-thegioi 30/11: 1). [Đo ảnh]</summary>
        public int worldChatPrice = 1;
        /// <summary>Ô " Ẩn chat thế giới trên màn chơi" (chỉ lưu trên máy).</summary>
        public bool hideWorldChat;

        // ------------------------------------------------------------------------------------------------ Cộng đồng (s2c/1271)

        /// <summary>Một link Cộng đồng (s2c/1271: u8 n; n × {u8 loại; i32 ?; string tên; string url}). Loại 1 Fanpage, 2 Nhóm Facebook, 3 Zalo.</summary>
        public sealed class SocialLink
        {
            public int type;
            public string name = "", url = "";
        }

        /// <summary>Ba link server gửi lúc vào game (s2c/1271, bh2-2026-11-21, tên rỗng). [Đo]</summary>
        public List<SocialLink> socialLinks = new List<SocialLink>
        {
            new SocialLink { type = 1, url = "https://www.facebook.com/colauloanthe" },
            new SocialLink { type = 2, url = "https://www.facebook.com/groups/colauloanthe" },
            new SocialLink { type = 3, url = "https://colauloanthe.vn/zalo/go" },
        };

        // ------------------------------------------------------------------------------------------------ Bảo Các (Chợ trời)

        /// <summary>Một mục chợ (s2c/116: i32 mục; string tên; i32 số món).</summary>
        public sealed class MarketCategory
        {
            public int id, count;
            public string name = "";
        }

        /// <summary>Một món chợ (s2c/1192 loại 1/2): mã, tên (tra data/items.json), người bán, giá Xu, số lượng, phẩm chất, hết hạn.</summary>
        public sealed class MarketItem
        {
            public int itemId, icon = -1, price, quantity = 1, quality;
            public string name = "", seller = "", uuid = "";
            /// <summary>Thời gian còn lại, đã định dạng ("23 giờ 10 phút").</summary>
            public string timeLeft = "";
        }

        public List<MarketCategory> marketCategories = new List<MarketCategory>();
        public int marketCategory, marketPage = 1, marketPages = 1;
        public List<MarketItem> marketItems = new List<MarketItem>();
        /// <summary>Tab Đang bán: c2s/1192 (0, −1, 1) → s2c/1192 loại 2.</summary>
        public List<MarketItem> marketSelling = new List<MarketItem>();

        // ------------------------------------------------------------------------------------------------ Phúc lợi (s2c/1236, s2c/1239)

        /// <summary>Một phần quà trong mốc (bản ghi vật phẩm: mã, số lượng, khoá). Tên để vẽ khi chưa có bảng vật phẩm.</summary>
        public sealed class Reward
        {
            /// <summary>Mã vật phẩm và số hình (data/items.json <c>icon</c> → GameAssets/items/i&lt;icon&gt;.png); −1 = không hình.</summary>
            public int itemId, icon = -1, quantity = 1;
            public string name = "";
            public bool locked = true;
        }

        /// <summary>Một mốc (s2c/1236 {i64 mã; i32 điều kiện; i32 n; n × vật phẩm} + trạng thái s2c/1239: 0 chưa đủ, 1 nhận được, 2 đã nhận).</summary>
        public sealed class Milestone
        {
            public long id;
            public int need, state;
            public List<Reward> rewards = new List<Reward>();
            /// <summary>Dòng thưởng thêm dưới quà (tab Tri ân: "+10% EXP\n+5% Xu khóa"); rỗng = không vẽ hộp. [Đo ảnh p08-wel-trian]</summary>
            public string note = "";
        }

        /// <summary>LEVEL_UP (sự kiện 65, tiến độ = cấp) và ONLINE_DAILY (sự kiện 21, tiến độ = phút online hôm nay).</summary>
        public List<Milestone> levelUpMilestones = new List<Milestone>(), onlineMilestones = new List<Milestone>();
        public int onlineMinutes;
        /// <summary>RECHARGE_TOTAL ("Đã nạp N") và SPEND_TOTAL ("Đã tiêu N") của tab Tri ân.</summary>
        public List<Milestone> rechargeMilestones = new List<Milestone>(), spendMilestones = new List<Milestone>();
        public int rechargeTotal, spendTotal;

        /// <summary>Một gói Mua chung (com.g.g.sqs, com.mh.m.sqe): giá Lượng, đã mở khoá, số người mua, mốc theo số người mua.</summary>
        public sealed class GroupPack
        {
            public string name = "";
            public int price;
            public bool unlocked;
            /// <summary>Quà trong thẻ gói (ảnh p08-wel-muachung: thẻ "Tân thủ" có 2 ô quà trên nút "Mở khoá").</summary>
            public List<Reward> rewards = new List<Reward>();
            public List<Milestone> milestones = new List<Milestone>();
        }

        public List<GroupPack> groupPacks = new List<GroupPack>();
        public int groupBuyers;
        /// <summary>Hết hạn mở bán ("Mở bán đến hết ngày dd-MM-yyyy"); rỗng = "Chương trình chưa mở".</summary>
        public string groupBuyUntil = "";

        /// <summary>Giftcode: danh sách mã đã biết (c2s/1278 u8 0?) với cờ "Đã nhập".</summary>
        public sealed class GiftCode
        {
            public string code = "", note = "";
            public bool used;
        }

        public List<GiftCode> giftCodes = new List<GiftCode>();
        /// <summary>10 quà ngày của CHECKIN_MONTHLY (s2c/1236, thứ tự là chỉ số) và chỉ số quà hôm nay đã nhận (s2c/1232, −1 = chưa).</summary>
        public List<Reward> checkinRewards = new List<Reward>();
        public int checkinRewardIndex = -1;
        /// <summary>Lịch tháng (s2c/1239 CHECKIN_MONTHLY): kỳ "yyyy-MM", mặt nạ ngày đã điểm danh (bit ngày − 1), số ngày của tháng.</summary>
        public int checkinYear = 2026, checkinMonth = 11, checkinMask, checkinDaysInMonth = 30;

        /// <summary>FIRST_CHARGE (Nạp đầu): các mốc quà.</summary>
        public List<Milestone> firstChargeMilestones = new List<Milestone>();
    }
}
