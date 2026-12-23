using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleGemTests
    {
        [Test]
        public void A_sword_crystal_arcs_up_then_accelerates_into_the_target()
        {
            var c = new CrystalFlight(300, 9, 837, 397, 1068, n => 10 % n);
            var path = new List<(int, int)>();
            int guard = 0;
            while (c.Visible && guard++ < 100)
            {
                c.Tick();
                path.Add((c.X, c.Y));
            }
            Assert.AreEqual((296, -5), path[0]);
            Assert.AreEqual((270, -170), path[12]);
            Assert.AreEqual((291, -149), path[13]);
            Assert.AreEqual((801, 361), path[30]);
            Assert.AreEqual(32, path.Count);
            Assert.AreEqual((837, 397), path[31]);
        }

        [Test]
        public void The_crystal_bends_away_from_the_half_the_target_sits_in()
        {
            Assert.AreEqual((480, 246), Mid(500, 300, 534, 300));
            Assert.AreEqual((520, 247), Mid(500, 300, 533, 300));
            Assert.AreEqual((320, 280), Mid(300, 300, 400, 200));
            Assert.AreEqual((633, 280), Mid(700, 300, 650, 397));
            Assert.AreEqual((-15, -265), Mid(5, 300, 600, 250));
        }

        static (int, int) Mid(int x, int y, int tx, int ty)
        {
            var c = new CrystalFlight(x, y, tx, ty, 1068, n => 0);
            return (c.MidX, c.MidY);
        }

        [Test]
        public void A_gem_burst_waits_four_ticks_then_flies_to_a_spot_on_the_bar()
        {
            var any = new Queue<int>(new[] { 419, 338, 257, 176 });
            var next = new Queue<int>(new[] { 3, 2, 1 });
            var b = new GemBurst(300, 9, new GemTarget(224, 115, 175, 10), n => next.Count > 0 ? next.Dequeue() : 0, () => any.Count > 0 ? any.Dequeue() : 0);
            GemBurst.Bit first = b.Bits[0];
            Assert.AreEqual((303, 9, 307, 116, 4, 4, 1), (first.X, first.Y, first.Tx, first.Ty, first.Vx, first.Vy, first.Phase));
            for (int i = 0; i < 4; i++) b.Tick();
            Assert.IsTrue(b.Shown);
            Assert.AreEqual((303, 9), (first.X, first.Y));
            b.Tick();
            Assert.AreEqual((307, 13), (first.X, first.Y));
            for (int i = 0; i < 25; i++) b.Tick();
            Assert.AreEqual((307, 113), (first.X, first.Y));
            b.Tick();
            Assert.IsFalse(first.Visible);
        }

        // docs/app/battle-screen.md#dùng-bình-trong-trận (giả lập sqmx.b(II) 0x1447a38, bar trái 1068×500)
        [Test]
        public void A_potion_sprays_nine_bursts_from_a_column_right_of_the_bar()
        {
            CollectionAssert.AreEqual(new[] { (373, 59), (343, 71), (343, 83), (343, 95), (343, 107), (343, 119), (343, 131), (343, 143), (373, 155) },
                PotionSpray.Sources(136, 109, 177));
            CollectionAssert.AreEqual(new[] { (374, 78), (344, 90), (344, 102), (344, 114), (344, 126), (344, 138), (344, 150), (344, 162), (374, 174) },
                PotionSpray.Sources(135, 128, 179));
            Assert.AreEqual((296, 59), PotionSpray.Sources(136, 109, 100)[0]);
            Assert.AreEqual((992, 59), PotionSpray.Sources(755, 109, 177)[0], "bên phải cũng ra bên phải thanh, không lật");
        }

        [Test]
        public void A_potion_burst_flies_on_the_first_tick()
        {
            var b = new GemBurst(343, 71, new GemTarget(224, 115, 175, 10), n => 0, () => 0, BattleParticleSpec.Potion.Delay);
            Assert.IsTrue(b.Shown);
            b.Tick();
            Assert.AreNotEqual((343, 71), (b.Bits[0].X, b.Bits[0].Y));
        }

        [Test]
        public void Bar_targets_are_the_centre_and_trimmed_size()
        {
            GemTarget hp = GemTarget.Bar(136, 109, 177, 12);
            Assert.AreEqual((224, 115, 175, 10), (hp.X, hp.Y, hp.W, hp.H));
            GemTarget box = GemTarget.Fighter(250, 340, 60, 100);
            Assert.AreEqual((280, 390, 30, 50), (box.X, box.Y, box.W, box.H));
        }

        [Test]
        public void Bars_step_a_sixth_shrinking_and_snap_on_big_gains()
        {
            Assert.AreEqual(new[] { 834, 695, 580, 484 }, Run(1000, 0, 1000, 4));
            Assert.AreEqual(new[] { 166, 1000 }, Run(0, 1000, 1000, 2));
            Assert.AreEqual(new[] { 50, 91, 125 }, Run(0, 300, 1000, 3));
            Assert.AreEqual(new[] { 301 }, Run(0, 301, 1000, 1));
            Assert.AreEqual(new[] { 750 }, Run(700, 1000, 1000, 1));
            Assert.AreEqual(new[] { 51, 52, 53, 54, 55, 60 }, Run(50, 60, 1000, 6));
            var bar = new BarMotion();
            bar.Start(166, 166, 1000);
            Assert.AreEqual(29, bar.Width(177));
        }

        static int[] Run(int from, int to, int max, int n)
        {
            var bar = new BarMotion();
            bar.Start(from, to, max);
            var r = new int[n];
            for (int i = 0; i < n; i++)
            {
                bar.Tick();
                r[i] = bar.Shown;
            }
            return r;
        }
    }
}
