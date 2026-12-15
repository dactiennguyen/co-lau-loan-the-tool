using Games.Core.Art;
using NUnit.Framework;

namespace Games.Tests
{
    public class CharacterLookTests
    {
        [Test]
        public void Five_layers_in_the_game_order_hat_replaces_hair_empty_slots_draw_defaults()
        {
            var worn = new CharacterLook { Gender = 1, Face = 60100, Hair = 50000, Hat = 97400, Clothing = 77400, Weapon = 83100 };
            CollectionAssert.AreEqual(new[] { 99000, 60100, 97400, 77400, 83100 }, worn.Layers());
            worn.HideHat = true;
            Assert.AreEqual(50000, worn.Layers()[2], "Ẩn Nón: vẽ tóc");
            var fresh = new CharacterLook { Gender = 0, Face = 60300, Hair = 50100 };
            CollectionAssert.AreEqual(new[] { 99000, 60300, 50100, 79800, 89900 }, fresh.Layers());
            fresh.Gender = 1;
            Assert.AreEqual(79900, fresh.Layers()[3]);
            Assert.AreEqual(89900, new CharacterLook { Weapon = -1 }.Layers()[4], "ô trống là số < 1");
        }

        // docs/app/character-sprites.md#cải-trang: sqbh.a 1.2.1 có cải trang thì không đặt ô 0–2, ô 3 là tấm cải trang, ô 4 vũ khí.
        [Test]
        public void A_costume_replaces_body_face_hair_and_clothing_but_keeps_the_weapon()
        {
            var look = new CharacterLook { Gender = 1, Face = 60100, Hair = 50000, Hat = 97400, Clothing = 77400, Weapon = 83100, Costume = 140700 };
            Assert.IsTrue(look.Costumed);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 140700, 83100 }, look.Layers());
            for (int slot = 0; slot < CostumeSpec.Layer; slot++) Assert.AreEqual(0, look.DefaultFor(slot), "không có tấm thay cho lớp " + slot);
            Assert.AreEqual(89900, new CharacterLook { Costume = 140800 }.Layers()[4], "không cầm vũ khí: kiếm gỗ như cũ");
            Assert.AreEqual(0, CharacterLook.RecolorChannel(CostumeSpec.Layer), "lớp cải trang không đổi màu tóc, da");
            look.Costume = CostumeSpec.None;
            CollectionAssert.AreEqual(new[] { 99000, 60100, 97400, 77400, 83100 }, look.Layers(), "cởi ra: năm lớp như cũ");
        }
    }
}
