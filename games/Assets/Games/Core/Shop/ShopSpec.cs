using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Shop
{
    /// <summary>
    /// Cửa hàng NPC, <c>com.g.e.sqhr</c> 1.1.2 (1.2.0: <c>com.g.e.sqhw</c>), hộp số lượng <c>com.g.e.sqhz</c>; đo bằng giả lập JNI
    /// (captures/evidence-shop-0212/README.md). Lời và số không phụ thuộc Unity; vị trí ở <c>HudShopSpec</c>.
    /// </summary>
    public static class ShopSpec
    {
        /// <summary>Chữ mặc định của bảng tên (<c>sqiu(draw-title-bg, 240, 24)</c> trong <c>sqhr.a1</c>), trước khi có tên bảng.</summary>
        public static string DefaultTitle => L.T("shop.window.title");

        /// <summary>Chữ của ô thông tin khi chưa chọn món (<c>com.g.t.sqcn</c>).</summary>
        public static string Placeholder => L.T("shop.window.placeholder");

        /// <summary>Nút mua (<c>com.g.t.sqff</c>, <c>sqhr.c3</c>).</summary>
        public static string Buy => L.T("shop.button.buy");

        /// <summary>Hộp số lượng (<c>sqhz.a1</c>): tiêu đề "Mua " + tên món, nút Mua / Hủy, lời sai số lượng.</summary>
        public static string AskPrefix => L.T("shop.ask.prefix");
        public static string Cancel => L.T("common.button.cancel");
        public static string Total => L.T("shop.ask.total");
        public static string BadQuantity => L.T("common.error.bad_quantity");

        /// <summary>Số mặc định của ô số lượng (<c>sqhz</c>: <c>setText("1")</c>).</summary>
        public const int DefaultQuantity = 1;

        /// <summary>Lời khi hết lượt mua tuần (<c>sqhr.i17</c>: <c>com.mh.s.sqv.a/b(sqq)</c>; 1.2.0 <c>sqhw.i17</c>, <c>com.mh.t.sqaa.c</c>).</summary>
        public static string WeeklyLimit => L.T("shop.error.weekly_limit");

        /// <summary>Chữ của ô hết lượt tuần (<c>com.mh.t.sqaa.b</c> = "Hết", đỏ).</summary>
        public static string SoldOut => L.T("shop.cell.sold_out");

        /// <summary>
        /// Hai dòng ô thông tin của dòng có giới hạn tuần: "Còn mua tuần này: " (<c>com.mh.t.sqaa.d(sqt)</c>) và "Làm mới lượt
        /// mua: sáng thứ Hai" (trường tĩnh <c>sqaa.d</c>, vẽ ở <c>com.g.a.sqm.a2</c>).
        /// </summary>
        public static string WeeklyLeft => L.T("shop.info.weekly_left");
        public static string WeeklyReset => L.T("shop.info.weekly_reset");

        /// <summary>Giây hộp chờ của lần mua (<c>sqhr.a18</c>: <c>sqjk…a(10)</c>, rồi <c>a(Runnable)</c> khi hết giờ).</summary>
        public const float BuyWaitSeconds = 10f;

        /// <summary>Dòng thông tin (<c>com.g.a.sql</c>).</summary>
        public static string Level => L.T("shop.info.level");
        public static string Durability => L.T("shop.info.durability");
        public static string Price => L.T("shop.info.price");
        public static string ElementRandom => L.T("shop.info.element_random");
        public static string Element => L.T("shop.info.element");

        /// <summary>
        /// Tên bảng của game gốc theo mã cửa hàng 0–13 (tên trong <c>s2c/1190</c>, J1; docs/app/events/15-shops.md): bảng tên
        /// của cửa sổ là tên này, không phải dòng menu. Mã 5, 13: "Nhẫn" ở bản alpha, "Trang sức" từ open beta (đo 03/12). Bản làm lại
        /// không còn cửa hàng 7, 9–13 (game gốc bán bằng một loại tiền khoá đã bỏ); các ô đó giữ chỗ để chỉ số vẫn là mã cửa hàng.
        /// </summary>
        public static readonly IReadOnlyList<string> Titles =
        new TextList(
            "shop.title.vu_khi", "shop.title.non_nam", "shop.title.non_nu", "shop.title.giap_nam", "shop.title.giap_nu",
            "shop.title.trang_suc", "shop.title.vat_pham", "shop.title.vu_khi", "shop.title.vat_pham", "shop.title.non_nam",
            "shop.title.non_nu", "shop.title.giap_nam", "shop.title.giap_nu", "shop.title.trang_suc");
    }
}
