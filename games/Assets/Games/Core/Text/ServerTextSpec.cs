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
            /// <summary>Lời NPC và nút gốc Nâng cấp (tên ô gộp hai dòng [Thường], [Cẩn thận]; menu Offline chép lại đúng cây nút của server, <c>SmithNpcMenu.Root</c>).</summary>
            public const string Greeting = "Cậu muốn ta giúp việc gì.";
            public const string MenuUpgradeRoot = "Nâng cấp";
            public static readonly IReadOnlyList<string> MenuUpgrade = new string[] { "Nâng cấp [Thường]", "Nâng cấp [Cẩn thận]", "Chuyển hoá trang bị" };
            /// <summary>Dòng lá mở cửa sổ Luyện đá (game gốc có hai dòng con theo loại tiền trả phí; bản làm lại chỉ một kiểu).</summary>
            public const string MenuFuse = "Luyện đá";
            public const string MenuSplit = "Tách đá";
            public const string MenuCharm = "Ghép bùa";
            public const string MenuReelement = "Đổi hệ trang bị", MenuRingMerge = "Ghép Nhẫn Luyện Ngục";
            /// <summary>Nhóm Trang bị (Nâng sao, Chuyển hoá, Đổi hệ, Tách đá) và Linh thú &amp; cánh (Khai Linh, Tẩy Linh, Phóng sinh, Tẩy cánh).</summary>
            public const string MenuGearRoot = "Trang bị", MenuPetRoot = "Linh thú & cánh";
            public static readonly IReadOnlyList<string> MenuSpiritJobs = new string[] { "Khai Linh", "Tẩy Linh", "Phóng sinh" };
            public const string MenuGearWash = "Tẩy cánh, cải trang";
            /// <summary>Nút gốc Bảo thạch và các nút lá (docs/remake/bao-thach-impl.md mục 4): chữ y hệt menu NPC 161 trong world.toml của server (giao thức 21); app bắt nút lá, nút gốc gửi server để lấy menu con.</summary>
            public const string MenuGemRoot = "Bảo thạch";
            public const string MenuSocket = "Đục lỗ", MenuInlay = "Khảm bảo thạch", MenuUnsocket = "Gỡ bảo thạch", MenuStarUp = "Nâng sao", MenuGemCraft = "Chế Tạo Bảo Thạch",
                MenuGemFuse = "Dung hợp bảo thạch";
        }

        /// <summary>
        /// Nút của hộp thoại NPC (<c>[[npc.menu]]</c> trong game-server/data/world.toml), nhãn viết trên một dòng: icon và tên gọn trên ô
        /// (game-server/docs/rules/npc-menu.md#hộp-thoại-của-app). Nhãn không có trong bảng thì vẽ nút chữ.
        /// </summary>
        public static class NpcMenu
        {
            /// <summary>Dòng đóng hộp thoại: app có nút X nên không vẽ.</summary>
            public const string Close = "Đóng";

            /// <summary>Đuôi loại tiền của các cửa hàng bán bằng Xu: bỏ trên tên ô.</summary>
            public const string XuSuffix = " [Xu]";

            /// <summary>Các dòng rời một nơi ("Rời doanh trại", "Rời Đấu Trường"…) dùng chung một icon.</summary>
            public const string LeavePrefix = "Rời ", LeaveIcon = "unclassified/i-logout";

            /// <summary>Tên gọn trên ô: bảng tên của nhóm đã nói "Trang bị", "Bảo thạch" nên ô không nhắc lại.</summary>
            public static readonly IReadOnlyDictionary<string, string> Captions = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Cửa hàng [Kim]"] = "Cửa hàng Kim", ["Chuyển hoá trang bị"] = "Chuyển hoá", ["Đổi hệ trang bị"] = "Đổi hệ", ["Khảm bảo thạch"] = "Khảm",
                ["Gỡ bảo thạch"] = "Gỡ", ["Chế Tạo Bảo Thạch"] = "Chế tạo", ["Dung hợp bảo thạch"] = "Dung hợp",
                // Tên dài: chọn sẵn chỗ xuống dòng, kẻo hàng dưới còn một chữ.
                ["Chế tạo trang bị"] = "Chế tạo\ntrang bị", ["Tẩy cánh, cải trang"] = "Tẩy cánh,\ncải trang", ["Nhiệm vụ hàng ngày"] = "Nhiệm vụ\nhàng ngày",
                ["Điểm năng động"] = "Điểm\nnăng động",
            };

            /// <summary>Nhãn → hình có sẵn của game: icon món trong túi (<c>items/iN</c>, có sẵn thẻ) hay ảnh HudArt (đặt lên thẻ trống). <c>ui/npc_*</c> là ghép từ
            /// các hình đó hoặc vẽ mới (design/icon-art/npc_menu.py).</summary>
            public static readonly IReadOnlyDictionary<string, string> Icons = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                // Pháp sư.
                ["Nâng cấp"] = "unclassified/i-forge", ["Nâng cấp [Thường]"] = "unclassified/i-forge",
                ["Nâng cấp [Cẩn thận]"] = "unclassified/i-forge", ["Luyện đá"] = "ui/npc_fuse", ["Chế tạo"] = "ui/x1/icon_quick_feature",
                ["Trang bị"] = "ui/npc_gear", ["Bảo thạch"] = "unclassified/i-setting", ["Linh thú & cánh"] = "ui/npc_pet",
                ["Linh thú"] = "ui/npc_pet", ["Nâng sao"] = "items/i474", ["Chuyển hoá trang bị"] = "ui/npc_transmute",
                ["Đổi hệ trang bị"] = "ui/npc_element", ["Tách đá"] = "ui/npc_split", ["Chế tạo trang bị"] = "ui/npc_craft_gear",
                ["Chế tạo cánh"] = "items/i163", ["Chế Băng Kiếm"] = "ui/npc_ice_sword", ["Ghép Nhẫn Luyện Ngục"] = "ui/npc_ring_merge",
                ["Ghép bùa"] = "items/i38", ["Đục lỗ"] = "items/i471", ["Khảm bảo thạch"] = "ui/npc_inlay", ["Gỡ bảo thạch"] = "ui/npc_unsocket",
                ["Chế Tạo Bảo Thạch"] = "ui/npc_gem_craft", ["Dung hợp bảo thạch"] = "ui/npc_gem_fuse", ["Khai Linh"] = "items/i316",
                ["Tẩy Linh"] = "items/i317", ["Phóng sinh"] = "ui/npc_spirit_free", ["Tẩy cánh, cải trang"] = "items/i449", ["Nón"] = "ui/npc_hat",
                ["Áo"] = "ui/npc_coat", ["Vũ khí"] = "ui/npc_weapon", ["Nhẫn"] = "ui/npc_ring", ["Giày"] = "ui/npc_shoes", ["Dây chuyền"] = "ui/npc_necklace",
                // Cửa hàng, Chợ trời, Hương Lão.
                ["Nón Nam [Xu]"] = "ui/npc_hat_m", ["Nón Nữ [Xu]"] = "ui/npc_hat_f", ["Giáp Nam [Xu]"] = "ui/npc_coat_m", ["Giáp Nữ [Xu]"] = "ui/npc_coat_f",
                ["Trang sức [Xu]"] = "ui/npc_jewel", ["Giáp"] = "ui/npc_coat_m", ["Trang sức"] = "ui/npc_jewel", ["Vũ khí [Xu]"] = "ui/npc_weapon", ["Dược phẩm"] = "items/i0",
                ["Cửa hàng [Kim]"] = "unclassified/i-topup-chest", ["Chợ trời"] = "unclassified/i-market", ["Bán vật phẩm"] = "ui/gift_ic_mua_chung",
                ["Đang bán"] = "unclassified/mk_tab_listing", ["Kho đồ"] = "unclassified/i-chest-1", ["Nhiệm vụ hàng ngày"] = "ui/gift_ic_diem_danh",
                ["Điểm năng động"] = "unclassified/i-title-badge", ["Đổi Kim"] = "ui/npc_exchange",
                // Sứ quân, Đấu Trường.
                ["Vào doanh trại"] = "ui/sq_stage_gate", ["Vào Đấu Trường"] = "unclassified/i-loidai", ["Vào Tranh Bá"] = "ui/sq_banner_5",
                ["Vào Công thành"] = "ui/sq_stage_lair", ["Tiễu phỉ"] = "ui/sq_act_raid", ["Phỉ tướng"] = "ui/sq_act_boss",
                ["Vào ải"] = "ui/sq_stage_gate", ["Binh pháp"] = "unclassified/i-book", ["Quân nhu"] = "ui/sq_tech_3",
                ["Báo danh"] = "unclassified/i-task", ["Điểm của tôi"] = "unclassified/i-title-badge", ["Danh sách trận đấu"] = "ui/ic_action_watch",
                ["Vượt Tháp"] = "ui/npc_tower",
                ["Luật"] = "ui/x1/icon_menu_guide", ["Luật và Thưởng"] = "ui/x1/icon_menu_guide", ["Thưởng"] = "unclassified/icon10",
                ["Cửa hàng Lôi Đài"] = "items/i331", ["Mã quà tặng"] = "unclassified/i-giftcode", ["Bảng xếp hạng"] = "unclassified/i-rank",
            };
        }

        public static class Market
        {
            /// <summary>Nút của người giữ chợ (Ngọc Nga) mở Chợ trời, xếp theo tab của cửa sổ: Mua, Bán, Đang bán.</summary>
            public static readonly IReadOnlyList<string> MenuTabs = new[] { "Chợ trời", "Bán vật phẩm", "Đang bán" };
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

            /// <summary>Mẫu tăng chỉ số: <see cref="BuffHead"/> + tên chỉ số (đã escape) + <see cref="BuffTail"/>. Nhóm 2 là "%" khi tăng theo
            /// % chỉ số gốc (Kim Cang Hộ Thể từ 30/12: "Tăng 25% lực phòng thủ…"), rỗng khi cộng thẳng.</summary>
            public const string BuffHead = "Tăng ([0-9]+)(%?)", BuffTail = ".* ([0-9]+) lượt";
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
