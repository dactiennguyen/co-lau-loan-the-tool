using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleNumbersTests
    {
        [Test]
        public void Damage_number_follows_the_live_fighter()
        {
            Assert.AreEqual((342, 200), BattleNumbers.Anchor(300, 200, 84, 0), "sqeu.a4: f.d_() + f.m()/2, f.l() − e");
            Assert.AreEqual((342, 197), BattleNumbers.Anchor(300, 200, 84, 3));
            Assert.AreEqual((352, 197), BattleNumbers.Anchor(310, 200, 85, 3), "người dời thì số dời theo, nửa chia nguyên");
        }
    }
}
