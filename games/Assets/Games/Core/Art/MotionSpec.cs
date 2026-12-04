using System.Collections.Generic;

namespace Games.Core.Art
{
    // docs/app/character-sprites.md#nhịp-động-tác
    public static class MotionSpec
    {
        public const int StandMotion = 0, RunMotion = 1, SlashMotion = 2;
        public static readonly IReadOnlyList<int> Stand = new int[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1 };
        public static readonly IReadOnlyList<int> RunSteps = new int[] { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5 };
        public static readonly IReadOnlyList<int> AttackSteps = new int[] { 0, 0, 1, 1, 2, 2, 3, 3, 3 };

        public const int JumpMotion = 3, FallMotion = 4;
        public static readonly IReadOnlyList<int> JumpUp = new int[] { 0, 0, 0, 1 }, FallDown = new int[] { 0, 0, 1 }, Landing = new int[] { 2 };

        public const int LadderMotion = 5;
        public static readonly IReadOnlyList<int> LadderHold = new int[] { 0, 0, 0 }, LadderClimb = new int[] { 1, 2, 3, 1, 2, 3 };
    }
}
