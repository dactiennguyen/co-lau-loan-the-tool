using System.Collections.Generic;

namespace Games.Core.Art
{
    // docs/app/character-sprites.md#hiệu-ứng-vũ-khí
    public static class WeaponFxSpec
    {
        public static readonly IReadOnlyList<int> Grade = new int[] { 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5 };
        public static readonly IReadOnlyList<string> Elements = new string[] { "fire", "lightning", "frost" };
        public const int ElementFire = 1, ElementLightning = 2, ElementFrost = 4;

        public const int MaxTier = 4;
        public static readonly IReadOnlyList<uint> TierColors = new uint[] { 0, 0x46B0FF, 0xC864FF, 0xFFB028, 0xFF562E };
        public static readonly IReadOnlyList<float> TierStrength = new float[] { 0, 0.7f, 0.8f, 0.9f, 1f };
        public const float GlowScale = 0.8f;

        public static readonly IReadOnlyList<bool> Pulses = new bool[] { false, false, false, false, true, true };
        public static readonly IReadOnlyList<float> Pulse =
        new float[] {
            0.85f, 0.8696f, 0.8888f, 0.9074f, 0.925f, 0.9413f, 0.9561f, 0.969f, 0.9799f, 0.9886f, 0.9949f, 0.9987f,
            1f, 0.9987f, 0.9949f, 0.9886f, 0.9799f, 0.969f, 0.9561f, 0.9413f, 0.925f, 0.9074f, 0.8888f, 0.8696f,
            0.85f, 0.8304f, 0.8112f, 0.7926f, 0.775f, 0.7587f, 0.7439f, 0.731f, 0.7201f, 0.7114f, 0.7051f, 0.7013f,
            0.7f, 0.7013f, 0.7051f, 0.7114f, 0.7201f, 0.731f, 0.7439f, 0.7587f, 0.775f, 0.7926f, 0.8112f, 0.8304f,
        };

        public const int LoopFrames = 12;
        public const float LoopFps = 12;
        public const float PulseFps = 25;
        public const long LoopPerMille = 480, PerMille = 1000;

        public const int FlashLevel = 16;
        public const int TierShift = 2, TierMask = 7, ElementMask = 3, FlashShift = 5, BlazeShift = 6, BlazeMask = 7;

        public const float EdgeMax = 255f;
        public const float KeepSoft = 15f, KeepWidth = 30f;

        public const int DefaultArtScale = 2, DefaultNearStep = 10;
    }

    // docs/app/character-sprites.md#sao-16
    public static class WeaponStarSpec
    {
        public const double TickSeconds = 0.04;
        public const long TickWrap = 900000;

        public const float DefaultRayTimesSize = 2.2f, DefaultSmallRayBoost = 1f, DefaultTurnDeg = 0f;

        public const float SizeFloor = 0.35f, SizeGain = 0.65f;
        public const float DotAlpha = 0.7f, RayAlpha = 1.6f;
        public const float RayThickness = 4f, CrossTurnDeg = 90f;

        public const int DotTexSize = 64;
        public const float DotHalf = 32f, DotCore = 12.8f, DotSoftness = 4.608f, DotEdgeGain = 4f;

        public const int RayTexWidth = 128, RayTexHeight = 16;
        public const float RayHalfHeight = 8f, RayGaussDiv = -15.68f, RayInvHalfWidth = 0.015625f, RayPeak = 0.68f, RayPower = 1.5f;
    }
}
