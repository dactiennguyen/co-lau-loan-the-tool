using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudworldhudcs
    public static class WorldHudSpec
    {
        public const float FpsSize = 14;
        public static readonly Rect Fps = new Rect(11, 472, 260, 19);

        /// <summary>Phiên bản app ("v" + Application.version) ở góc dưới-phải, đối xứng dòng FPS (yêu cầu người dùng 03/12, game gốc
        /// không có; dải 18+ ui/x1/age_banner của game gốc đã bỏ khỏi màn bản đồ theo yêu cầu).</summary>
        public static readonly Rect Version = new Rect(HudStageSpec.Width - 11 - 260, 472, 260, 19);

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
