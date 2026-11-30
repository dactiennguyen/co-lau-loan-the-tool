namespace Games.Core.Specs
{
    // docs/app/character-sprites.md#nhịp-động-tác
    public static class MotionSpec
    {
        public const int StandMotion = 0, RunMotion = 1, SlashMotion = 2;
        public static readonly int[] Stand = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1 };
        public static readonly int[] RunSteps = { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5 };
        public static readonly int[] AttackSteps = { 0, 0, 1, 1, 2, 2, 3, 3, 3 };

        public const int JumpMotion = 3, FallMotion = 4;
        public static readonly int[] JumpUp = { 0, 0, 0, 1 }, FallDown = { 0, 0, 1 }, Landing = { 2 };

        public const int LadderMotion = 5;
        public static readonly int[] LadderHold = { 0, 0, 0 }, LadderClimb = { 1, 2, 3, 1, 2, 3 };
    }
}
