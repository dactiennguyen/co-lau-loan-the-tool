using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class MapEntityArtTests
    {
        [Test]
        public void Mob_iq_comes_from_the_captured_s2c_43()
        {
            MapEntityArt art = MapEntityArt.Load();
            Assume.That(art, Is.Not.Null);
            MapEntityArt.MapMobs m1 = art.FindMap(1);
            Assert.IsNotNull(m1);
            var iq = new Dictionary<string, int>();
            foreach (MapEntityArt.Mob m in m1.mobs) iq[m.name] = m.iq;
            Assert.AreEqual(1, iq["Gà Điên"]);
            Assert.AreEqual(11, iq["Sơn Tặc"]);
            Assert.AreEqual("Siêu gà", BattleIq.Name(iq["Gà Điên"]));
            Assert.AreEqual("Bờm", BattleIq.Name(iq["Kẻ Gây Rối"]));
            Assert.AreEqual("Tốc chiến", BattleIq.Name(iq["Sơn Tặc"]));
            foreach (MapEntityArt.Mob s in m1.spawns) Assert.AreEqual(iq[s.name], s.iq, s.name);
        }
    }
}
