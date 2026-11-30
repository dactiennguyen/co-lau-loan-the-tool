using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/ui-colors.md#bố-cục-màn-đăng-nhập-đo-code
    public static class LoginScreenSpec
    {
        public const float ArtworkTop = 12;
        public static readonly Vector2 ArtworkPanelSize = new Vector2(455, 357);
        public static readonly Vector2 ArtworkPanelOffset = new Vector2(0, 1);
        public static readonly Rect ArtworkTitle = new Rect(-164 * 1.2f + 455 / 2f, 179.5f - (250 - 106) * 1.2f, 328 * 1.2f, 20 * 1.2f);
        public static readonly Vector2 PanelSize = new Vector2(455, 345);
        public static readonly Vector2 PanelOffset = new Vector2(0, -5);
        public static readonly Rect Title = new Rect(92.5f, -12, 270, 33);

        static Rect Stage(float xFromCenter, float y, float w, float h) =>
            new Rect(xFromCenter * 1.2f + ArtworkPanelSize.x / 2, 179.5f - ArtworkTop - (250 - y) * 1.2f, w * 1.2f, h * 1.2f);

        public static readonly Rect Username = Stage(-164, 140, 328, 40);
        public static readonly Rect Password = Stage(-164, 188, 328, 40);
        public static readonly Rect Remember = Stage(-164, 232, 164, 24);
        public static readonly Rect Forgot = Stage(0, 236, 164, 16);
        public static readonly Rect Server = Stage(-164, 260, 328, 40);
        public static readonly Rect ServerPick = Stage(100, 264, 60, 32);
        public static readonly Rect LoginButton = Stage(-142, 308, 134, 40);
        public static readonly Rect RegisterButton = Stage(8, 308, 134, 40);
        public static readonly Rect AgreeBox = new Rect(33, 289, 25, 25);
        public static readonly Rect AgreeText = new Rect(62, 285, 370, 42);

        public const int TitleFont = 21, InputFont = 21, ButtonFont = 21, TextFont = 17;

        public static readonly Rect Message = new Rect(31, 190, 393, 44);
        public const int ArtworkMessageFont = 15;
        public static readonly Rect ArtworkAgreement = new Rect(33, 285, 393, 42);
        public static readonly Vector2 ClearSize = new Vector2(200, 28);
        public const float ServerFieldSlice = 1f / .48f;
        public const float ServerTextInset = 12;
        public const float FpsMinDeltaTime = 0.0001f;
        public const string ArtResource = "GameLogin";
    }
}
