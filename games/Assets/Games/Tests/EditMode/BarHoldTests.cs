using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class BarHoldTests
    {
        [Test]
        public void Merge_is_sqll_g_take_when_empty_average_when_shorter_keep_when_longer()
        {
            int[][] rows =
            {
                new[] { 0, 10, 10 }, new[] { 0, 16, 16 }, new[] { 5, 10, 7 }, new[] { 7, 10, 8 }, new[] { 9, 10, 9 }, new[] { 10, 10, 10 },
                new[] { 22, 10, 22 }, new[] { 16, 26, 21 }, new[] { 25, 26, 25 }, new[] { 3, 0, 3 }, new[] { 0, 0, 0 }, new[] { -4, 1, -2 },
                new[] { 1, 26, 13 },
            };
            foreach (int[] r in rows) Assert.AreEqual(r[2], BarHold.Merge(r[0], r[1]), "g.out: l=" + r[0] + " g(" + r[1] + ")");
        }

        [Test]
        public void One_tick_holds_only_the_side_d_while_l_is_positive()
        {
            foreach (int d in new[] { 0, 1 })
            {
                foreach (int l in new[] { 0, 1, 2, 3, 10 })
                {
                    var h = new BarHold();
                    h.Struck(d, l);
                    bool held0 = h.Consume(0), held1 = h.Consume(1);
                    Assert.AreEqual(d == 0 && l > 0, held0, "gate.out d=" + d + " l=" + l);
                    Assert.AreEqual(d == 1 && l > 0, held1, "gate.out d=" + d + " l=" + l);
                    Assert.AreEqual(l > 0 ? l - 1 : 0, h.Ticks);
                }
            }
        }

        [Test]
        public void A_hit_on_side_1_with_10_holds_its_bars_T1_to_T10_while_side_0_runs_then_both_run_from_T11()
        {
            var h = new BarHold();
            h.Struck(1, 10);
            for (int t = 1; t <= 13; t++)
            {
                int before = h.Ticks;
                Assert.IsFalse(h.Consume(0), "T" + t + " bên 0 chạy");
                Assert.AreEqual(t <= 10, h.Consume(1), "T" + t + " bên 1");
                Assert.AreEqual(t <= 10 ? before - 1 : 0, h.Ticks, "gate.out multi tick T" + t);
            }
        }

        [Test]
        public void Bars_of_4001_merges_without_moving_the_side_and_a_new_hit_moves_it()
        {
            var h = new BarHold();
            h.Bars(10);
            Assert.AreEqual((0, 10), (h.Side, h.Ticks), "trận chưa có đòn: d = 0");
            h = new BarHold();
            h.Struck(1, 16);
            h.Consume(0);
            h.Consume(1);
            Assert.AreEqual(15, h.Ticks);
            h.Bars(10);
            Assert.AreEqual((1, 15), (h.Side, h.Ticks), "4001 chỉ gọi g(10), không gọi a34");
            h.Struck(0, 26);
            Assert.AreEqual((0, 20), (h.Side, h.Ticks), "a56: d = bên bị đánh, g(26) gộp (15 + 26) / 2");
            Assert.IsTrue(h.Consume(0));
            Assert.IsFalse(h.Consume(1), "bên cũ chạy lại ngay tick sau");
        }
    }
}
