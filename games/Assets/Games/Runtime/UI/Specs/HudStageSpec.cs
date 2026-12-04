namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhuduics
    public static class HudStageSpec
    {
        public const float Width = 1068, Height = 500, CanvasHeight = 600;
        public const int MinWidth = 960, MinHeight = 500;
        // docs/remake/portrait-mode.md#khung-hình: com.tlgdx.twelvelord.sqo.a(ZZ) 0x25b8c70 = 500 (dọc) / 960 / 1280,
        // sqo.b(ZZ) 0x25b8e0c = 889 (dọc) / 500 / 720 (1.1.2); stage dọc trên máy 1080×2307 đo được 500×1068 (Frida 03/12).
        public const int PortraitMinWidth = 500, PortraitMinHeight = 889;
        public const float Scale = CanvasHeight / Height;
        public const float SlideSeconds = 0.25f;
        public const float MinSlideSeconds = 0.01f;
        public const float PressFadeSeconds = 0.05f;
        public const int MaxCatchUpTicks = 50;
        /// <summary>Khung thiết kế dọc (toạ độ của HudUi.PutPortrait).</summary>
        public const float PortraitWidth = Height, PortraitHeight = Width;
    }
}
