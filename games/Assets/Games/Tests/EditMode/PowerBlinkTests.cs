using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class PowerBlinkTests
    {
        static int[] Run(PowerBlink b, bool full, int steps)
        {
            var n = new int[steps];
            for (int t = 0; t < steps; t++)
            {
                b.Step(full);
                n[t] = b.Count;
            }
            return n;
        }

        [Test]
        public void Full_power_sets_n_to_1_then_counts_it_down_so_n_alternates_1_0_every_step()
        {
            CollectionAssert.AreEqual(new[] { 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0 }, Run(new PowerBlink(), true, 12), "ns.out side0 full: T0..T11");
        }

        [Test]
        public void Not_full_never_sets_n()
        {
            CollectionAssert.AreEqual(new int[12], Run(new PowerBlink(), false, 12), "ns.out both not full");
        }

        [Test]
        public void A_running_count_goes_down_one_per_step_before_full_is_looked_at()
        {
            var b = new PowerBlink();
            b.Step(true);
            Assert.AreEqual(1, b.Count);
            b.Step(true);
            Assert.AreEqual(0, b.Count, "n ≥ 1 → n−− (0x11e9998), không xét p()");
            b.Step(false);
            Assert.AreEqual(0, b.Count);
        }

        [Test]
        public void Hidden_is_n_at_least_1()
        {
            var b = new PowerBlink();
            Assert.IsFalse(b.Hidden, "a28n.out n = 0 → độ rộng nộ giữ nguyên");
            b.Step(true);
            Assert.IsTrue(b.Hidden, "a28n.out n ≥ 1 → độ rộng nộ −1, chỉ vẽ máng");
            b.Step(true);
            Assert.IsFalse(b.Hidden);
        }

        [Test]
        public void Full_is_sqce_p_power_at_least_max_including_0_of_0()
        {
            Assert.IsTrue(PowerBlink.Full(10, 10));
            Assert.IsTrue(PowerBlink.Full(12, 10), "ns.out both full x>w");
            Assert.IsFalse(PowerBlink.Full(5, 10));
            Assert.IsTrue(PowerBlink.Full(0, 0), "ns.out x=0 w=0: p() = x ≥ w đúng");
        }
    }
}
