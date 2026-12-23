using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuikitthemeloadercs
    public static class ThemeSpec
    {
        public const string Folder = "Theme/";
        public const string Config = "theme";
        public const string Background = "background";
        public const string Panel = "panel";
        public const string Button = "button";
        public const string Field = "field";
        public const string Logo = "logo";
        public const string Font = "font";

        public static readonly Color SpriteSecondary = new Color(0.82f, 0.82f, 0.82f, 1);
        public const float PixelsPerUnit = 100;
    }
}
