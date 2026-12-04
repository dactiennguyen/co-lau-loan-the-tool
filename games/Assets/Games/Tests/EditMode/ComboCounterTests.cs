using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class ComboCounterTests
    {
        static List<(int cell, int kind)> Cells(int kind, params (int r, int c)[] cells)
        {
            var l = new List<(int, int)>();
            foreach ((int r, int c) in cells) l.Add((r * 8 + c, kind));
            return l;
        }

        [Test]
        public void Combo_counts_waves_per_piece_kind_not_groups_and_shows_from_two()
        {
            var k = new ComboCounter();
            var two = Cells(0, (2, 3), (2, 4), (2, 5));
            two.AddRange(Cells(0, (6, 0), (6, 1), (6, 2)));
            List<ComboRun> runs = ComboCounter.Runs(two, 8);
            Assert.AreEqual(2, runs.Count);
            Assert.AreEqual(0, k.Wave(runs).Count, "a10: two sword groups in one wave -> F[0] = 1, no label");
            Assert.AreEqual(1, k.Count(0));
            List<(ComboRun run, int n)> shown = k.Wave(runs);
            Assert.AreEqual(2, shown.Count, "a10 F0=1: both groups get sqmx.c(2, ...)");
            Assert.AreEqual(2, shown[0].n);
            Assert.AreEqual(2, shown[1].n);
            Assert.AreEqual(2, k.Count(0));
        }

        [Test]
        public void Combo_counter_is_per_kind_and_resets_at_turn()
        {
            var k = new ComboCounter();
            k.Wave(ComboCounter.Runs(Cells(1, (0, 0), (0, 1), (0, 2)), 8));
            Assert.AreEqual(0, k.Wave(ComboCounter.Runs(Cells(2, (5, 0), (5, 1), (5, 2)), 8)).Count, "other kind starts at 1");
            Assert.AreEqual(2, k.Wave(ComboCounter.Runs(Cells(1, (7, 5), (7, 6), (7, 7)), 8))[0].n);
            k.Reset();
            Assert.AreEqual(0, k.Count(1), "sqnc.v68 clears F[0..20] on every turn entry");
        }

        [Test]
        public void Combo_ignores_gold()
        {
            var k = new ComboCounter();
            List<ComboRun> gold = ComboCounter.Runs(Cells(6, (0, 0), (0, 1), (0, 2)), 8);
            k.Wave(gold);
            Assert.AreEqual(0, k.Wave(gold).Count, "a10: f = 70 only plays the sound");
        }
    }
}
