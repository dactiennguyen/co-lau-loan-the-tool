using System.Collections.Generic;

namespace Games.Core.Match3
{
    // docs/app/code-sources.md#corematch3rulescs
    public static class Match3Spec
    {
        public const int BoardSize = 8;
        public const int MinRun = 3;
        public const int ExtraTurnRun = 4;
        public const int MaxTries = 1000;
        public const int KindCount = 7;
        public const int SpecialStride = 10;

        public static readonly IReadOnlyList<double> EvenWeights = new double[] { 1, 1, 1, 1, 1, 1, 1 };
        public const double FireShareOfSwords = 0.1;
        public const uint CrcPolynomial = 0xEDB88320u;
        public const uint CrcSeed = 0xFFFFFFFFu;

        // docs/app/code-sources.md#coreaimobaics
        public static class Mob
        {
            public const double CastChance = 0.5;
        }
    }
}
