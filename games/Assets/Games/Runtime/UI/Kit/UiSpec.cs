using UnityEngine;

namespace Games.UI
{
    // docs/app/code-sources.md#runtimeuikituispeccs
    public static partial class UiSpec
    {
        public static readonly Vector2 Reference = new Vector2(1050, 600);
        public const float MatchHeight = 1f;

        public static class Chrome
        {
            public static readonly Vector2 LogoSize = new Vector2(153, 97);
            public const float LogoTop = 15;
            public static readonly Vector2 VersionMargin = new Vector2(40, 17);
            public const int VersionFont = 19;
            public static readonly Vector2 QuitSize = new Vector2(170, 36);
            public static readonly Vector2 QuitMargin = new Vector2(40, 47);
            public static readonly Vector2 AgeSize = new Vector2(295, 57);
            public static readonly Vector2 AgeMargin = new Vector2(38, 15);
            public const float BottomMargin = 15, SideMargin = 38;
            public const int BottomFont = 19;
        }

        public static class Notice
        {
            public static readonly Vector2 Size = new Vector2(758, 167);
            public static readonly Vector2 ButtonSize = new Vector2(117, 40);
            public const int TitleFont = 22, BodyFont = 19, ButtonFont = 19;
        }

        public static class Native
        {
            public static readonly Vector2 Background = new Vector2(1050, 600);
            public static readonly Vector2 PanelLogin = new Vector2(384, 247);
            public static readonly Vector2 PanelLarge = new Vector2(768, 600);
            public static readonly Vector2 InputWide = new Vector2(432, 60);
            public static readonly Vector2 InputShort = new Vector2(242, 56);
            public static readonly Vector2 ButtonOrange = new Vector2(146, 48);
            public static readonly Vector2 ButtonBlue = new Vector2(185, 48);
            public static readonly Vector2 ButtonGreen = new Vector2(128, 48);
            public static readonly Vector2 Checkbox = new Vector2(24, 24);
            public static readonly Vector2 Tab = new Vector2(116, 50);
            public static readonly Vector2 Close = new Vector2(38, 38);
            public static readonly Vector2 Toast = new Vector2(420, 44);
            public static readonly Vector2 Logo = new Vector2(387, 189);
            public static readonly Vector2 Joystick = new Vector2(320, 320);
        }
    }
}
