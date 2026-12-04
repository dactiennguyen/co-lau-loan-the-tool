using System.Collections.Generic;

namespace Games.Core.Shop
{
    /// <summary>
    /// Cửa hàng NPC, <c>com.g.e.sqhr</c> 1.1.2 (1.2.0: <c>com.g.e.sqhw</c>), hộp số lượng <c>com.g.e.sqhz</c>; đo bằng giả lập JNI
    /// (captures/evidence-shop-0212/README.md). Lời và số không phụ thuộc Unity; vị trí ở <c>HudShopSpec</c>.
    /// </summary>
    public static class ShopSpec
    {
        /// <summary>Chữ mặc định của bảng tên (<c>sqiu(draw-title-bg, 240, 24)</c> trong <c>sqhr.a1</c>), trước khi có tên bảng.</summary>
        public const string DefaultTitle = "Cửa hàng";

        /// <summary>Chữ của ô thông tin khi chưa chọn món (<c>com.g.t.sqcn</c>).</summary>
        public const string Placeholder = "Chọn vật phẩm để xem thông tin.";

        /// <summary>Nút mua (<c>com.g.t.sqff</c>, <c>sqhr.c3</c>).</summary>
        public const string Buy = "Mua";

        /// <summary>Hộp số lượng (<c>sqhz.a1</c>): tiêu đề "Mua " + tên món, nút Mua / Hủy, lời sai số lượng.</summary>
        public const string AskPrefix = "Mua ", Cancel = "Hủy", Total = "Tổng: ", BadQuantity = "Số lượng không chính xác!";

        /// <summary>Số mặc định của ô số lượng (<c>sqhz</c>: <c>setText("1")</c>).</summary>
        public const int DefaultQuantity = 1;

        /// <summary>Lời khi hết lượt mua tuần (<c>sqhr.i17</c>: <c>com.mh.s.sqv.a/b(sqq)</c>). Server của bản làm lại không giới hạn tuần.</summary>
        public const string WeeklyLimit = "Đã hết lượt mua tuần này";

        /// <summary>Giây hộp chờ của lần mua (<c>sqhr.a18</c>: <c>sqjk…a(10)</c>, rồi <c>a(Runnable)</c> khi hết giờ).</summary>
        public const float BuyWaitSeconds = 10f;

        /// <summary>Dòng thông tin (<c>com.g.a.sql</c>).</summary>
        public const string Level = "Yêu cầu cấp: ", Durability = "Độ bền: ", Price = "Giá mua: ", ElementRandom = "Hệ: Ngẫu nhiên", Element = "Hệ: ";

        /// <summary>
        /// Tên bảng của game gốc theo mã cửa hàng 0–13 (tên trong <c>s2c/1190</c>, J1; docs/app/events/15-shops.md): bảng tên
        /// của cửa sổ là tên này, không phải dòng menu. Mã 5, 13: "Nhẫn" ở bản alpha, "Trang sức" từ open beta (đo 03/12).
        /// </summary>
        public static readonly IReadOnlyList<string> Titles =
        new string[] {
            "Vũ Khí", "Nón Nam", "Nón Nữ", "Giáp Nam", "Giáp Nữ", "Trang sức", "Vật Phẩm", "Vũ Khí", "Vật Phẩm",
            "Nón Nam", "Nón Nữ", "Giáp Nam", "Giáp Nữ", "Trang sức",
        };
    }
}
