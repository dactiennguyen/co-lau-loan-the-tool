using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreenssplashsplashscreencs
    public static class SplashSpec
    {
        public const float Duration = 1.4f;
        public static readonly Vector2 LogoOffset = new Vector2(0, 60);
        public const int TitleFont = 52;
        public static readonly Vector2 TitleSize = new Vector2(900, 100);
        public static readonly Vector2 BarSize = new Vector2(360, 12);
        public static readonly Vector2 BarOffset = new Vector2(0, -90);
        public const int StatusFont = 17;
        public static readonly Vector2 StatusSize = new Vector2(500, 26);
        public static readonly Vector2 StatusOffset = new Vector2(0, -118);
        public const float LoadingDataUntil = 0.5f;
    }
}
