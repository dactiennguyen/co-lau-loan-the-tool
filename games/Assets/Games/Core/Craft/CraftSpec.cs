using System.Collections.Generic;
using Games.Core.Smith;

namespace Games.Core.Craft
{
    /// <summary>
    /// Chế tạo ở Pháp sư (NPC 161) của game gốc 1.1.2. Cửa sổ là <c>com.g.e.sqad</c> (như Luyện đá) mở bằng <c>s2c/99</c> →
    /// <c>com.d.sqk.a(tiêu đề, lời, n)</c> 0x2447ff0 → <c>sqam.run</c> 0x2413270 → <c>sqad.a(S,S,I)</c> 0x28a284c: lưới <c>sqj</c> n ô
    /// (trang bị 2, cánh và Băng Kiếm 5 từ bản cập nhật CR1), chữ = lời. Chữ và menu đo trên game gốc (captures o1-2026-11-01,
    /// captures/cr1-2026-12-03, docs/app/events/16-upgrade.md#chế-tạo-sau-cập-nhật-cr1).
    /// REA: captures/evidence-craft-0312/README.md.
    /// </summary>
    public static class CraftSpec
    {
        /// <summary>Số ô nguyên liệu (<c>s2c/99</c> n, đo CR1): "abcd1001" trang bị 2, "abcd1006" cánh 5, "abcd1007" Băng Kiếm 5.</summary>
        public const int GearSlots = 2, WingsSlots = 5, IceSwordSlots = 5;

        /// <summary>Tiêu đề cửa sổ (chuỗi thứ ba của <c>s2c/99</c>).</summary>
        public const string TitleGear = "Chế tạo trang bị", TitleWings = "Chế tạo cánh", TitleIceSword = "Chế tạo Băng Kiếm";

        /// <summary>
        /// Nhãn menu của server (game-server data/world.toml, Pháp sư → Chế tạo; đo CR1). Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục mở cửa sổ
        /// Pháp sư 2 ô (<see cref="SmithSpec.MenuReelement"/>); Linh thú bản làm lại chưa có nên không hiện; dòng Đổi Băng Tâm lấy bình rỗng
        /// không còn ở menu này từ CR1.
        /// </summary>
        public const string MenuRoot = "Chế tạo", MenuWings = "Chế tạo cánh", MenuGear = "Chế tạo trang bị", MenuIceSword = "Chế Băng Kiếm";

        /// <summary>Lời của menu Chế tạo trang bị ("Cậu muốn chế tạo món gì?") và sáu loại (đo CR1).</summary>
        public const string GearAsk = "Cậu muốn chế tạo món gì?";
        public static readonly IReadOnlyList<string> GearTypes = new string[] { "Nón", "Áo", "Vũ khí", "Nhẫn", "Giày", "Dây chuyền" };

        /// <summary>
        /// Lời menu một loại (đo CR1): "Chế tạo Nhẫn cần:" rồi mỗi bậc một dòng "Bậc I: Quặng Bậc 1 x24, Linh Thạch Bậc 1 x24, 2.140 Xu khóa
        /// hoặc Xu", Bậc II, III "… Xu", dòng cuối <see cref="LockedXuNote"/>.
        /// </summary>
        public const string TierAskPrefix = "Chế tạo ", TierAskSuffix = " cần:";

        /// <summary>Tên tiền của phí Bậc I (menu "1.710 Xu khóa hoặc Xu", cửa sổ "Xu khóa hoặc Xu: 1.710") và Bậc II, III ("Xu").</summary>
        public const string XuOrLocked = "Xu khóa hoặc Xu", Xu = "Xu";

        /// <summary>Dòng cuối lời menu một loại (đo CR1).</summary>
        public const string LockedXuNote = "Dùng Xu khóa thì trang bị chế ra khoá giao dịch";

        /// <summary>Nút bậc: "Bậc I (Lv 21)".</summary>
        public const string TierLevelPrefix = " (Lv ", TierLevelSuffix = ")";

        /// <summary>Dòng cuối cố định của lời cửa sổ cánh và Băng Kiếm (đo CR1; server game gốc gửi, CraftList của server này không có).</summary>
        public const string WingsFail = "Thất bại mất 1 mảnh + 50 Kim Thạch + 50 Huyết Thạch";
        public const string WingsLock = "Kim, Huyết khoá dùng trước, có dùng thì cánh khoá giao dịch";
        public const string IceSwordNote = "Kim, Huyết khoá dùng trước, có dùng thì Băng Kiếm khoá giao dịch";

        /// <summary>
        /// Đặt thêm một chồng nguyên liệu đã đủ số (đo CR1, <c>s2c/0</c>): dòng này rồi xuống dòng và chữ cửa sổ, "Đã đủ nguyên liệu cần
        /// thiết\nNón Bậc II\nDa Bậc 2: 999/24\n…".
        /// </summary>
        public const string Enough = "Đã đủ nguyên liệu cần thiết";

        /// <summary>Đặt Băng Tâm khi thiếu (đo CR1, <c>s2c/1256</c>): "Cần 20 Băng Tâm (đang có 2)".</summary>
        public static string IceLack(int need, string? name, long have) => $"Cần {need} {name} (đang có {have})";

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
