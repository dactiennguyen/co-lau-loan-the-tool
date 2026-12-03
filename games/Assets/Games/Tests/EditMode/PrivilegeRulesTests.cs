using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class PrivilegeRulesTests
    {
        [Test]
        public void Texts_match_com_g_t_sqr_for_RECHARGE_MONTHLY()
        {
            Assert.AreEqual("12.345 Lượng", PrivilegeRules.RowTitle(12345));
            Assert.AreEqual("100 Lượng", PrivilegeRules.RowTitle(100));
            Assert.AreEqual("Đã nạp 0 Lượng", PrivilegeRules.Progress(0));
            Assert.AreEqual("Đã nạp 1.500 Lượng", PrivilegeRules.Progress(1500));
        }

        [Test]
        public void Fraction_matches_sqfv_a_JJJ_in_the_emulator()
        {
            Assert.AreEqual(0f, PrivilegeRules.Fraction(0, 0, 100));
            Assert.AreEqual(0.5f, PrivilegeRules.Fraction(50, 0, 100));
            Assert.AreEqual(0.5f, PrivilegeRules.Fraction(150, 100, 200));
            Assert.AreEqual(0f, PrivilegeRules.Fraction(100, 100, 200));
            Assert.AreEqual(1f, PrivilegeRules.Fraction(5, 10, 10));
            Assert.AreEqual(0.99f, PrivilegeRules.Fraction(199, 100, 200), 1e-6f);
        }

        [Test]
        public void Bar_matches_sqs_o_in_the_emulator()
        {
            int[] needs = { 100, 200, 300 };
            Assert.AreEqual((0f, "0/100"), PrivilegeRules.Bar(0, needs));
            Assert.AreEqual((0.5f, "50/100"), PrivilegeRules.Bar(50, needs));
            Assert.AreEqual((0f, "100/200"), PrivilegeRules.Bar(100, needs));
            Assert.AreEqual((0.5f, "250/300"), PrivilegeRules.Bar(250, needs));
            Assert.AreEqual((1f, "Tối đa"), PrivilegeRules.Bar(300, needs));
            Assert.AreEqual((1f, "Tối đa"), PrivilegeRules.Bar(400, needs));
        }

        [Test]
        public void Status_line_and_claimable_follow_sqs_n()
        {
            Assert.IsTrue(PrivilegeRules.AnyClaimable(new[] { 2, 1, 0 }));
            Assert.IsFalse(PrivilegeRules.AnyClaimable(new[] { 2, 0, 0 }));
            Assert.AreEqual("Có phần thưởng đang chờ nhận", PrivilegeRules.Status(true));
            Assert.AreEqual("Chưa có phần thưởng nào nhận được", PrivilegeRules.Status(false));
        }

        [Test]
        public void End_time_uses_the_game_pattern_in_Vietnam_time()
        {
            Assert.AreEqual("Kết thúc vào lúc: 23:59:59 31/12/2026", PrivilegeRules.EndsAt(1798736399000));
            Assert.AreEqual(PrivilegeSpec.EndFormat, "HH:mm:ss dd/MM/yyyy");
        }
    }
}
