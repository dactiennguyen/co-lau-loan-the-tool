using Games.Core.Battle;
using Games.Core.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class ComboStarsTests
    {
        [Test]
        public void Combo_stars_grow_3_per_tick_until_25_plus_5_n()
        {
            Assert.AreEqual(35, ComboStars.End(2));
            Assert.AreEqual(3, ComboStars.Radius(0));
            Assert.IsTrue(ComboStars.Alive(10, 2));
            Assert.AreEqual(33, ComboStars.Radius(10));
            Assert.IsFalse(ComboStars.Alive(11, 2));
            Assert.AreEqual(40, ComboStars.End(3));
        }

        [Test]
        public void Combo_label_position_follows_sqmx_c64()
        {
            Assert.AreEqual((78, -7), ComboCounter.Place(new ComboRun(0, 0, 1, 1, 3)), "c(2, r, c, 1, 3): x (c + 1)*42 - 6, y r*42 - 7");
            Assert.AreEqual((105, -7), ComboCounter.Place(new ComboRun(0, 0, 1, 1, 4)), "len 4: (c + 2)*42 - 21");
            Assert.AreEqual((162, 35), ComboCounter.Place(new ComboRun(0, 0, 4, 3, 1)), "vertical len 3: x c*42 - 6, y (r + 1)*42 - 7");
            Assert.AreEqual((162, 63), ComboCounter.Place(new ComboRun(0, 0, 4, 4, 1)));
            Assert.AreEqual(BattleParticleSpec.ComboLabelDrop, ComboStars.LabelTop(0, 0));
            Assert.AreEqual(BattleParticleSpec.ComboLabelDrop - 5, ComboStars.LabelTop(0, 5), "sqnn draws at b - e, e + 1 per tick");
            Assert.IsFalse(ComboStars.LabelShown(11, 2), "label needs sqel.d (stars alive)");
            Assert.IsTrue(ComboStars.LabelShown(12, 3));
            Assert.IsFalse(ComboStars.LabelShown(13, 5), "sqnn life 12");
        }
    }
}
