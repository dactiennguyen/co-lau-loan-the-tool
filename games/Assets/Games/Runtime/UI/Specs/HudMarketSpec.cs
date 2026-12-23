using System.Collections.Generic;
using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#bảo-các-cửa-sổ-chợ-trời
    public static class HudMarketSpec
    {
        public static readonly Rect Box = new Rect(87, 19, 894, 456);

        public static readonly string[] TabIcons = { "unclassified/mk_tab_buy", "unclassified/mk_tab_sell", "unclassified/mk_tab_listing" };
        public static readonly float[] TabW = { 116, 116, 125 };
        public const float TabX = 20, TabStep = 118, TabY = 46, TabH = 32, TabIconSize = 26;

        // docs/app/hud-windows.md#bảo-các-cửa-sổ-chợ-trời
        public static class Money
        {
            // Game gốc: ba ô rộng 159,5 ở x 18, 187,7, 358 (dải 18…517,5). Bản làm lại chỉ có Xu và Kim: hai ô chia đều dải đó.
            public const float XuX = 18, Gap = 10.2f, StripRight = 517.5f;
            public const float W = (StripRight - XuX - Gap) / 2, GoldX = XuX + W + Gap;
            public const float Y = 407.5f, H = 31;
            public static readonly Rect Icon = new Rect(6, 4.5f, 23, 22);
            public const float ValueSize = 16;
            public static readonly Rect Value = new Rect(31, 0, W - 34.5f, 31);
        }

        // docs/app/hud-windows.md#chợ-trời-đọc-bằng-walkall-3011-lượt-2
        public static class Chips
        {
            public const float FontSize = 14;
            public static readonly Rect Row = new Rect(20, 85, 854, 28);
            public const float ChipW = 120, Step = 122;
        }

        // Ô tìm theo tên, nút lọc tiền (18/12) và nút xếp theo giá ở phần trống bên phải hàng tab, chỉ ở tab Mua. Game gốc không có
        // (yêu cầu người dùng 03/12): vị trí, cỡ là đề xuất của project, cùng hàng (TabY, TabH) với tab; nút xếp chạm mép phải của danh sách (20 + 854).
        // docs/app/hud-windows.md#tìm-và-xếp-khác-game-gốc
        public static class Search
        {
            public static readonly Rect Field = new Rect(390, TabY, 196, TabH);
            public static readonly Rect Find = new Rect(592, TabY, 66, TabH);
            public static readonly Rect Currency = new Rect(664, TabY, 96, TabH);
            public static readonly Rect Sort = new Rect(766, TabY, 108, TabH);
            public const float ButtonSize = 15;
        }

        public const float BuyTop = 118, BuyH = 230;
        public const float SellingTop = 80, SellingH = 268;

        // docs/app/hud-windows.md#chợ-trời-đọc-bằng-walkall-3011-lượt-2
        public static class Pages
        {
            public const float NumberSize = 16;
            public static readonly Rect Number = new Rect(317, 361, 260, 30);
            public const string Arrow = "unclassified/arrow";
            public static readonly Rect Prev = new Rect(363.3f, 363.5f, 22, 25);
            public static readonly Rect Next = new Rect(502.7f, 363.5f, 22, 25);
            public static readonly Rect Refresh = new Rect(734, 355, 140, 42);
        }

        // docs/app/hud-windows.md#chợ-trời-đọc-bằng-walkall-3011-lượt-2
        public static class Sell
        {
            public const float PromptSize = 14;
            public static readonly Rect Prompt = new Rect(20, 80, 267, 26);
            public static readonly Rect Bag = new Rect(20, 106, 854, 290);
            public const float Cell = 48, Step = 50;
            public const float GridX = 34, GridY = 120, GridW = 826, GridPad = 14, CellGap = 2, GridTopPad = 2;
            public const float GridH = 290 - 2 * GridPad;
            public const int Cols = (int)((GridW - 2 * GridPad + CellGap) / Step);
        }

        // docs/app/hud-windows.md#rao-bán-comgesqee
        public static class SellDialog
        {
            public static string Title => L.T("market.sell.title");
            public static string Quantity => L.T("market.sell.quantity");
            /// <summary>"Giá bán (Xu)" / "Giá bán (Kim)": tên tiền đang chọn (<c>MailMarketText.CurrencyName</c>).</summary>
            public static string Price(string currency) => L.F("market.sell.price", ("currency", currency));
            /// <summary>Nhãn hàng chọn tiền Xu/Kim (khác game gốc, chủ game chọn 13/12; chỉ hiện khi server bật bán bằng Kim).</summary>
            public static string Currency => L.T("market.sell.currency");
            public static string PriceHint => L.T("market.sell.price_hint");
            public const string Minus = "-", Plus = "+";
            public static string Max => L.T("common.text.max");
            public static string Sell => L.T("market.sell.title");
            public static string Cancel => L.T("common.button.cancel");
            public static string Fee => L.T("market.sell.fee");
            public static string FeeMid => L.T("market.sell.fee_mid");
            public static string FeeEnd => L.T("market.sell.fee_end");
            public const float PadX = 20, PadTop = 44, PadBottom = 20, BottomRow = 12;
            public const float ContentW = 364;
            public const float ItemSize = 48, ItemGap = 10, NameW = 306, ItemTop = 14;
            public const float RowTop = 12, RowH = 36, StepW = 40, FieldW = 80, FieldPad = 6, MaxW = 76, MaxPad = 8;
            public const float PriceLabelTop = 12, PriceTop = 4, PriceH = 44;
            public const int PriceMaxLength = 13;
            /// <summary>Hàng chọn tiền (của project): cao như hàng Số lượng, hai nút cạnh nhau bên phải nhãn.</summary>
            public const float CurrencyTop = 12, CurrencyW = 90, CurrencyGap = 8, KimNoteTop = 2;
            public const float FeeTop = 6, NoteTop = 4;
            public const float ButtonsTop = 14, ButtonW = 120, ButtonH = 40, ButtonGap = 12;
            public const float LabelSize = 14, FieldSize = 18, NoteSize = 14, ButtonSize = 16;
            public const float LineScale = 50f / 48f;
            public const uint FeeInk = 0xFF7F00, NoteInk = 0x666666;
        }

        // docs/app/hud-windows.md#bảo-các-cửa-sổ-chợ-trời
        public static class List
        {
            public const float X = 20, W = 854;
            public const int Columns = 2;
            public const float EmptySize = 16;
            public const float LeftX = 18, RightX = 423.6f, Top = 17.5f, Step = 76, CardW = 396, CardH = 66.7f;
            public const float CellX = 9.4f, CellY = 9.4f, CellSize = 48;
            public const float TextSize = 16;
            public static readonly Rect Name = new Rect(63.9f, 5, 220, 22);
            public static readonly Rect Price = new Rect(63.9f, 25, 200, 22);
            public const float XuGap = 1, XuY = 25.5f, XuW = 22, XuH = 21;
            public static readonly Rect Time = new Rect(187, 5, 200, 22);
            public static readonly Rect Withdraw = new Rect(300, 30, 86, 30);
            /// <summary>
            /// Tên người bán ở góc dưới phải thẻ (của project, chủ game chọn 13/12; game gốc chỉ hiện trong khung chi tiết): cùng hàng
            /// giá, canh phải theo mép phải chữ giờ (<see cref="Time"/>), bắt đầu sau đồng tiền + <see cref="SellerGap"/>, dài quá thì cắt "…".
            /// </summary>
            public const float SellerY = 25, SellerH = 22, SellerGap = 8, SellerSize = 14;
            public const string SellerEllipsis = "…";
            public const float ContentPad = 31.5f;
        }

        // docs/remake/portrait-mode.md#cửa-sổ: e.sqdm (1.1.2 com.g.e.sqdi) khi dọc, Frida P-shop.tw.log 03/12 (tab Mua), stage 500 × 1068.
        // Khung 500 × 700 (0, 181); nội dung 460 = sqat.a7 (0x28f637c) kẹp sqdi.f2913a 560 ở stage − 20 − 20; Stack (20, 80) 460 × 560 (nội dung
        // 636 − tab 36 − hàng dưới 40); hàng mục (20, 85); danh sách (20, 118) 460 × 474; "Trang" sqdt (50, 605) 260 × 30, Làm mới (340, 599).
        // Danh sách 1 cột: sqdi.j = 1 khi dọc (sqdi.c 0x2aa7788) → com.g.t.sqar(…, j, 68, 8); thẻ rộng sqau.a(III) (0x36d084c) =
        // (rộng sqar − (cột − 1)·8 − 6) / cột = (417 − 6) / 1 = 411, lề trái 14 + 3 (ảnh máy: thẻ 37…448).
        // Ô tiền khi dọc: sqdi.draw (0x2af5b8c) nhánh h đọc getX/getY/getWidth của bảng w và lề N/O/P rồi gọi com.g.t.sqdn.a(Batch, III)
        // (số nguyên); sqdn.a4 (0x381c0c4) đặt 3 ô ở x, x + w + 10 (0x381cb44), x + 2w + 20 (0x381cbb0), cao sqdn.b = 32. Rộng ô nguyên
        // ⌊(460 − 20) / 3⌋ = 146: ảnh máy P-shop.png mép ô 20 / 166 | 176 / 322 | 332 / 478, đỉnh 654, đáy 686.
        // Cao Stack: hằng sqdi (jadx 1.1.2) 316 ngang / 560 dọc; trong Stack hàng mục 38, hàng trang 40, cách 8, dòng nhắc Bán 26 (cũng hằng sqdi):
        // ngang 316 − 38 − 40 − 8 = 230, 316 − 48 = 268, 316 − 26 = 290 khớp số cũ; dọc Mua 474 (khớp Frida), Đang bán 512, túi 534.
        // Tab Bán / Đang bán khi dọc chưa có ảnh máy; lưới túi rộng 432 → 8 cột theo cùng công thức ngang.
        public static class Portrait
        {
            public const float W = 500, H = 700;
            public const float ContentW = 460, StackH = 560;
            public const float BuyH = StackH - 86, SellingH = StackH - 48;
            public static readonly Rect Number = new Rect(50, 605, 260, 30);
            public static readonly Rect Refresh = new Rect(340, 599, 140, 42);
            public const float MoneyX = 20, MoneyGap = 10, MoneyY = 654, MoneyH = 32;
            public const float MoneyW = (int)(ContentW - MoneyGap) / 2, MoneyStep = MoneyW + MoneyGap;
            public const int Columns = 1;
            public const float CardX = 17, CardW = 411;
            public static readonly Rect Bag = new Rect(20, 106, ContentW, StackH - 26);
            public const float GridW = ContentW - 28, GridH = StackH - 26 - 28;
            public const int Cols = (int)((GridW - 2 * Sell.GridPad + Sell.CellGap) / Sell.Step);

            // Ô tìm, nút Tìm, nút lọc tiền, nút xếp (của project, game gốc không có): hàng tab dọc không còn chỗ, nên đặt một hàng ngay trên danh sách
            // Mua (danh sách lùi xuống 36). Đề xuất của project.
            public static readonly Rect SearchField = new Rect(20, BuyTop, 184, TabH);
            public static readonly Rect SearchFind = new Rect(210, BuyTop, 60, TabH);
            public static readonly Rect SearchCurrency = new Rect(276, BuyTop, 96, TabH);
            public static readonly Rect SearchSort = new Rect(378, BuyTop, 102, TabH);
            public const float SearchRow = TabH + 4;
        }

        // docs/app/hud-windows.md#bảng-chi-tiết-món-chợ-trời-comgasqb
        public static class Detail
        {
            public const float Cell = 48, NameGap = 10, NameLine = 22, NameSize = 18, ElementSize = 23;
            public const float SepGap = 4, SepH = 1, BoxGap = 4, BoxPad = 6, BoxBottom = 4, BoxAfter = 6;
            public const float LabelW = 120, Line = 20, LineGap = 2, LineSize = 16, CoinGap = 4;
            public static readonly Vector2 Coin = new Vector2(24, 23);
            public static readonly IReadOnlyList<string> Labels = new TextList(
                "market.detail.price", "market.detail.time_left", "market.detail.seller");
            public static string Expired => L.T("market.detail.expired");
        }
    }
}
