using Games.Core.Common;
using NUnit.Framework;

namespace Games.Tests
{
    // docs/app/auto-power-saver.md#macos-cửa-sổ-bị-che
    public class DrawGateTests
    {
        const float Frame = 1f / 60;

        static DrawGate Seen()
        {
            var g = new DrawGate();
            Assert.IsFalse(g.Tick(true, false, Frame));
            Assert.IsTrue(g.Draws);
            return g;
        }

        [Test]
        public void A_window_that_cannot_be_seen_is_not_drawn_until_it_shows_again()
        {
            DrawGate g = Seen();
            Assert.IsTrue(g.Tick(false, false, Frame), "vừa đổi");
            Assert.IsFalse(g.Draws);
            for (int i = 0; i < 1000; i++) Assert.IsFalse(g.Tick(false, false, Frame));
            Assert.IsTrue(g.Tick(true, false, Frame));
            Assert.IsTrue(g.Draws);
        }

        [Test]
        public void The_game_draws_while_it_opens_before_the_window_was_ever_seen()
        {
            var g = new DrawGate();
            for (int i = 0; i < 100; i++) Assert.IsFalse(g.Tick(false, false, Frame));
            Assert.IsTrue(g.Draws);
        }

        [Test]
        public void A_press_draws_for_a_moment_even_when_the_system_says_the_window_is_covered()
        {
            DrawGate g = Seen();
            g.Tick(false, false, Frame);
            Assert.IsTrue(g.Tick(false, true, Frame));
            Assert.IsTrue(g.Draws);
            Assert.IsFalse(g.Tick(false, false, DrawGate.InputHoldSeconds / 2));
            Assert.IsTrue(g.Draws);
            Assert.IsTrue(g.Tick(false, false, DrawGate.InputHoldSeconds));
            Assert.IsFalse(g.Draws);
        }

        [Test]
        public void A_press_before_the_window_was_covered_does_not_count()
        {
            DrawGate g = Seen();
            g.Tick(true, true, Frame);
            Assert.IsTrue(g.Tick(false, false, Frame));
            Assert.IsFalse(g.Draws);
        }
    }
}
