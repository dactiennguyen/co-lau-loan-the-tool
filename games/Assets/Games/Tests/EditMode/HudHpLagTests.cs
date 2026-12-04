using System.Collections.Generic;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class HudHpLagTests
    {
        [Test]
        public void Hp_trail_holds_12_updates_then_drops_3_per_update()
        {
            var lag = new HudHpLag();
            lag.Set(150);
            Assert.AreEqual(0, lag.Shown);
            lag.Set(75);
            var seen = new List<int>();
            for (int i = 0; i < 40; i++)
            {
                lag.Step();
                seen.Add(lag.Shown);
            }
            for (int i = 0; i < 12; i++) Assert.AreEqual(150, seen[i], "hold " + i);
            Assert.AreEqual(147, seen[12]);
            Assert.AreEqual(144, seen[13]);
            Assert.AreEqual(78, seen[35]);
            Assert.AreEqual(0, seen[36], "78 - 3 reaches the live width, the trail is cleared");
        }

        [Test]
        public void Hp_trail_second_hit_restarts_the_hold_and_keeps_the_old_width()
        {
            var lag = new HudHpLag();
            lag.Set(150);
            lag.Set(75);
            for (int i = 0; i < 5; i++) lag.Step();
            lag.Set(45);
            Assert.AreEqual(150, lag.Shown);
            for (int i = 0; i < 12; i++) lag.Step();
            Assert.AreEqual(150, lag.Shown);
            lag.Step();
            Assert.AreEqual(147, lag.Shown);
            lag.Set(60);
            Assert.AreEqual(147, lag.Shown, "a heal below the trail keeps it");
            lag.Set(150);
            Assert.AreEqual(0, lag.Shown);
        }
    }
}
