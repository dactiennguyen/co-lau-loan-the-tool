using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs
    public static class HudBaoDienSpec
    {
        public const string Background = "ui/x1/bg_fullscreen";
        public const float BackgroundAspect = 1376f / 768f;
        public const string Plate = "ui/x1/title_plate";
        public static readonly Vector4 PlateSlice = new Vector4(20, 20, 8, 8);
        public static readonly Rect PlateRect = new Rect(418, 5.5f, 230, 30);
        public static readonly Rect Title = new Rect(0, 0, 230, 30);
        public const float TitleSize = 18;
        public static readonly Rect Tabs = new Rect(0, 0, HudStageSpec.Width, 80);
        public static readonly Vector2 ContentMin = new Vector2(12.5f, 53.3f), ContentMax = new Vector2(-12.5f, -84.4f);
        public const float EmptySize = 16;
        public const float TabX = 418, TabStep = 117.8f, TabY = 42, TabW = 113, TabH = 28;
        public const string Close = "ui/x1/btn_close";
        public static readonly Rect CloseRect = new Rect(1015, 20, 32, 32);
    }
}
