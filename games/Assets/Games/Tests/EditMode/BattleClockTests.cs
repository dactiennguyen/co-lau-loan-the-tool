using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleClockTests
    {
        [Test]
        public void The_clock_shows_whole_seconds_rounded_up()
        {
            Assert.AreEqual(6, BattleClock.Seconds(5400));
            Assert.IsFalse(BattleClock.Red(5400));
            Assert.AreEqual(5, BattleClock.Seconds(5000));
            Assert.IsTrue(BattleClock.Red(5000));
            Assert.AreEqual(1, BattleClock.Seconds(1));
            Assert.AreEqual(0, BattleClock.Seconds(0));
            Assert.AreEqual(30, BattleClock.Seconds(29001));
        }

        [Test]
        public void The_clock_keeps_the_last_number_when_time_goes_negative()
        {
            Assert.AreEqual(2, BattleClock.Shown(1500, 9));
            Assert.AreEqual(0, BattleClock.Shown(0, 1));
            Assert.AreEqual(1, BattleClock.Shown(-40, 1), "r < 0: giữ e");
            Assert.IsTrue(BattleClock.RedSeconds(5));
            Assert.IsFalse(BattleClock.RedSeconds(6));
        }
    }
}
