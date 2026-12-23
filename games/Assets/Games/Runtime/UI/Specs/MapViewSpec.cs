using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldmapviewcs
    public static class MapViewSpec
    {
        public const string ArtResource = "MapArt";

        public const float PictureScale = 0.5f;
        public const float NearDrift = 0.29f;

        public const uint SkyFallback = 0x6DBED4;
        public const float SkyBandFrom = 600, SkyBandTrim = 590;

        public const float ViewBottomBar = 0;
        // docs/app/events/06-map-mobs.md#camera
        public const float BelowMap = 110, BelowMapPortrait = 140;
        public const float PortraitExtraPer = 60, PortraitExtraHeight = 889, PortraitExtraFrom = 60;
        public const int PortraitOrientation = 1;
        public const float MapHeightTrim = 0;

        public const float FarScaleFrom = 601;
        public const float FarScaleBase = 600f;
        public const float FarBase = 634;

        public const float TileUvInset = 0.25f;

        public const int PetCatchUpTicks = 25;

        // docs/app/character-sprites.md#neo-trên-bản-đồ
        public static class Anchor
        {
            public static readonly Vector2 Left = new Vector2(89, 142), Right = new Vector2(97, 142);
            public static readonly Vector2 LadderLeft = new Vector2(83, 142), LadderRight = new Vector2(85, 142);
            // docs/app/character-sprites.md#hình-leo-thang-dời-vào-giữa
            public const float ClimbShiftLeft = -14, ClimbShiftRight = 16, LeaveShiftLeft = 0, LeaveShiftRight = 30;
        }
    }
}
