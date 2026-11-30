using System;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class CharacterGenderTests
    {
        [Test]
        public void Each_gender_has_its_own_three_hairs_and_five_faces()
        {
            CharacterOptionSet o = CharacterOptionSet.Default();
            Assert.AreEqual(3, o.Count(CharacterOptionSet.Hair, CharacterChoice.Male));
            Assert.AreEqual(3, o.Count(CharacterOptionSet.Hair, CharacterChoice.Female));
            Assert.AreEqual(5, o.Count(CharacterOptionSet.Face, CharacterChoice.Male));
            Assert.AreEqual(5, o.Count(CharacterOptionSet.Face, CharacterChoice.Female));
            Assert.AreEqual(50100, o.Get(CharacterOptionSet.Hair, 0, CharacterChoice.Male).sheet);
            Assert.AreEqual(50000, o.Get(CharacterOptionSet.Hair, 0, CharacterChoice.Female).sheet);
            CollectionAssert.AreEqual(CharacterOptionSpec.MaleHair, o.Choices(CharacterOptionSet.Hair, CharacterChoice.Male).ConvertAll(x => x.sheet));
            CollectionAssert.AreEqual(CharacterOptionSpec.FemaleFaces, o.Choices(CharacterOptionSet.Face, CharacterChoice.Female).ConvertAll(x => x.sheet));
        }

        [Test]
        public void The_gender_row_picks_whose_list_is_checked()
        {
            CharacterOptionSet o = CharacterOptionSet.Default();
            var female = new Appearance { gender = 1, hair = 2, face = 4 };
            Assert.AreEqual(CharacterChoice.Female, CharacterOptionSet.GenderOf(female));
            Assert.IsNull(o.Check(female));
            Assert.IsNotNull(o.Check(new Appearance { gender = 1, hair = 3 }), "only three female hairs");
        }

        [Test]
        public void Rows_are_shown_in_the_order_of_the_game_screen()
        {
            CollectionAssert.AreEqual(new[] { "Giới Tính", "Hệ", "Khuôn Mặt", "Kiểu Tóc", "Màu Tóc", "Màu Da" },
                Array.ConvertAll(CharacterOptionSet.DisplayOrder, r => CharacterOptionSpec.Titles[r]));
        }
    }
}
