using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class HudWindowsTests
    {
        [Test]
        public void Points_below_1000_print_plain_even_when_negative()
        {
            Assert.AreEqual("999", HudWindows.Dots(999));
            Assert.AreEqual("-5", HudWindows.Dots(-5));
            Assert.AreEqual("-1000", HudWindows.Dots(-1000), "t_dots.py: sqaa.a(J) 0x2618420");
            Assert.AreEqual("1.000", HudWindows.Dots(1000));
        }

        [Test]
        public void Points_are_grouped_with_dots()
        {
            Assert.AreEqual("12.345", HudWindows.Dots(12345));
            Assert.AreEqual("0", HudWindows.Dots(0));
        }
    }
}
