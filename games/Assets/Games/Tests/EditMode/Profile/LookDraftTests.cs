using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Profile;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Ngoại hình đang chọn của cửa sổ Ngoại hình (<see cref="LookDraft"/>).</summary>
    public class LookDraftTests
    {
        static Appearance Female() => new Appearance { gender = 1, face = 2, hair = 1, skin = 3, hairTint = 5, element = 2 };

        [Test]
        public void Rows_follow_the_original_order_and_use_the_character_creation_lists_of_the_gender()
        {
            CollectionAssert.AreEqual(new[] { CharacterOptionSet.Hair, CharacterOptionSet.HairColor, CharacterOptionSet.Face, CharacterOptionSet.Skin },
                LookDraft.Rows);
            CharacterOptionSet options = CharacterOptionSet.Default();
            var d = new LookDraft(Female(), options);
            Assert.AreEqual(options.Count(CharacterOptionSet.Hair, CharacterChoice.Female), d.Count(CharacterOptionSet.Hair));
            Assert.AreEqual(options.Get(CharacterOptionSet.Face, 2, CharacterChoice.Female).name, d.Value(CharacterOptionSet.Face));
            Assert.AreEqual(CharacterOptionSpec.HairColors.Count, d.Count(CharacterOptionSet.HairColor));
        }

        [Test]
        public void Gender_and_element_cannot_change_and_steps_stop_at_the_ends()
        {
            var d = new LookDraft(Female(), CharacterOptionSet.Default());
            Assert.IsFalse(d.Step(CharacterOptionSet.Gender, -1));
            Assert.IsFalse(d.Step(CharacterOptionSet.Element, 1));
            Assert.AreEqual((1, 2), (d.Current.gender, d.Current.element));
            Assert.IsFalse(d.Changed);

            int last = d.Count(CharacterOptionSet.Hair) - 1;
            while (d.Step(CharacterOptionSet.Hair, 1)) { }
            Assert.AreEqual(last, d.Index(CharacterOptionSet.Hair));
            Assert.IsFalse(d.CanStep(CharacterOptionSet.Hair, 1));
            while (d.Step(CharacterOptionSet.Hair, -1)) { }
            Assert.AreEqual(0, d.Index(CharacterOptionSet.Hair));
            Assert.IsFalse(d.CanStep(CharacterOptionSet.Hair, -1));
        }

        [Test]
        public void A_swatch_picks_its_choice_directly_and_the_saved_one_stays_known()
        {
            var d = new LookDraft(Female(), CharacterOptionSet.Default());
            Assert.IsTrue(d.Pick(CharacterOptionSet.HairColor, 9));
            Assert.AreEqual((9, 5), (d.Index(CharacterOptionSet.HairColor), d.SavedIndex(CharacterOptionSet.HairColor)));
            Assert.IsTrue(d.Changed);
            Assert.IsFalse(d.Pick(CharacterOptionSet.HairColor, 9), "ô đang chọn");
            Assert.IsFalse(d.Pick(CharacterOptionSet.HairColor, d.Count(CharacterOptionSet.HairColor)), "ngoài danh sách");
            Assert.IsFalse(d.Pick(CharacterOptionSet.Skin, -1));
            Assert.IsFalse(d.Pick(CharacterOptionSet.Gender, 0), "giới tính không đổi được");
            Assert.AreEqual(1, d.Current.gender);
            Assert.AreSame(CharacterOptionSet.Default().Get(CharacterOptionSet.Skin, 2, CharacterChoice.Female).name, d.Choice(CharacterOptionSet.Skin, 2).name);
            Assert.IsTrue(d.Pick(CharacterOptionSet.HairColor, 5));
            Assert.IsFalse(d.Changed, "chọn lại màu đang lưu là không đổi");
        }

        [Test]
        public void Swatch_fill_averages_the_dark_half_for_hair_and_drops_glare_for_skin()
        {
            Assert.AreEqual(LookSwatch.Empty, LookSwatch.Fill(new uint[0], true));
            Assert.AreEqual(LookSwatch.Empty, LookSwatch.Fill(null, false));
            Assert.AreEqual(0x123456u, LookSwatch.Fill(new uint[] { 0xFF123456 }, true), "một màu: chính màu đó, bỏ alpha");
            Assert.AreEqual(0xFAFAFAu, LookSwatch.Fill(new uint[] { 0xFAFAFA }, false), "da: luôn giữ ít nhất một màu dù quá sáng");
            // Độ sáng 0, 100, 200, 250, 255 (xám): tóc lấy 3 màu tối nhất, da bỏ 250 và 255.
            uint[] greys = { 0xFAFAFA, 0x000000, 0xFFFFFF, 0x646464, 0xC8C8C8 };
            Assert.AreEqual(0x646464u, LookSwatch.Fill(greys, true));
            Assert.AreEqual(0x646464u, LookSwatch.Fill(new uint[] { 0xFAFAFA, 0x000000, 0xFFFFFF, 0x646464, 0xC8C8C8 }, false));
            Assert.AreEqual(0x321E0Au, LookSwatch.Fill(new uint[] { 0x643C14, 0x000000, 0xF0F0F0 }, true), "trung bình từng kênh của hai màu tối");
            Assert.AreEqual(76, LookSwatch.Luminance(0xFF0000));
            Assert.AreEqual(225, LookSwatch.Luminance(0xE1E1E1));
            Assert.AreEqual(0x707070u, LookSwatch.Fill(new uint[] { 0x000000, 0xE1E1E1 }, false), "sáng đúng 225 thì còn giữ");
        }

        [Test]
        public void Changed_tracks_any_row_and_default_goes_back()
        {
            var d = new LookDraft(Female(), CharacterOptionSet.Default());
            Assert.IsTrue(d.Step(CharacterOptionSet.Skin, 1));
            Assert.IsTrue(d.Changed);
            Assert.IsTrue(d.Step(CharacterOptionSet.Skin, -1));
            Assert.IsFalse(d.Changed, "về đúng lựa chọn cũ là không đổi");
            d.Step(CharacterOptionSet.HairColor, 1);
            d.Step(CharacterOptionSet.Face, -1);
            Assert.IsTrue(d.Changed);
            d.Reset();
            Assert.IsFalse(d.Changed);
            Assert.AreEqual((2, 5), (d.Current.face, d.Current.hairTint));

            d.Step(CharacterOptionSet.Face, 1);
            Appearance saved = d.Current.Clone();
            d.Rebase(saved);
            Assert.IsFalse(d.Changed);
            Assert.AreEqual(3, d.Original.face);
        }
    }
}
