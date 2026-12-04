using Games.Core.Common;
using NUnit.Framework;

namespace Games.Tests
{
    public class GameTextTests
    {
        [Test]
        public void Negative_numbers_are_not_grouped()
        {
            Assert.AreEqual("-5", GameText.Grouped(-5, "."));
            Assert.AreEqual("-999", GameText.Grouped(-999, "."));
            Assert.AreEqual("-1000", GameText.Grouped(-1000, "."));
            Assert.AreEqual("-1234567", GameText.Grouped(-1234567, "."));
            Assert.AreEqual("1.000", GameText.Grouped(1000, "."));
            Assert.AreEqual("999", GameText.Grouped(999, "."));
        }

        [Test]
        public void Grouped_numbers_match_sqte_a()
        {
            Assert.AreEqual("0", GameText.Grouped(0, "."));
            Assert.AreEqual("999", GameText.Grouped(999, "."));
            Assert.AreEqual("1.000", GameText.Grouped(1000, "."));
            Assert.AreEqual("12.345", GameText.Grouped(12345, "."));
            Assert.AreEqual("1.234.567", GameText.Grouped(1234567, "."));
        }

        [Test]
        public void Shorten_matches_com_f_sqa_a_in_the_emulator()
        {
            int W(char c) => c == 'A' ? 20 : c == 'B' ? 5 : c == '.' ? 4 : 10;
            int T(string s) { int w = 0; foreach (char c in s) w += W(c); return w; }
            int U(char c) => 10;
            int UT(string s) => s.Length * 10;
            Assert.AreEqual("CDEFGHIJKL", GameText.Shorten("CDEFGHIJKL", UT, U, 100), "vừa đúng 100: giữ nguyên");
            Assert.AreEqual("CDEFGH...", GameText.Shorten("CDEFGHIJKLMNOP", UT, U, 100));
            Assert.AreEqual("CDEFGHI...", GameText.Shorten("CDEFGHIJKLMNOP", UT, U, 101));
            Assert.AreEqual("CDEFG...", GameText.Shorten("CDEFGHIJKLMNOP", UT, U, 90));
            Assert.AreEqual("CD...", GameText.Shorten("CDEFGHIJKLMNOP", UT, U, 60));
            Assert.AreEqual(".", GameText.Shorten("ABCDEFGHIJKLMNOP", T, W, 25));
            Assert.AreEqual("..", GameText.Shorten("ABCDEFGHIJKLMNOP", T, W, 35));
            Assert.AreEqual("", GameText.Shorten("ABCDEFGHIJKLMNOP", T, W, 12));
            Assert.AreEqual("AAAA...", GameText.Shorten("AAAABBBBBBBBBBBB", T, W, 100));
            Assert.AreEqual("ABAB...", GameText.Shorten("ABABABABABABABABAB", T, W, 100));
        }
    }
}
