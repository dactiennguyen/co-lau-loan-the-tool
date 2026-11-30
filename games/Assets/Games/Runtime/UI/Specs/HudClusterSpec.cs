using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
    public static class HudClusterSpec
    {
        public const string DimOverlay = "ui/x1/dim_overlay";
        public const string BadgeDot = "ui/x1/badge_dot_red";
        public static readonly Rect NameBacking = new Rect(918, 22, 150, 28);

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
        public static class Round
        {
            public const string Mail = "ui/btn_mail", Topup = "ui/btn_topup", Menu = "unclassified/iconmenu", Map = "ui/btn_map";
            public const float MailX = 718, TopupX = 768, MenuX = 818, MapX = 868;
            public const float Y = 14, Size = 44;
            public static readonly Rect MailDot = new Rect(746.5f, 12.5f, 12, 12);
        }

        public const float MapNameSize = 16.5f;
        public static readonly Rect MapName = new Rect(912, 24, 160, 22);

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
        public static class Zone
        {
            public static readonly Rect Box = new Rect(919.5f, 53, 148, 25);
            public const string Tab = "unclassified/quest-tab-active";
            public static readonly Vector4 Slice = new Vector4(10, 10, 4.5f, 0);
            public static readonly Rect Top = new Rect(0, 0, 148, 12.5f);
            public static readonly Rect Bottom = new Rect(0, 25, 148, 12.5f);
            public const float TextSize = 14;
            public static readonly Rect Text = new Rect(40, 1, 51, 23);
            public const string Arrow = "unclassified/menu-tamgiac2";
            public static readonly Rect ArrowRect = new Rect(123.5f, 9.5f, 14, 9.5f);
            public static readonly Rect Tap = new Rect(0, 0, 148, 25);
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
        public static class Row
        {
            public const float Height = 150;
            public const float SlideSeconds = 0.25f;
            public const float CollapseShift = 280;
            public static readonly Rect Backing = new Rect(790, 83, 278, 63);
            public const string Toggle = "unclassified/menu-tamgiac";
            public static readonly Rect ToggleRect = new Rect(762.25f, 82.25f, 26, 40);
            public static readonly string[] Icons = { "unclassified/i-event", "unclassified/icon10", "unclassified/i-book", "unclassified/i-tiger", "unclassified/i-auto" };
            public const int RightIconX = 1014, IconStep = 54;
            public const float IconY = 88, IconSize = 44;
            public const float LabelSize = 12;
            public const float LabelDx = 13, LabelY = 128, LabelW = 70, LabelH = 15;
            public const float ShadowOffset = 1;
            public const int WelfareIndex = 1;
            public const float WelfareDotDx = 32, WelfareDotY = 86.7f, WelfareDotSize = 12;
        }
    }
}
