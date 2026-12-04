using System.Collections.Generic;

namespace Games.Core.Map
{
    public static class CharacterMotion
    {
        static readonly int[][] SingleSteps = { new[] { 0 }, new[] { 1 }, new[] { 2 }, new[] { 3 }, new[] { 4 }, new[] { 5 } };

        public static IReadOnlyList<int> Single(int step) => SingleSteps[System.Math.Max(0, System.Math.Min(step, SingleSteps.Length - 1))];

        public static int Step(IReadOnlyList<int> table, double seconds, bool loop = true)
        {
            long tick = (long)System.Math.Floor(seconds / PhysicsSpec.Tick);
            if (!loop) return table[(int)System.Math.Min(tick, table.Count - 1)];
            return table[(int)(tick % table.Count)];
        }
    }
}
