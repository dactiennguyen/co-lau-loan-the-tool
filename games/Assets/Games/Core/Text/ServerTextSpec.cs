using System;
using System.Collections.Generic;

namespace Games.Core.Text
{
    /// <summary>
    /// Chữ của server, không dịch: các chuỗi client đem so với chữ server gửi (nhãn nút menu NPC, tên công thức, mô tả kỹ năng,
    /// chức trong sứ quân, tên quái). Không nằm trong bảng chữ <c>i18n/*.json</c>: đổi theo ngôn ngữ là client hết khớp với server.
    /// Về lâu dài server nên gửi mã số thay cho chữ (docs/remake/unity-refactor.md mục F).
    /// </summary>
    public static class ServerTextSpec
    {
        /// <summary>Câu của gói Error lúc bắt tay (game-server <c>crates/i18n/locales/accounts/vi.toml</c>).</summary>
        public static class Session
        {
            /// <summary>
            /// Đầu câu <c>accounts.unsupported_protocol</c> ("Phiên bản giao thức không hỗ trợ (server dùng N)"): server từ chối Hello mang
            /// số giao thức khác số của nó. Client báo nguyên câu này cho người chơi (<c>GameConnection</c> không chào lại bằng số khác).
            /// </summary>
            public const string UnsupportedProtocol = "Phiên bản giao thức không hỗ trợ";
        }

        /// <summary>Nút menu Pháp sư (NPC 161) mở cửa sổ (game-server data/world.toml, menu đo J1, CR1).</summary>
        public static class Smith
        {
            /// <summary>Lời NPC và nút gốc Nâng cấp của menu (menu Offline chép lại đúng cây nút của server, <c>SmithNpcMenu.Root</c>).</summary>
            public const string Greeting = "Cậu muốn ta giúp việc gì.";
            public const string MenuUpgradeRoot = "Nâng cấp";
            public static readonly IReadOnlyList<string> MenuUpgrade = new string[] { "Nâng cấp [Thường]", "Nâng cấp [Cẩn thận]", "Chuyển hoá trang bị" };
            /// <summary>Dòng lá mở cửa sổ Luyện đá (game gốc có hai dòng con theo loại tiền trả phí; bản làm lại chỉ một kiểu).</summary>
            public const string MenuFuse = "Luyện đá";
            public const string MenuSplit = "Tách đá";
            public const string MenuCharm = "Ghép bùa";
            public const string MenuReelement = "Đổi hệ trang bị", MenuRingMerge = "Ghép Nhẫn Luyện Ngục";
            public const string MenuSpirit = "Linh thú";
            public static readonly IReadOnlyList<string> MenuSpiritJobs = new string[] { "Khai Linh", "Tẩy Linh", "Phóng sinh" };
            public const string MenuGearWash = "Tẩy cánh, cải trang";
            /// <summary>Nút gốc Bảo thạch và các nút lá (docs/remake/bao-thach-impl.md mục 4): chữ y hệt menu NPC 161 trong world.toml của server (giao thức 21); app bắt nút lá, nút gốc gửi server để lấy menu con.</summary>
            public const string MenuGemRoot = "Bảo thạch";
            public const string MenuSocket = "Đục lỗ", MenuInlay = "Khảm bảo thạch", MenuUnsocket = "Gỡ bảo thạch", MenuStarUp = "Nâng sao", MenuGemCraft = "Chế Tạo Bảo Thạch",
                MenuGemFuse = "Dung hợp bảo thạch";
        }

