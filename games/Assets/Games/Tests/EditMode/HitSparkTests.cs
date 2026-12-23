using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class HitSparkTests
    {
        sealed class Zero : System.Random
        {
            public override int Next(int max) => 0;
            public override int Next(int min, int max) => 0;
        }

        [Test]
        public void A_spark_waits_glides_a_quarter_and_an_eighth_of_the_gap_then_drops_forty_below_its_target()
        {
            var s = new HitSpark(235, 379, 300, 420, 2, 0, new Zero());
            var path = new System.Collections.Generic.List<(int, int)>();
            bool firstVisible = false;
            for (int t = 0; t < 80 && !s.Done; t++)
            {
                s.Step();
                if (t == 1) firstVisible = s.Visible;
                path.Add((s.X, s.Y));
            }
            Assert.IsTrue(firstVisible);
            Assert.AreEqual((235, 379), path[1]);
            Assert.AreEqual((251, 384), path[2]);
            Assert.AreEqual((263, 388), path[3]);
            Assert.AreEqual((300, 419), path[23]);
            Assert.AreEqual((300, 424), path[24]);
            Assert.AreEqual((300, 459), path[29]);
            Assert.AreEqual((300, 460), path[30]);
            Assert.IsTrue(s.Done);
        }

        [Test]
        public void A_spark_frame_advances_every_tick_even_while_waiting_and_loops_the_13_tick_table()
        {
            var s = new HitSpark(235, 379, 300, 420, 30, 3, new Zero());
            var art = Games.Core.Art.FxSheet.Read(System.IO.File.ReadAllBytes(System.IO.Path.Combine(UnityEngine.Application.dataPath, "GameAssets/vfx/battle/9209.fx.bytes")));
            Games.Core.Art.FxAction a = art.Action(Games.Core.Battle.Presentation.BattleFighterSpec.Spark.Action);
            Assert.IsTrue(a.Loop);
            Assert.AreEqual(13, a.Length);
            var entries = new System.Collections.Generic.List<long>();
            for (int t = 0; t < 12; t++)
            {
                s.Step();
                entries.Add(s.Frame % a.Length);
            }
            CollectionAssert.AreEqual(new long[] { 4, 5, 6, 7, 8, 9, 10, 11, 12, 0, 1, 2 }, entries, "sqll.a_30 0x11edf18 gọi sqfa.a_ mỗi tick (lc_adv.py: o 3 → 12 → 0)");
            Assert.AreEqual(a.StepAt(s.Frame), a.Ticks[s.Frame % a.Length]);
        }

        sealed class ByBound : System.Random
        {
            readonly int _two, _drift, _fall;
            public ByBound(int two, int drift, int fall) { _two = two; _drift = drift; _fall = fall; }
            public override int Next(int max) => max == 2 ? _two : max == 20 ? _drift : max == 100 ? _fall : 0;
            public override int Next(int min, int max) => 0;
        }

        static readonly int[,] Emu000 = { { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 611, 650, 1 }, { 618, 655, 1 }, { 623, 659, 1 }, { 627, 662, 1 }, { 630, 665, 1 }, { 632, 668, 1 }, { 634, 670, 1 }, { 635, 672, 1 }, { 636, 674, 1 }, { 637, 676, 1 }, { 638, 677, 1 }, { 639, 678, 1 }, { 640, 679, 1 }, { 640, 680, 1 }, { 640, 681, 1 }, { 640, 682, 1 }, { 640, 683, 1 }, { 640, 684, 1 }, { 640, 685, 1 }, { 640, 686, 1 }, { 640, 687, 1 }, { 640, 688, 1 }, { 640, 689, 1 }, { 640, 694, 1 }, { 640, 699, 1 }, { 640, 705, 1 }, { 640, 712, 1 }, { 640, 720, 1 }, { 640, 729, 1 }, { 640, 730, 0 } };
        static readonly int[,] Emu1733 = { { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 612, 651, 1 }, { 620, 656, 1 }, { 626, 661, 1 }, { 630, 665, 1 }, { 633, 669, 1 }, { 635, 672, 1 }, { 637, 675, 1 }, { 639, 677, 1 }, { 640, 679, 1 }, { 640, 681, 1 }, { 640, 683, 1 }, { 640, 685, 1 }, { 640, 687, 1 }, { 640, 689, 1 }, { 642, 698, 1 }, { 645, 707, 1 }, { 647, 717, 1 }, { 647, 728, 1 }, { 647, 740, 1 }, { 647, 753, 1 }, { 647, 763, 0 } };
        static readonly int[,] Emu01999 = { { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 602, 645, 1 }, { 611, 650, 1 }, { 618, 655, 1 }, { 623, 659, 1 }, { 627, 662, 1 }, { 630, 665, 1 }, { 632, 668, 1 }, { 634, 670, 1 }, { 635, 672, 1 }, { 636, 674, 1 }, { 637, 676, 1 }, { 638, 677, 1 }, { 639, 678, 1 }, { 640, 679, 1 }, { 640, 680, 1 }, { 640, 681, 1 }, { 640, 682, 1 }, { 640, 683, 1 }, { 640, 684, 1 }, { 640, 685, 1 }, { 640, 686, 1 }, { 640, 687, 1 }, { 640, 688, 1 }, { 640, 689, 1 }, { 641, 703, 1 }, { 643, 717, 1 }, { 646, 732, 1 }, { 650, 748, 1 }, { 655, 765, 1 }, { 659, 783, 1 }, { 659, 802, 1 }, { 659, 822, 1 }, { 659, 829, 0 } };

        static void Follow(int[,] emu, System.Random rng, string log)
        {
            var s = new HitSpark(602, 645, 640, 690, 10, 0, rng);
            for (int t = 0; t < emu.GetLength(0); t++)
            {
                s.Step();
                Assert.AreEqual((emu[t, 0], emu[t, 1]), (s.X, s.Y), log + " T" + (t + 1));
                Assert.AreEqual(emu[t, 2] == 0, s.Done, log + " T" + (t + 1) + " F");
            }
        }

        [Test]
        public void A_spark_follows_sqlc_b_tick_by_tick_with_every_rand_at_zero()
        {
            Follow(Emu000, new Zero(), "fall_0_0_0.out");
        }

        [Test]
        public void A_spark_falls_to_a_random_spot_below_its_landing_with_drift_and_moves_again_on_the_landing_tick()
        {
            Follow(Emu1733, new ByBound(1, 7, 33), "fall_1_7_33.out");
            Follow(Emu01999, new ByBound(0, 19, 99), "fall_0_19_99.out");
        }

        [Test]
        public void The_fall_target_is_the_landing_spot_plus_rand_20_across_and_40_plus_rand_100_down()
        {
            var s = new HitSpark(602, 645, 640, 690, 0, 0, new ByBound(1, 7, 33));
            while (!s.Falling) s.Step();
            Assert.AreEqual((647, 763), (s.ToX, s.ToY), "0x11073f4 add w8, w8, 0x28; 0x11073ec mov w9, 0x64");
            Assert.AreEqual((642, 698), (s.X, s.Y), "tick tới nơi: bước |Δx|/14 + 1, |Δy|/10 + 1 rồi dời ngay");
        }

        [Test]
        public void Edge_is_sqll_a33_fill_end_of_the_bar()
        {
            int[][] rows =
            {
                new[] { 0, 600, 1000, 1106 }, new[] { 1, 600, 1000, 1071 }, new[] { 0, 0, 1000, 1000 }, new[] { 1, 0, 1000, 1177 },
                new[] { 0, 1000, 1000, 1177 }, new[] { 1, 1000, 1000, 1000 }, new[] { 0, 1500, 1000, 1177 }, new[] { 1, 1500, 1000, 1000 },
                new[] { 0, -5, 1000, 1000 }, new[] { 1, -5, 1000, 1177 }, new[] { 0, 5, 0, 1000 }, new[] { 1, 5, 0, 1177 },
                new[] { 0, 1, 3, 1059 }, new[] { 1, 1, 3, 1118 }, new[] { 0, 999, 1000, 1176 }, new[] { 1, 999, 1000, 1001 },
            };
            foreach (int[] r in rows)
                Assert.AreEqual((r[3], 26), HitSpark.Edge(1000, 20, 177, 12, r[0] == 1, r[1], r[2]), "a33.out z=" + r[0] + " cur=" + r[1] + " max=" + r[2]);
        }
    }
}
