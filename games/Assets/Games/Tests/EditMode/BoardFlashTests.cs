using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class BoardFlashTests
    {
        [Test]
        public void The_frame_flash_plays_18_ticks_from_the_start_and_again_only_on_a_new_side()
        {
            var f = new BoardFlash();
            var seen = new List<float>();
            for (int i = 0; i < 20; i++)
            {
                seen.Add(f.Alpha);
                f.Step();
            }
            CollectionAssert.AreEqual(new[] { 1f, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1f / 3, 2f / 3, 1, 0, 1f / 3, 2f / 3, 0, 0 }, seen);
            Assert.IsFalse(f.Restart(0));
            Assert.AreEqual(0, f.Alpha);
            Assert.IsTrue(f.Restart(1));
            Assert.AreEqual(1, f.Alpha);
            Assert.IsFalse(f.Restart(1));
        }
    }
}
