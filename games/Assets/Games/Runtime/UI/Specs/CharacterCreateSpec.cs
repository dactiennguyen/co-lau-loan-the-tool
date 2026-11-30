using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/ui-colors.md#màn-tạo-nhân-vật-comgtsqbpb-0x3738864-đo-code
    public static class CharacterCreateSpec
    {
        public const float Scale = 600f / 500f;

        public static readonly Vector2 PanelSize = new Vector2(316, 330) * Scale;
        public static readonly Vector2 PanelOffset = new Vector2(158, 0) * Scale;

        public const float PanelSlice = 1f / Scale;

        public static readonly Rect Title = new Rect(0, 9.5f * Scale, 316 * Scale, 19.9f * Scale);
        public static readonly Rect Close = new Rect(283 * Scale, 6 * Scale, 27 * Scale, 27 * Scale);
        public static readonly Rect Name = new Rect(20 * Scale, 54 * Scale, 276 * Scale, 40 * Scale);
        public const float NameSlice = 78f / (40 * Scale);
        public static readonly Rect FirstRow = new Rect(20 * Scale, 94 * Scale, 276 * Scale, 36 * Scale);
        public const float LabelWidth = 100 * Scale;

        public static readonly Vector2 ButtonSize = new Vector2(140, 42) * Scale;
        public const float ButtonBottom = 20 * Scale, ExitLeft = 10 * Scale;

        public static readonly Vector2 Arrow = new Vector2(28, 28) * Scale;
        public const float ArrowCenter = 15 * Scale, ArrowFrameSeconds = 0.08f;

        public static readonly Vector2 AgeBannerSize = new Vector2(246, 48) * Scale;

        public static readonly Vector2 StoneSize = new Vector2(147, 49) * Scale;
        public static readonly Vector2 StoneOffset = new Vector2(-166 + 147 / 2f, 250 - (307 + 49 / 2f)) * Scale;

        public static readonly Vector2 FeetOffset = new Vector2(-166 + 79.5f, 250 - 316) * Scale;

        public const float CharacterZoom = 0.5f * Scale;

        public const bool CharacterMirrored = true;

        public const int TitleFont = 22, LabelFont = 19, InputFont = 19, ButtonFont = 19;

        public const uint HintGray = 0x3F3F3F;
        public static readonly Vector2 FallbackPreviewSize = new Vector2(380, 420);
        public static readonly Vector2 FallbackPreviewLift = new Vector2(0, 240);
        public const float TitleOutline = 1.5f;
        public static readonly Vector2 NamePadding = new Vector2(12, 2);
        public const float ButtonSlice = 1f / 1.2f;
        public const string ArtResource = "CharacterCreateArt";
    }
}
