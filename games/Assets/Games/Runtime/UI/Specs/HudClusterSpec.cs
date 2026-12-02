using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
    public static class HudClusterSpec
    {
        public const string DimOverlay = "ui/x1/dim_overlay";
        public static readonly Vector4 DimSlice = new Vector4(4, 4, 4, 4);
        public const string BadgeDot = "ui/x1/badge_dot_red";
        public const float BadgeSize = 14;
        public static readonly Rect NameBacking = new Rect(918, 22, 150, 28);

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
        public static class Round
        {
            public const string Mail = "ui/btn_mail", Topup = "ui/btn_topup", Menu = "unclassified/iconmenu", Map = "ui/btn_map";
            public const float MailX = 718, TopupX = 768, MenuX = 818, MapX = 868;
            public const float Y = 14, Size = 44;
            public static readonly Rect MailDot = new Rect(750, 12, BadgeSize, BadgeSize);

            // docs/app/hud-windows.md#nút-nạp-ẩn
            public const float MailXNoTopup = 768;
            public const float DotDx = Size - BadgeSize + 2, DotDy = -2;
        }

        public const float MapNameSize = 16;
        public static readonly Rect MapName = new Rect(922, 24, 142, 22);
        public const string MapNameEllipsis = "...";

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
        public static class Zone
        {
            public static readonly Rect Box = new Rect(918, 52, 150, 26);
            public static readonly Rect Top = new Rect(0, 0, 150, 13);
            public static readonly Rect Bottom = new Rect(0, 26, 150, 13);
            public const float TextSize = 14;
            public static readonly Rect Text = new Rect(42.5f, 2, 51, 23);
            public const string Arrow = "unclassified/menu-tamgiac2";
            public static readonly Rect ArrowRect = new Rect(124, 10, 14, 10);
            public static readonly Rect TextNoArrow = new Rect(49.5f, 2, 51, 23);
            public static readonly Rect Tap = new Rect(0, 0, 150, 26);
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
        public static class Row
        {
            public const float Height = 150;
            public const float Right = 1068, Top = 82, BackingH = 64, WidthPad = 10;
            public const float ToggleW = 26, ToggleH = 40;
            public static readonly string[] Icons = { "unclassified/i-event", "unclassified/icon10", HudFrameSpec.Menu.BaoDien, "unclassified/i-tiger", "unclassified/i-auto" };
            public const int RightIconX = 1014, IconStep = 54;
            public const float IconY = 88, IconSize = 44;
            public const float LabelSize = 12;
            public const float LabelDx = 13, LabelY = 128, LabelW = 70, LabelH = 15;
            public const float ShadowOffset = 1;
            public const int WelfareIndex = 1, ShortCount = 4, FullCount = 5;

            public static float Width(int n) => IconStep * n + WidthPad;

            public static float IconX(int n, int i) => RightIconX - (n - 1 - i) * IconStep;

            public static Rect Backing(int n) => new Rect(Right - Width(n), Top, Width(n), BackingH);

            public static Rect Toggle(int n) => new Rect(Right - Width(n) - ToggleW, Top, ToggleW, ToggleH);
            public const float WelfareDotDx = 32, WelfareDotY = 86;
        }
    }
}
