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
            public const string Xu = "unclassified/m-xu", XuLock = "unclassified/m-xu-lock", Gold = "unclassified/m-gold";
            public const float XuX = 18, XuLockX = 187.7f, GoldX = 358;
            public const string Pill = "ui/x1/box_money";
            public static readonly Vector4 Slice = new Vector4(12, 12, 12, 12);
            public const float Y = 407.5f, W = 159.5f, H = 31;
            public static readonly Rect Icon = new Rect(6, 4.5f, 23, 22);
            public const float ValueSize = 16;
            public static readonly Rect Value = new Rect(31, 0, 125, 31);
        }

        // docs/app/hud-windows.md#chợ-trời-đọc-bằng-walkall-3011-lượt-2
        public static class Chips
        {
            public const string On = "ui/x1/btn_yellow", Off = "ui/x1/btn_gray";
            public static readonly Vector4 Slice = new Vector4(14, 14, 12, 12);
            public const float FontSize = 14;
            public static readonly Rect Row = new Rect(20, 85, 854, 28);
            public const float ChipW = 120, Step = 122;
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
            public const int MinSlots = 48;
        }

        // docs/app/hud-windows.md#bảo-các-cửa-sổ-chợ-trời
        public static class List
        {
            public const float X = 20, W = 854;
            public const int Columns = 2;
            public const float EmptySize = 16;
            public const float LeftX = 18, RightX = 423.6f, Top = 17.5f, Step = 76, CardW = 396, CardH = 66.7f;
            public const float CellX = 9.4f, CellY = 9.4f, CellSize = 47;
            public const float TextSize = 16;
            public static readonly Rect Name = new Rect(63.9f, 5, 220, 22);
            public static readonly Rect Price = new Rect(63.9f, 25, 200, 22);
            public const float XuGap = 1, XuY = 25.5f, XuW = 22, XuH = 21;
            public static readonly Rect Time = new Rect(187, 5, 200, 22);
            public static readonly Rect Withdraw = new Rect(300, 30, 86, 30);
            public const float ContentPad = 31.5f;
        }
    }
}
