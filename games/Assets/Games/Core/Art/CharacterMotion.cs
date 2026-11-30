using Games.Core.Specs;

namespace Games.Core.Art
{
    public static class CharacterMotion
    {
        public const float Tick = MotionSpec.Tick;
        public static readonly int[] Stand = MotionSpec.Stand;
        public static readonly int[] TableC = MotionSpec.TableC;
        public const int JumpMotion = MotionSpec.JumpMotion, FallMotion = MotionSpec.FallMotion;
        public static readonly int[] JumpUp = MotionSpec.JumpUp, FallDown = MotionSpec.FallDown, Landing = MotionSpec.Landing;
        public const int LadderMotion = MotionSpec.LadderMotion;

        static readonly int[][] single = { new[] { 0 }, new[] { 1 }, new[] { 2 }, new[] { 3 }, new[] { 4 }, new[] { 5 } };

        public static int[] Single(int step) => single[System.Math.Max(0, System.Math.Min(step, single.Length - 1))];

        public static int Step(int[] table, double seconds, bool loop = true)
        {
            long tick = (long)System.Math.Floor(seconds / MotionSpec.Tick);
            if (!loop) return table[(int)System.Math.Min(tick, table.Length - 1)];
            return table[(int)(tick % table.Length)];
        }
    }
}
