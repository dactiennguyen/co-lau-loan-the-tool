using Games.Core.Auth;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Lựa chọn đang có của màn Tạo nhân vật (<see cref="CharacterDraft"/>).</summary>
    public class CharacterDraftTests
    {
        static CharacterDraft New() => new CharacterDraft(CharacterOptionSet.Default());

        [Test]
        public void Starts_at_the_first_choice_of_every_row_and_offers_all_six_rows()
        {
            CharacterDraft d = New();
            CharacterOptionSet options = CharacterOptionSet.Default();
            for (int row = 0; row < CharacterOptionSet.Rows; row++)
            {
                Assert.AreEqual(0, d.Index(row), "hàng " + row);
                Assert.AreEqual(options.Count(row, CharacterChoice.Male), d.Count(row), "hàng " + row);
                Assert.Greater(d.Count(row), 1, "hàng " + row + " phải có lựa chọn");
                Assert.AreEqual(options.Get(row, 0, CharacterChoice.Male).name, d.Value(row));
            }
            Assert.IsNull(d.Check());
        }

        [Test]
        public void Changing_gender_restarts_face_and_hair_and_keeps_colours_and_element()
        {
            CharacterDraft d = New();
            Assert.IsTrue(d.Pick(CharacterOptionSet.Face, 2));
            Assert.IsTrue(d.Pick(CharacterOptionSet.Hair, 1));
            Assert.IsTrue(d.Pick(CharacterOptionSet.HairColor, 7));
            Assert.IsTrue(d.Pick(CharacterOptionSet.Skin, 3));
            Assert.IsTrue(d.Pick(CharacterOptionSet.Element, 2));

            Assert.IsTrue(d.Pick(CharacterOptionSet.Gender, 1));
            Assert.AreEqual(CharacterChoice.Female, d.Gender);
            Assert.AreEqual((0, 0), (d.Look.face, d.Look.hair));
            Assert.AreEqual((7, 3, 2), (d.Look.hairTint, d.Look.skin, d.Look.element));
            CharacterOptionSet options = CharacterOptionSet.Default();
            Assert.AreEqual(options.Get(CharacterOptionSet.Hair, 0, CharacterChoice.Female).name, d.Value(CharacterOptionSet.Hair));
            Assert.AreEqual(options.Get(CharacterOptionSet.Face, 0, CharacterChoice.Female).name, d.Value(CharacterOptionSet.Face));
            Assert.IsNull(d.Check());
        }

        [Test]
        public void Steps_stop_at_both_ends_and_picks_outside_the_list_change_nothing()
        {
            CharacterDraft d = New();
            int row = CharacterOptionSet.Face, last = d.Count(row) - 1;
            Assert.IsFalse(d.CanStep(row, -1));
            Assert.IsFalse(d.Step(row, -1));
            while (d.Step(row, 1)) { }
            Assert.AreEqual(last, d.Index(row));
            Assert.IsFalse(d.CanStep(row, 1));

            Assert.IsFalse(d.Pick(row, last), "đang chọn sẵn");
            Assert.IsFalse(d.Pick(row, last + 1));
            Assert.IsFalse(d.Pick(row, -1));
            Assert.IsFalse(d.Pick(CharacterOptionSet.Rows, 0), "không có hàng này");
            Assert.IsFalse(d.Step(row, 0));
            Assert.AreEqual(last, d.Index(row));
        }
    }
}
