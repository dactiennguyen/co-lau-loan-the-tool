using Games.Core.Art;
using NUnit.Framework;

namespace Games.Tests
{
    public class CharacterLookTests
    {
        [Test]
        public void Five_layers_in_the_game_order_hat_replaces_hair_empty_slots_draw_defaults()
        {
            var worn = new CharacterLook { gender = 1, face = 60100, hair = 50000, hat = 97400, clothing = 77400, weapon = 83100 };
            CollectionAssert.AreEqual(new[] { 99000, 60100, 97400, 77400, 83100 }, worn.Layers());
            worn.hideHat = true;
            Assert.AreEqual(50000, worn.Layers()[2], "Ẩn Nón: vẽ tóc");
            var fresh = new CharacterLook { gender = 0, face = 60300, hair = 50100 };
            CollectionAssert.AreEqual(new[] { 99000, 60300, 50100, 79800, 89900 }, fresh.Layers());
            fresh.gender = 1;
            Assert.AreEqual(79900, fresh.Layers()[3]);
            Assert.AreEqual(89900, new CharacterLook { weapon = -1 }.Layers()[4], "ô trống là số < 1");
        }
    }
}
