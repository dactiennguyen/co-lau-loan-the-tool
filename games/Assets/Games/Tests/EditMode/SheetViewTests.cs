using Games.Core.Art;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class SheetViewTests
    {
        [Test]
        public void Sheet_anchor_halves_are_integer()
        {
            var a = new FxAction { Width = 170, Height = 62, Anchor = FxAction.HCenter | FxAction.VCenter };
            Assert.AreEqual((265f - 42, 100f - 15), SheetView.Origin(a, a.Anchor, 265, 100, 2), "85 >> 1 = 42, 31 >> 1 = 15");
            var b = new FxAction { Width = 170, Height = 62, Anchor = FxAction.Right | FxAction.Bottom };
            Assert.AreEqual((265f - 85, 100f - 31), SheetView.Origin(b, b.Anchor, 265, 100, 2));
        }
    }
}
