using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuikituikitdialogscs
    public static class DialogSpec
    {
        public const float DimAlpha = 0.45f;
        public static readonly Vector2 Size = new Vector2(758, 167);
        public static readonly Vector2 ButtonSize = new Vector2(117, 40);
        public const int TitleFont = 22, BodyFont = 19, ButtonFont = 19;
        public const uint BoxColor = 0xF2F5FA;
        public const uint TextColor = 0x1A244A;
        public const float TitleTop = 14, TitleHeight = 32;
        public const float BodyLeft = 24, BodyTop = 50, BodyWidthTrim = 48, BodyHeight = 60;
        public const float ButtonGap = 24;
        public const float ButtonBottom = 14;
        public const string Yes = "Đồng ý";
        public const string No = "Hủy";

        public static class Notice
        {
            public const string Close = "Đóng";
            public const float Pad = 10 + 5, BodyW = 600, ButtonW = 100, ButtonH = 36;
            public const int TitleFont = 18;
            public const float TitleHeight = 30;
            public const int BodyFont = 16;
            public const float BodyMaxHeight = 400;
            public const float TitleGap = 6, ButtonGap = 10;
            public const string Frame = "ui/x1/window_bg";
            public const int FrameBorder = 30;
            public const int ButtonBorder = 14;
            public const int ButtonFont = 16;
            public const float ButtonOutline = 1;
        }

        // docs/app/hud-windows.md#hộp-hỏi-comgesqam
        public static class Ask
        {
            public const string Yes = "OK", No = "Hủy";
            public const float ButtonSide = 10;
        }

        public static class Loading
        {
            public const string Text = "Đang tải...";
            public const float DimAlpha = 0.35f;
            public static readonly Vector2 SpinnerSize = new Vector2(56, 56), SpinnerOffset = new Vector2(0, 16);
            public const int Dots = 8;
            public const float DotAlphaMin = 0.25f, DotAlphaRange = 0.75f;
            public static readonly Vector2 DotSize = new Vector2(10, 10);
            public const float DotRadius = 22;
            public const int TextFont = 19;
            public static readonly Vector2 TextSize = new Vector2(600, 30), TextOffset = new Vector2(0, -32);
            public const float DegreesPerSecond = -360;
        }
    }
}
