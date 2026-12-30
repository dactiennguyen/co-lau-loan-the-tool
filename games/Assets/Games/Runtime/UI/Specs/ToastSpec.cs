namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuikituikitdialogscs
    public static class ToastSpec
    {
        public const int MaxLive = 3;
        public const string Background = "ui/x1/toast_bg";
        public const int BorderSide = 110, BorderCap = 11;
        public const float MinWidth = 220, MaxWidth = 600, StageMargin = 64;
        public const float TextPad = 168, TextLeft = 84;
        public const float MinHeight = 44, HeightPad = 22;
        public const float MeasureHeight = 400, InitialTextHeight = 10;
        public const int Font = 16;
        public const float CenterFromBottom = 0.58f;
        /// <summary>Tâm toast khi bảng chi tiết món đang mở giữa màn (project đặt): dưới đáy bảng.</summary>
        public const float LowFromBottom = 0.08f;
        public const float StackGap = 6;
        public const float TopMargin = 146, BottomMargin = 8;

        public const float Fade = 0.25f;
        public const float DefaultSeconds = 2f;

        // docs/app/hud-windows.md#toast-trùng-lời
        public static class Join
        {
            public const float Within = 0.05f;
            public const int MaxLines = 6;
        }

        public static class Duration
        {
            public const float Cap = 8f, CapBase = 4.5f, CapPerLine = 0.75f;
            public const float Min = 2f, Base = 1.8f, PerChar = 0.035f;
        }
    }
}
