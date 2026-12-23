using Games.Core.Battle.Rules;
using NUnit.Framework;

namespace Games.Tests
{
    public class FighterTests
    {
        [Test]
        public void NoBonusSourceYet()
        {
            Assert.AreEqual(0, new Fighter().HpBonus);
            Assert.AreEqual(3, new Fighter { HpBonus = 3 }.Clone().HpBonus);
        }
    }
}
