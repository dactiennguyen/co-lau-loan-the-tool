using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class VsSparkTests
    {
        [Test]
        public void The_sparkle_matches_sqeo_tick_by_tick()
        {
            var s = new VsSpark();
            var seen = new List<(int frame, int count, int spread)> { (s.Frame, s.Count, s.Spread) };
            for (int i = 0; i < 10; i++)
            {
                s.Step();
                seen.Add((s.Frame, s.Count, s.Spread));
            }
            CollectionAssert.AreEqual(new[]
            {
                (0, 1, 0), (1, 1, 0), (1, 1, 0), (2, 8, 0), (2, 8, 0), (1, 8, 5), (1, 8, 5), (0, 8, 10), (0, 8, 10), (0, 0, 15), (0, 0, 15),
            }, seen);
        }

        [Test]
        public void The_burst_spreads_to_eight_points()
        {
            var s = new VsSpark();
            for (int i = 0; i < 5; i++) s.Step();
            var points = new List<(int, int)>();
            for (int i = 0; i < s.Count; i++) points.Add(s.Offset(i));
            CollectionAssert.AreEqual(new[] { (5, 0), (0, 5), (-5, 0), (0, -5), (5, 5), (5, -5), (-5, 5), (-5, -5) }, points);
        }

        [Test]
        public void The_dialog_runs_the_sparkle_every_tick_until_it_closes()
        {
            var m = new VsDialogModel();
            for (int i = 0; i < 9; i++) m.Step();
            Assert.IsTrue(m.Spark.Done);
            Assert.AreEqual(0, m.Spark.Count);
        }
    }
}
