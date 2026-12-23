using System.Collections.Generic;

namespace Games.Core.Art
{
    // docs/app/hud-windows.md#viền-động-theo-cấp-cường-hoá
    public static class SlotFxSpec
    {
        public const int Steps = 48;
        public const int CometFrames = 12;
        public const float QuarterTurn = -90;
        public const int MaxTier = 5;

        // docs/app/hud-windows.md#viền-17-20-của-bản-làm-lại
        public const int BlazeFrom = 17, BlazeGoldFrom = 19, BlazeTo = 20;
        public const int BlazeColumns = 8, BlazeRows = 6;

        public static readonly IReadOnlyList<int> Tiers = new int[] { 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5 };
        public static readonly IReadOnlyList<int> Comets = new int[] { 0, 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4, 3, 4, 3, 4 };

        public static readonly IReadOnlyList<IReadOnlyList<float>> CometTint =
        new float[][] {
            new[] { 0f, 0f, 0f, 0f },
            new[] { 0.8863f, 1f, 0.8078f, 0.85f },
            new[] { 0.8078f, 0.949f, 1f, 0.9f },
            new[] { 0.9882f, 0.8549f, 1f, 1f },
            new[] { 1f, 0.9647f, 0.7843f, 1f },
            new[] { 1f, 0.9333f, 0.7608f, 1f },
        };

        public static readonly IReadOnlyList<IReadOnlyList<float>> GlintTint =
        new float[][] {
            new[] { 0f, 0f, 0f, 0f },
            new[] { 0.9412f, 1f, 0.902f, 1f },
            new[] { 0.902f, 0.9725f, 1f, 1f },
            new[] { 0.9961f, 0.9255f, 1f, 1f },
            new[] { 1f, 0.9804f, 0.8941f, 1f },
            new[] { 1f, 0.9647f, 0.8784f, 1f },
        };

        public static readonly IReadOnlyList<bool> Pulses = new bool[] { false, false, false, false, true, true };

        public static readonly IReadOnlyList<float> GlowPulse =
        new float[] {
            0.85f, 0.8696f, 0.8888f, 0.9074f, 0.925f, 0.9413f, 0.9561f, 0.969f, 0.9799f, 0.9886f, 0.9949f, 0.9987f,
            1f, 0.9987f, 0.9949f, 0.9886f, 0.9799f, 0.969f, 0.9561f, 0.9413f, 0.925f, 0.9074f, 0.8888f, 0.8696f,
            0.85f, 0.8304f, 0.8112f, 0.7926f, 0.775f, 0.7587f, 0.7439f, 0.731f, 0.7201f, 0.7114f, 0.7051f, 0.7013f,
            0.7f, 0.7013f, 0.7051f, 0.7114f, 0.7201f, 0.731f, 0.7439f, 0.7587f, 0.775f, 0.7926f, 0.8112f, 0.8304f,
        };

        public static readonly IReadOnlyList<float> GlintPulse =
        new float[] {
            1f, 0.9915f, 0.9665f, 0.9268f, 0.875f, 0.8147f, 0.75f, 0.6853f, 0.625f, 0.5732f, 0.5335f, 0.5085f,
            0.5f, 0.5085f, 0.5335f, 0.5732f, 0.625f, 0.6853f, 0.75f, 0.8147f, 0.875f, 0.9268f, 0.9665f, 0.9915f,
            1f, 0.9915f, 0.9665f, 0.9268f, 0.875f, 0.8147f, 0.75f, 0.6853f, 0.625f, 0.5732f, 0.5335f, 0.5085f,
            0.5f, 0.5085f, 0.5335f, 0.5732f, 0.625f, 0.6853f, 0.75f, 0.8147f, 0.875f, 0.9268f, 0.9665f, 0.9915f,
        };

        public static readonly IReadOnlyList<float> GlintX =
        new float[] {
            0.1574f, 0.2245f, 0.2916f, 0.3587f, 0.4258f, 0.4929f, 0.56f, 0.6271f, 0.6942f, 0.7613f, 0.8284f, 0.8914f,
            0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f,
            0.9014f, 0.8426f, 0.7755f, 0.7084f, 0.6413f, 0.5742f, 0.5071f, 0.44f, 0.3729f, 0.3058f, 0.2387f, 0.1716f, 0.1086f,
            0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f,
            0.0986f,
        };

        public static readonly IReadOnlyList<float> GlintY =
        new float[] {
            0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f, 0.081f,
            0.0986f,
            0.1574f, 0.2245f, 0.2916f, 0.3587f, 0.4258f, 0.4929f, 0.56f, 0.6271f, 0.6942f, 0.7613f, 0.8284f,
            0.8914f,
            0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f, 0.919f,
            0.9014f, 0.8426f, 0.7755f, 0.7084f, 0.6413f, 0.5742f, 0.5071f, 0.44f, 0.3729f, 0.3058f, 0.2387f, 0.1716f, 0.1086f,
        };
    }
}
