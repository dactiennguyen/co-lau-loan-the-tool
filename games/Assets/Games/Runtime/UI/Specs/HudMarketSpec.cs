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
            public const float XuX = 18, XuLockX = 187.7f, GoldX = 358;
            public const float Y = 407.5f, W = 159.5f, H = 31;
            public static readonly Rect Icon = new Rect(6, 4.5f, 23, 22);
            public const float ValueSize = 16;
            public static readonly Rect Value = new Rect(31, 0, 125, 31);
        }

        // docs/app/hud-windows.md#chợ-trời-đọc-bằng-walkall-3011-lượt-2
        public static class Chips
        {
            public const float FontSize = 14;
            public static readonly Rect Row = new Rect(20, 85, 854, 28);
            public const float ChipW = 120, Step = 122;
        }

        // Ô tìm theo tên và nút xếp theo giá ở phần trống bên phải hàng tab, chỉ ở tab Mua. Game gốc không có (yêu cầu người dùng
        // 03/12): vị trí, cỡ là đề xuất của project, cùng hàng (TabY, TabH) với tab; nút xếp chạm mép phải của danh sách (20 + 854).
        // docs/app/hud-windows.md#tìm-và-xếp-khác-game-gốc
        public static class Search
        {
            public static readonly Rect Field = new Rect(476, TabY, 200, TabH);
            public static readonly Rect Find = new Rect(682, TabY, 66, TabH);
            public static readonly Rect Sort = new Rect(754, TabY, 120, TabH);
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
            public const string Title = "Rao bán", Quantity = "Số lượng", Price = "Giá bán (Xu)", PriceHint = "Nhập giá";
            public const string Minus = "-", Plus = "+", Max = "Tối đa", Sell = "Rao bán", Cancel = "Hủy";
            public const string Fee = "Phí đăng bán ", FeeMid = " Xu, bán trong ", FeeEnd = " giờ";
            public const float PadX = 20, PadTop = 44, PadBottom = 20, BottomRow = 12;
            public const float ContentW = 364;
            public const float ItemSize = 48, ItemGap = 10, NameW = 306, ItemTop = 14;
            public const float RowTop = 12, RowH = 36, StepW = 40, FieldW = 80, FieldPad = 6, MaxW = 76, MaxPad = 8;
            public const float PriceLabelTop = 12, PriceTop = 4, PriceH = 44;
            public const int PriceMaxLength = 13;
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
            public const float ContentPad = 31.5f;
        }

        // docs/app/hud-windows.md#bảng-chi-tiết-món-chợ-trời-comgasqb
        public static class Detail
        {
            public const float Cell = 48, NameGap = 10, NameLine = 22, NameSize = 18, ElementSize = 23;
            public const float SepGap = 4, SepH = 1, BoxGap = 4, BoxPad = 6, BoxBottom = 4, BoxAfter = 6;
            public const float LabelW = 120, Line = 20, LineGap = 2, LineSize = 16, CoinGap = 4;
            public static readonly Vector2 Coin = new Vector2(24, 23);
            public static readonly string[] Labels = { "Giá bán", "Thời gian còn", "Người bán" };
            public const string Expired = "Hết hạn";
        }
    }
}
