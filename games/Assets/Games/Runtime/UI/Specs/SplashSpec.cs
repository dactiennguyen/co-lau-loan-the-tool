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

        // Khi có ảnh nền (LoginArt.splash): tên game sát mép trên, thanh tải và chữ trạng thái sát mép dưới, để
        // không che nhân vật và boss ở giữa tranh.
        public const int ArtTitleFont = 42;
        public static readonly Vector2 ArtTitleMargin = new Vector2(0, 34);
        public static readonly Vector2 ArtBarMargin = new Vector2(0, 64);
        public static readonly Vector2 ArtStatusMargin = new Vector2(0, 30);
    }
}