        /// <summary>Dòng menu mở cửa hàng của Lái Buôn (106) và Bà Tư Hạnh (103), đã chuẩn hoá (<c>ShopRules.Normalize</c>), như
        /// <c>[[shop]]</c> của world.toml: tên dòng → mã cửa hàng.</summary>
        public static class Shop
        {
            public static readonly IReadOnlyDictionary<string, int> MenuShops = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["Vũ khí [Xu]"] = 0, ["Dược phẩm"] = 6, ["Cửa hàng [Kim]"] = 8,
                ["Nón Nam [Xu]"] = 1, ["Nón Nữ [Xu]"] = 2, ["Giáp Nam [Xu]"] = 3, ["Giáp Nữ [Xu]"] = 4, ["Nhẫn [Xu]"] = 5,
                // Open beta (đo 03/12, docs/app/events/15-shops.md): dòng "Nhẫn" đổi tên "Trang sức" (thêm Dây chuyền); giữ tên cũ
                // cho server chưa cập nhật.
                ["Trang sức [Xu]"] = 5,
                // Đấu Trường xếp hạng đợt 2: NPC 169, trả bằng Lệnh bài Lôi Đài 716 (game-server/docs/rules/arena.md).
                ["Cửa hàng Lôi Đài"] = 14,
                // Tiền Lượng đổi tên Kim (09/12, game-server/docs/rules/shops.md#kim): giữ tên cũ cho server chưa cập nhật.
                ["Cửa hàng [Lượng]"] = 8,
            };
        }

        /// <summary>Nút menu Chế tạo của Pháp sư (game-server data/world.toml, đo CR1) và tên bậc trong tên công thức ("Nhẫn Bậc I").</summary>
        public static class Craft
        {
            public const string MenuRoot = "Chế tạo", MenuWings = "Chế tạo cánh", MenuGear = "Chế tạo trang bị", MenuIceSword = "Chế Băng Kiếm";

            /// <summary>Loại trang bị: nhãn nút menu và đầu tên công thức của server ("Nhẫn Bậc I").</summary>
            public static readonly IReadOnlyList<string> GearTypes = new string[] { "Nón", "Áo", "Vũ khí", "Nhẫn", "Giày", "Dây chuyền" };

            /// <summary>"Bậc " + số La Mã trong tên công thức của server.</summary>
            public const string TierPrefix = "Bậc ";
        }

        /// <summary>
        /// Mô tả kỹ năng của bảng kỹ năng (server, Resources/SkillTree.txt như s2c/30): câu báo giữ lượt và các mẫu regex
        /// <c>AutoActions</c> đọc hiệu ứng (như battle-actions.ts, số là chữ số ASCII).
        /// </summary>
        public static class Skill
        {
            public const string KeepTurn = "Được đi tiếp";
            public const string Damage = "gây ([0-9]+) sát thương";
            public const string AreasFromTo = "phá hủy từ ([0-9]+) đến ([0-9]+) vùng ([0-9]+)x([0-9]+)";
            public const string AreasN = "phá hủy ([0-9]+) vùng ([0-9]+)x([0-9]+)";
            public const string Random = "phá hủy ngẫu nhiên từ ([0-9]+) đến ([0-9]+) quân";
            public const string Rows = "phá hủy ([0-9]+) hàng ngang";
            public const string Cols = "phá hủy ([0-9]+) hàng dọc";
            public const string Drain = "([0-9]+)% cơ hội hấp thu ([0-9]+) sinh lực";
            public const string Weaken = "([0-9]+)% cơ hội làm đối phương bị giảm ([0-9]+) lực phòng thủ trong ([0-9]+) lượt";
            public const string Heal = "Phục hồi ([0-9]+)% sinh lực";
            public const string Sap = "Triệt tiêu ([0-9]+)% năng lượng";
            public const string Fire = "Biến từ ([0-9]+) đến ([0-9]+) quân cờ thành kiếm lửa, và có ([0-9]+)% cơ hội đi tiếp";

            /// <summary>Mẫu tăng chỉ số: <see cref="BuffHead"/> + tên chỉ số (đã escape) + <see cref="BuffTail"/>.</summary>
            public const string BuffHead = "Tăng ([0-9]+)", BuffTail = ".* ([0-9]+) lượt";
            public const string BuffAttack = " lực tấn công", BuffDefense = " lực phòng thủ", BuffDodge = " né tránh";
        }

        /// <summary>Tên chức trong sứ quân do server gửi (<c>ClanMember.Role</c>).</summary>
        public static class Clan
        {
            public const string Leader = "Chủ soái", Elite = "Tinh binh";
        }

        /// <summary>Tên quái (server) bắt đầu bằng chữ này thì gầm lúc vào trận (Bạch Hổ).</summary>
        public static class Battle
        {
            public const string RoarName = "Bạch Hổ";
        }
    }
}
