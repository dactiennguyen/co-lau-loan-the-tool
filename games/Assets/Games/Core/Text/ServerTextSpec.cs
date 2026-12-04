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
        /// <summary>Nút menu Pháp sư (NPC 161) mở cửa sổ (game-server data/world.toml, menu đo J1, CR1).</summary>
        public static class Smith
        {
            public static readonly IReadOnlyList<string> MenuUpgrade = new string[] { "Nâng cấp [Thường]", "Nâng cấp [Cẩn thận]", "Chuyển hoá trang bị" };
            public static readonly IReadOnlyList<string> MenuFuse = new string[] { "Luyện đá [Xu khóa]", "Luyện đá [Xu]" };
            public const string MenuSplit = "Tách đá";
            public const string MenuReelement = "Đổi hệ trang bị", MenuRingMerge = "Ghép Nhẫn Luyện Ngục";
            public const string MenuSpirit = "Linh thú";
            public static readonly IReadOnlyList<string> MenuSpiritJobs = new string[] { "Khai Linh", "Tẩy Linh", "Phóng sinh" };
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

        /// <summary>Mô tả kỹ năng của bảng kỹ năng (server): câu báo giữ lượt.</summary>
        public static class Skill
        {
            public const string KeepTurn = "Được đi tiếp";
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
