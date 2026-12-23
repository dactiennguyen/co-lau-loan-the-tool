using Games.Core.Battle.Presentation;
using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    public class VsDialogModelTests
    {
        [Test]
        public void Vs_portrait_centres_with_integer_halves()
        {
            Assert.AreEqual(4 + 0 + 4, VsDialogModel.PortraitX(4, 57), "o.a + (58 − 57)/2 + 4");
            Assert.AreEqual(4 + 1 + 4, VsDialogModel.PortraitX(4, 56));
            Assert.AreEqual(4 - 13 + 4, VsDialogModel.PortraitX(4, 85), "(58 − 85)/2 cắt về 0");
            Assert.AreEqual(4 + 5, VsDialogModel.PortraitY(81), "o.b + (92 − 81)/2");
            Assert.AreEqual(4 + 5 + 3, VsDialogModel.PortraitY(81, MobSpec.Label.SpriteDrop), "quái +3 trong sqkf.b");
        }
    }
}
