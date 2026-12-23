using System;
using Games.Core.Controls;
using NUnit.Framework;

namespace Games.Tests
{
    public class ControlsTests
    {
        static float Length((float x, float y) v) => (float)Math.Sqrt(v.x * v.x + v.y * v.y);

        [Test]
        public void The_stick_stays_still_inside_the_dead_zone_and_tops_out_at_one()
        {
            Assert.AreEqual((0f, 0f), Stick.Value(10, 0, 100));
            Assert.AreEqual(1f, Length(Stick.Value(300, 400, 100)), 1e-5);
            Assert.AreEqual(0.5f, Length(Stick.Value(0, 57.5f, 100)), 1e-5);
            Assert.AreEqual((0f, 0f), Stick.Value(50, 50, 0));
        }

        [Test]
        public void Diagonal_keys_move_at_the_same_speed_and_opposite_keys_cancel()
        {
            Assert.AreEqual(1f, Length(Stick.Keys(false, true, false, true)), 1e-5);
            Assert.AreEqual((0f, 0f), Stick.Keys(true, true, false, false));
            Assert.AreEqual((-1f, 0f), Stick.Keys(true, false, true, true));
        }

        [Test]
        public void The_knob_is_kept_on_the_ring()
        {
            Assert.AreEqual((30f, 40f), Stick.Clamp(30, 40, 100));
            (float x, float y) = Stick.Clamp(300, 400, 100);
            Assert.AreEqual(60, x, 1e-4);
            Assert.AreEqual(80, y, 1e-4);
        }

        [Test]
        public void A_press_is_seen_in_exactly_one_frame_even_if_released_at_once()
        {
            var latch = new ActionLatch();
            Assert.IsFalse(latch.Pressed(2, 1));
            latch.Down(2);
            latch.Up(2);
            Assert.IsFalse(latch.Pressed(2, 1), "frame 1 was already read before the press");
            Assert.IsTrue(latch.Pressed(2, 2));
            Assert.IsTrue(latch.Pressed(2, 2), "asking twice in the same frame");
            Assert.IsFalse(latch.Pressed(2, 3));
            Assert.IsFalse(latch.Held(2));
        }

        [Test]
        public void A_held_button_is_held_until_released()
        {
            var latch = new ActionLatch();
            latch.Down(0);
            Assert.IsTrue(latch.Pressed(0, 5));
            Assert.IsFalse(latch.Pressed(1, 5));
            Assert.IsFalse(latch.Pressed(0, 6));
            Assert.IsTrue(latch.Held(0));
            latch.Up(0);
            Assert.IsFalse(latch.Held(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => latch.Down(32));
        }
    }
}
