using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/ui-colors.md#màn-đăng-nhập-commhsqhtcreate-0xe336f0-đo-code
    public static class AuthArtSpec
    {
        public const uint HintGray = 0x3F3F3F;
        public const uint LinkBlue = 0x0000FF;
        public const uint ErrorRed = 0xA51C1C;

        public const int Size14 = 17, Size16 = 19, Size18 = 22;

        public const int GameTitleFont = 30;
        public static readonly Vector2 GameTitleSize = new Vector2(400, 70);
        public static readonly Vector2 GameTitleMargin = new Vector2(0, 24);
        public static readonly Vector2 VersionSize = new Vector2(300, 28);
        public static readonly Vector2 FpsSize = new Vector2(300, 28);

        public static readonly Rect AgreementBox = new Rect(0, 4, 25, 25);
        public const float AgreementFirstRunX = 29, AgreementSecondRunX = 36;
        public const float RunWidth = 10;
        public const float RunExtraWidth = 2;

        public static readonly Vector2 OutlineDistance = new Vector2(1, -1);

        public static readonly Color ButtonPressed = new Color(0.8f, 0.8f, 0.8f, 1);
        public static readonly Color ButtonDisabled = new Color(0.65f, 0.65f, 0.65f, 0.65f);
        public const float ButtonFadeSeconds = 0.08f;

        public static readonly Color FieldSelected = new Color(0.94f, 0.98f, 1, 1);
        public const float FieldSlice = 1f / .48f;
        public static readonly Vector2 FieldPadding = new Vector2(12, 4);

        public static readonly Rect CheckBox = new Rect(0, 0, 25, 25);
        public const float CheckLabelInset = 29;

        // docs/app/code-sources.md#runtimeuiscreensauthauthchromecs
        public static class Fallback
        {
            public const int LogoFont = 30;
            public const float LogoWidth = 500;
            public static readonly Vector2 VersionSize = new Vector2(300, 26);
            public const uint QuitRed = 0xC82A2A;
            public const float AgeBackgroundAlpha = 0.85f;
            public const int AgeFont = 15;
            public static readonly Vector2 AgeTextInset = new Vector2(10, 4);
            public static readonly Vector2 FpsSize = new Vector2(300, 26);
            public static readonly Vector2 ClearSize = new Vector2(200, 26);
            public const uint TitleTabBlue = 0x1D4EA8;
            public const uint ButtonOrange = 0xE05A1C;
            public const uint ButtonGreen = 0x4CA82A;
            public const uint ButtonBlue = 0x2A6CD8;
        }
    }
}
