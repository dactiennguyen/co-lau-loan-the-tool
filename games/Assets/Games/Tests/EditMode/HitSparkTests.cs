using Games.Core.Battle;
using NUnit.Framework;

namespace Games.Tests
{
    public class HitSparkTests
    {
        sealed class Zero : System.Random
        {
            public override int Next(int max) => 0;
            public override int Next(int min, int max) => 0;
        }

        [Test]
        public void A_spark_waits_glides_a_quarter_and_an_eighth_of_the_gap_then_drops_forty_below_its_target()
        {
            var s = new HitSpark(235, 379, 300, 420, 2, 0, new Zero());
            var path = new System.Collections.Generic.List<(int, int)>();
            bool firstVisible = false;
            for (int t = 0; t < 80 && !s.Done; t++)
            {
                s.Step();
                if (t == 1) firstVisible = s.Visible;
                path.Add((s.X, s.Y));
            }
            Assert.IsTrue(firstVisible);
            Assert.AreEqual((235, 379), path[1]);
            Assert.AreEqual((251, 384), path[2]);
            Assert.AreEqual((263, 388), path[3]);
            Assert.AreEqual((300, 419), path[23]);
            Assert.AreEqual((300, 424), path[24]);
            Assert.AreEqual((300, 459), path[29]);
            Assert.AreEqual((300, 460), path[30]);
            Assert.IsTrue(s.Done);
        }
    }
}
