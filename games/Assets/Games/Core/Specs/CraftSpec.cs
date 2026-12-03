namespace Games.Core.Specs
{
    /// <summary>
    /// Chế tạo ở Pháp sư (NPC 161) của game gốc 1.1.2. Cửa sổ là <c>com.g.e.sqad</c> (như Luyện đá) mở bằng <c>s2c/99</c> →
    /// <c>com.d.sqk.a(tiêu đề, lời, n)</c> 0x2447ff0 → <c>sqam.run</c> 0x2413270 → <c>sqad.a(S,S,I)</c> 0x28a284c: lưới <c>sqj</c> n ô
    /// (trang bị 2, cánh và Băng Kiếm 3), chữ = lời. Chữ và menu đo trên game gốc (captures o1-2026-11-01, docs/app/events/16-upgrade.md#chế-tạo).
    /// REA: captures/evidence-craft-0312/README.md.
    /// </summary>
    public static class CraftSpec
    {
        /// <summary>Số ô nguyên liệu (<c>s2c/99</c> n): "abcd1001" trang bị 2, "abcd1006" cánh 3, "abcd1007" Băng Kiếm 3.</summary>
        public const int GearSlots = 2, WingsSlots = 3, IceSwordSlots = 3;

        /// <summary>Tiêu đề cửa sổ (chuỗi thứ ba của <c>s2c/99</c>).</summary>
        public const string TitleGear = "Chế tạo trang bị", TitleWings = "Chế tạo cánh", TitleIceSword = "Chế tạo Băng Kiếm";

        /// <summary>Nhãn menu của server (game-server data/world.toml, Pháp sư → Chế tạo; đo J3, O1).</summary>
        public const string MenuRoot = "Chế tạo", MenuWings = "Chế tạo cánh", MenuGear = "Chế tạo trang bị", MenuIceSword = "Chế Băng Kiếm",
            MenuExchange = "Đổi Băng Tâm lấy bình rỗng";

        /// <summary>Lời của menu Chế tạo trang bị ("Cậu muốn chế tạo món gì?") và bốn loại.</summary>
        public const string GearAsk = "Cậu muốn chế tạo món gì?";
        public static readonly string[] GearTypes = { "Nón", "Áo", "Vũ khí", "Nhẫn" };

        /// <summary>Lời menu một loại: "Chế tạo Nhẫn cần:" rồi mỗi bậc một dòng "Bậc I: Quặng Bậc 1 x24, Linh Thạch Bậc 1 x24, 2.400 Xu".</summary>
        public const string TierAskPrefix = "Chế tạo ", TierAskSuffix = " cần:";

        /// <summary>Nút bậc: "Bậc I (Lv 21)".</summary>
        public const string TierLevelPrefix = " (Lv ", TierLevelSuffix = ")";

        /// <summary>Menu đổi Băng Tâm: "Đổi 8 Băng Tâm lấy 1 Bình Huyết Linh (Rỗng). Bạn đang có 8 Băng Tâm." và ba nút đổi 1, 5, hết (0).</summary>
        public static readonly string[] ExchangeRows = { "Đổi 1 bình", "Đổi 5 bình", "Đổi hết" };
        public static readonly int[] ExchangeTimes = { 1, 5, 0 };

        /// <summary>Dòng cuối cố định của lời cửa sổ cánh và Băng Kiếm (server game gốc gửi; CraftList của server này không có).</summary>
        public const string WingsFail = "Thất bại mất 1 mảnh + 50 Kim Thạch + 50 Huyết Thạch";
        public const string IceSwordNote = "Mỗi loại cần đủ số trong một ô, mặc Băng Kiếm vào thì khoá giao dịch";

        /// <summary>Kết quả trong bảng chữ (<c>com.d.sqk.a(B, Array)</c> 0x2458f84 → <c>squ</c>): chung với Luyện đá, không theo tiêu đề.</summary>
        public const string Ok = "|2|Kết hợp thành công", Fail = "|1|Kết hợp thất bại";

        /// <summary>Lời từ chối của server game gốc khi đặt món (docs/app/events/16-upgrade.md#từ-chối).</summary>
        public const string AlreadyPicked = "Vật phẩm này đã được chọn rồi", NotSuitable = "Vật phẩm không phù hợp";

        /// <summary>
        /// Server từ chối chỉ bằng Notice, nhưng Notice cũng tới vì việc khác (thư thưởng boss). Notice tới lúc đang chờ chỉ tính là từ
        /// chối nếu sau số giây này CraftResult vẫn chưa về (như <c>RemoteBattleSpec.RejectWaitTicks</c>, 45 tick ≈ 0,75 s).
        /// </summary>
        public const float RejectWait = 0.75f;
    }
}
