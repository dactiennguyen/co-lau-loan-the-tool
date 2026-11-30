namespace Games.Core.Specs
{
    // docs/app/character-sprites.md#hiệu-ứng-vũ-khí
    public static class WeaponFxSpec
    {
        public static readonly int[] Grade = { 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5 };
        public static readonly string[] Elements = { "fire", "lightning", "frost" };
        public const int ElementFire = 1, ElementLightning = 2, ElementFrost = 4;

        public const int MaxTier = 4;
        public static readonly uint[] TierColors = { 0, 0x46B0FF, 0xC864FF, 0xFFB028, 0xFF562E };
        public static readonly float[] TierStrength = { 0, 0.7f, 0.8f, 0.9f, 1f };
        public const float GlowScale = 0.8f;

        public static readonly bool[] Pulses = { false, false, false, false, true, true };
        public static readonly float[] Pulse =
        {
            0.85f, 0.87f, 0.889f, 0.907f, 0.925f, 0.941f, 0.956f, 0.969f, 0.98f, 0.989f, 0.995f, 0.999f,
            1f, 0.999f, 0.995f, 0.989f, 0.98f, 0.969f, 0.956f, 0.941f, 0.925f, 0.907f, 0.889f, 0.87f,
            0.85f, 0.83f, 0.811f, 0.793f, 0.775f, 0.759f, 0.744f, 0.731f, 0.72f, 0.711f, 0.705f, 0.701f,
            0.7f, 0.701f, 0.705f, 0.711f, 0.72f, 0.731f, 0.744f, 0.759f, 0.775f, 0.793f, 0.811f, 0.83f,
        };

        public const int LoopFrames = 12;
        public const float LoopFps = 12;
        public const float PulseFps = 25;

        public const int FlashLevel = 16;
        public const int TierShift = 2, TierMask = 7, ElementMask = 3, FlashShift = 5;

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
