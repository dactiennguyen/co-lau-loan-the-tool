namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhuduics
    public static class HudStageSpec
    {
        public const float Width = 1068, Height = 500, CanvasHeight = 600;
        public const int MinWidth = 960, MinHeight = 500;
        public const float Scale = CanvasHeight / Height;
        public const float SlideSeconds = 0.25f;
        public const float MinSlideSeconds = 0.01f;
        public const float PressFadeSeconds = 0.05f;
        public const int MaxCatchUpTicks = 50;
    }
}
