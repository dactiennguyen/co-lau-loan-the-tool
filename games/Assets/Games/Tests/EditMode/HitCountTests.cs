using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class HitCountTests
    {
        [Test]
        public void Struck_merges_e_and_f_like_sqll_a34()
        {
            int[][] rows =
            {
                new[] { 0, 15, 15, 0 }, new[] { 0, 32, 32, 0 },
                new[] { 1, 4, 1, 0 }, new[] { 1, 10, 1, 9 }, new[] { 1, 15, 1, 14 }, new[] { 1, 16, 1, 15 }, new[] { 1, 20, 1, 19 }, new[] { 1, 32, 1, 31 },
                new[] { 5, 4, 4, 1 }, new[] { 5, 10, 5, 0 }, new[] { 5, 15, 5, 10 }, new[] { 5, 16, 5, 11 }, new[] { 5, 20, 5, 15 }, new[] { 5, 32, 5, 27 },
                new[] { 9, 4, 4, 5 }, new[] { 9, 10, 9, 0 }, new[] { 9, 15, 9, 6 }, new[] { 9, 16, 9, 7 }, new[] { 9, 20, 9, 11 }, new[] { 9, 32, 9, 23 },
                new[] { 10, 4, 4, 6 }, new[] { 10, 10, 10, 0 }, new[] { 10, 15, 10, 0 }, new[] { 10, 16, 10, 6 }, new[] { 10, 20, 10, 10 }, new[] { 10, 32, 10, 22 },
                new[] { 11, 4, 4, 7 }, new[] { 11, 10, 10, 1 }, new[] { 11, 15, 11, 0 }, new[] { 11, 16, 11, 0 }, new[] { 11, 20, 11, 9 }, new[] { 11, 32, 11, 21 },
                new[] { 15, 4, 4, 11 }, new[] { 15, 10, 10, 5 }, new[] { 15, 15, 15, 0 }, new[] { 15, 16, 15, 0 }, new[] { 15, 20, 15, 0 }, new[] { 15, 32, 15, 17 },
                new[] { 20, 4, 4, 16 }, new[] { 20, 10, 10, 10 }, new[] { 20, 15, 15, 5 }, new[] { 20, 16, 16, 4 }, new[] { 20, 20, 20, 0 }, new[] { 20, 32, 20, 12 },
                new[] { 30, 4, 4, 26 }, new[] { 30, 10, 10, 20 }, new[] { 30, 15, 15, 15 }, new[] { 30, 16, 16, 14 }, new[] { 30, 20, 20, 10 }, new[] { 30, 32, 30, 0 },
            };
            foreach (int[] r in rows)
            {
                var c = new HitCount();
                c.Struck(r[0], false);
                c.Struck(r[1], false);
                Assert.AreEqual((r[2], r[3]), (c.Left, c.Queued), "a34_grid.out: e=" + r[0] + " a34(n=" + r[1] + ")");
            }
        }

        [Test]
        public void A_new_hit_drops_the_old_queue_and_sets_aa_to_its_own_z()
        {
            var c = new HitCount();
            c.Struck(3, true);
            c.Struck(20, false);
            Assert.AreEqual((3, 17, false), (c.Left, c.Queued, c.Rush), "a34_grid_f.out: 3 9 20 -> 3 17");
            c.Struck(4, true);
            Assert.AreEqual((3, 0, true), (c.Left, c.Queued, c.Rush), "a34_grid_f.out: 3 3 4 -> 3 0; aa = z");
        }

        [Test]
        public void Struck_15_reacts_on_tick_6_and_runs_out_on_tick_15()
        {
            var c = new HitCount();
            c.Struck(15, false);
            for (int t = 1; t <= 20; t++)
            {
                Assert.AreEqual(t == 6, c.Step(), "react_e2e.out #0 T" + t);
                Assert.AreEqual(System.Math.Max(0, 15 - t), c.Left);
            }
        }

        [Test]
        public void Struck_32_reacts_on_tick_23()
        {
            var c = new HitCount();
            c.Struck(32, false);
            for (int t = 1; t <= 32; t++) Assert.AreEqual(t == 23, c.Step(), "react_e2e.out #1 T" + t);
        }

        [Test]
        public void A_rush_hit_never_reacts_and_clears_aa_when_it_runs_out()
        {
            var c = new HitCount();
            c.Struck(36, true);
            for (int t = 1; t <= 36; t++)
            {
                Assert.IsFalse(c.Step(), "react_e2e.out #2 T" + t);
                Assert.AreEqual(t < 36, c.Rush, "aa = 1 tới T35, T36 về 0");
            }
        }

        [Test]
        public void A_hit_under_10_never_reaches_9_on_a_step()
        {
            var c = new HitCount();
            c.Struck(8, false);
            for (int t = 1; t <= 10; t++) Assert.IsFalse(c.Step());
            c = new HitCount();
            c.Struck(10, false);
            Assert.IsTrue(c.Step(), "e 10 → 9 ở tick đầu");
        }

        [Test]
        public void At_zero_the_queue_reloads_e_with_aa_set_so_it_never_reacts()
        {
            var c = new HitCount();
            c.Struck(1, false);
            c.Struck(12, false);
            Assert.AreEqual((1, 11), (c.Left, c.Queued));
            Assert.IsFalse(c.Step());
            Assert.AreEqual((11, 0, true), (c.Left, c.Queued, c.Rush), "e_probe_f.out: e 1 → 0, f > 0 → aa = 1, e = f, f = 0");
            for (int t = 0; t < 11; t++) Assert.IsFalse(c.Step(), "aa = 1: e 10 → 9 không phản ứng");
            Assert.AreEqual((0, false), (c.Left, c.Rush), "e_probe_f.out: f = 0 → aa = 0");
        }
    }
}
