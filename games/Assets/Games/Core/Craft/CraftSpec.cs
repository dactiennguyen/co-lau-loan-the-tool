using System.Collections.Generic;
using Games.Core.Text;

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
        /// <summary>Nút làm việc (project đặt; game gốc "Kết hợp" như Luyện đá).</summary>
        public static string Start => L.T("craft.button.start");

        /// <summary>Số ô nguyên liệu (<c>s2c/99</c> n, đo CR1): "abcd1001" trang bị 2, "abcd1006" cánh 5, "abcd1007" Băng Kiếm 5.</summary>
        public const int GearSlots = 2, WingsSlots = 5, IceSwordSlots = 5;

        /// <summary>Băng Tâm (món 21): lời "Cần N Băng Tâm" của Băng Kiếm tìm theo mã, không theo thứ tự nguyên liệu server gửi.</summary>
        public const int IceHeart = 21;

        /// <summary>Tiêu đề cửa sổ (chuỗi thứ ba của <c>s2c/99</c>).</summary>
        public static string TitleGear => L.T("craft.title.gear");
        public static string TitleWings => L.T("craft.title.wings");
        public static string TitleIceSword => L.T("craft.title.ice_sword");

        /// <summary>
        /// Nhãn menu của server (game-server data/world.toml, Pháp sư → Chế tạo; đo CR1). Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục mở cửa sổ
        /// Pháp sư 2 ô (Thợ rèn, <c>SmithSpec.MenuReelement</c>); Linh thú bản làm lại chưa có nên không hiện; dòng Đổi Băng Tâm lấy bình rỗng
        /// không còn ở menu này từ CR1.
        /// </summary>
        public const string MenuRoot = ServerTextSpec.Craft.MenuRoot, MenuWings = ServerTextSpec.Craft.MenuWings, MenuGear = ServerTextSpec.Craft.MenuGear,
            MenuIceSword = ServerTextSpec.Craft.MenuIceSword;

        /// <summary>Lời của menu Chế tạo trang bị ("Cậu muốn chế tạo món gì?") và sáu loại (đo CR1).</summary>
        public static string GearAsk => L.T("craft.menu.gear_ask");
        public static readonly IReadOnlyList<string> GearTypes = ServerTextSpec.Craft.GearTypes;

        /// <summary>
        /// Lời menu một loại (đo CR1): "Chế tạo Nhẫn cần:" rồi mỗi bậc một dòng "Bậc I: Quặng Bậc 1 x24, Linh Thạch Bậc 1 x24, 2.140 Xu".
        /// </summary>
        public static string TierAskPrefix => L.T("craft.menu.tier_ask_prefix");
        public static string TierAskSuffix => L.T("craft.menu.tier_ask_suffix");

        /// <summary>Tên tiền của phí mọi bậc (menu "1.710 Xu", cửa sổ "Xu: 1.710").</summary>
        public static string Xu => L.T("common.currency.xu");

        /// <summary>Nút bậc: "Bậc I (Lv 21)".</summary>
        public const string TierLevelPrefix = " (Lv ", TierLevelSuffix = ")";

        /// <summary>Dòng cuối cố định của lời cửa sổ cánh và Băng Kiếm (đo CR1; server game gốc gửi, CraftList của server này không có).</summary>
        public static string WingsFail => L.T("craft.note.wings_fail");
        public static string WingsLock => L.T("craft.note.wings_lock");
        public static string IceSwordNote => L.T("craft.note.ice_sword");

        /// <summary>
        /// Đặt thêm một chồng nguyên liệu đã đủ số (đo CR1, <c>s2c/0</c>): dòng này rồi xuống dòng và chữ cửa sổ, "Đã đủ nguyên liệu cần
        /// thiết\nNón Bậc II\nDa Bậc 2: 999/24\n…".
        /// </summary>
        public static string Enough => L.T("craft.error.enough");

        /// <summary>Đặt Băng Tâm khi thiếu (đo CR1, <c>s2c/1256</c>): "Cần 20 Băng Tâm (đang có 2)".</summary>
        public static string IceLack(int need, string? name, long have) => L.F("craft.error.ice_lack", ("need", need), ("name", name), ("have", have));

        /// <summary>Kết quả trong bảng chữ (<c>com.d.sqk.a(B, Array)</c> 0x2458f84 → <c>squ</c>): chung với Luyện đá, không theo tiêu đề.</summary>
        public static string Ok => L.T("craft.result.ok");
        public static string Fail => L.T("craft.result.fail");

        /// <summary>Dòng cuối bảng chữ khi đủ nguyên liệu và phí: còn chế được mấy lần.</summary>
        public static string Times(long n) => L.F("craft.bench.times", ("n", n));

        /// <summary>Chữ băng giữa màn khi chế ra phẩm chất cao: "Sử Thi!".</summary>
        public static string QualityCheer(Common.Quality q) => L.F("craft.result.quality", ("quality", Items.ItemSpec.Quality.Names[(int)q]));

        /// <summary>Phẩm chất từ mức này có băng giữa màn.</summary>
        public const Common.Quality CheerFrom = Common.Quality.Precious;

        /// <summary>Nút của bảng chi tiết món vừa chế (chủ game đặt 16/12; game gốc không hiện món): chế luôn món nữa, hay đóng bảng.</summary>
        public static string Again => L.T("craft.result.again");
        public static string CloseMade => L.T("common.button.close");

        /// <summary>Lời từ chối của server game gốc khi đặt món (docs/app/events/16-upgrade.md#từ-chối).</summary>
        public static string AlreadyPicked => L.T("craft.error.already_picked");
        public static string NotSuitable => L.T("craft.error.not_suitable");

        /// <summary>
        /// Server cũ (giao thức dưới <c>Opcodes.RefusedProtocol</c>) từ chối chỉ bằng Notice, nhưng Notice cũng tới vì việc khác (thư
        /// thưởng boss). Notice tới lúc đang chờ chỉ tính là từ chối nếu sau số giây này CraftResult vẫn chưa về (như
        /// <c>RemoteBattleSpec.RejectWaitTicks</c>, 45 tick ≈ 0,75 s). Xoá khi không còn chơi với server cũ.
        /// </summary>
        public const float RejectWait = 0.75f;

        /// <summary>
        /// Hạn an toàn (giây) của một yêu cầu Chế tạo, Pháp sư, Mở hộp đã gửi (<c>PendingRequests</c>): server từ giao thức
        /// <c>Opcodes.RefusedProtocol</c> luôn trả kết quả hay Refused, nên quá hạn này mà không có gì về thì thôi chờ và báo
        /// <see cref="NoAnswer"/>. Bằng hạn chờ server của Ghép nhiều, Ghép nhanh (<c>SmithSpec.RingQuick.ReplyTimeoutSeconds</c>) và
        /// hộp chờ của nút Mở (10 s của game gốc). Không đặt ngắn hơn: thôi chờ lúc mạng đứng thì người chơi bấm lại và cả hai lần
        /// gửi cùng tới server khi mạng thông.
        /// </summary>
        public const float AnswerWait = 10f;

        /// <summary>Quá <see cref="AnswerWait"/> mà server không trả lời.</summary>
        public static string NoAnswer => L.T("common.error.timeout");

        /// <summary>Mất kết nối lúc đang chờ trả lời.</summary>
        public static string Lost => L.T("common.error.lost_connection");
    }
}
