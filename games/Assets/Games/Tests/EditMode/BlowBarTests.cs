using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ: <c>sqll.a_</c> 0x11e6dc0, <c>Y.b = clamp(⌊h()·179 / sqjr.i⌋, 1, 179)</c>, <c>h()</c> là
    /// giây nguyên (0xa0d854); giả lập: 15 s → 89, 29 s → 173, 30 s trở lên → 179.
    /// </summary>
    public class BlowBarTests
    {
        [TestCase(0, 30, 1)]
        [TestCase(999, 30, 1)]
        [TestCase(1000, 30, 5)]
        [TestCase(15000, 30, 89)]
        [TestCase(29999, 30, 173)]
        [TestCase(30000, 30, 179)]
        [TestCase(45000, 30, 179)]
        [TestCase(12000, 25, 85)]
        [TestCase(5000, 0, 179)]
        public void Width_counts_whole_seconds_times_179_over_the_period_clamped_1_to_179(int elapsedMs, int periodS, int width)
        {
            Assert.AreEqual(width, BlowBar.Width(elapsedMs, periodS * 1000));
        }

        [Test]
        public void Only_179_is_full()
        {
            Assert.IsFalse(BlowBar.Full(178));
            Assert.IsTrue(BlowBar.Full(179));
        }
    }
}
