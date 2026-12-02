using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudworldhudcs
    public static class WorldHudSpec
    {
        public const string AgeBanner = "ui/x1/age_banner";
        public static readonly Rect AgeBannerRect = new Rect(254, 0, 246, 48);

        public const float FpsSize = 14;
        public static readonly Rect Fps = new Rect(11, 472, 260, 19);
        public const float FpsStart = 60, FpsMinDelta = 0.0001f, FpsSmoothing = 0.1f, FpsInterval = 0.5f;

        public const float TargetSize = 14;
        public const float TargetW = 300, TargetH = 20;

        // docs/app/hud-windows.md#thẻ-mục-tiêu
        public static class Card
        {
            public const float Y = 134;
            public const float FocusW = 18, FocusH = 13;
            public static readonly Rect Focus = new Rect(2, Y + 3, FocusW, FocusH);
            public const float TextX = 4 + FocusW, TextY = Y - 2;
            public const float BackingPad = 22, BackingH = 17;
        }
    }
}
