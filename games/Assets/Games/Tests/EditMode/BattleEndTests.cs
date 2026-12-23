using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleEndTests
    {
        [Test]
        public void The_view_runs_1_2_1_2_steps_per_tick()
        {
            var p = new StepPacer();
            var seen = new List<int>();
            for (int i = 0; i < 8; i++) seen.Add(p.Next());
            CollectionAssert.AreEqual(new[] { 1, 2, 1, 2, 1, 2, 1, 2 }, seen, "sqjv.a() 0x10386a0, c = 0 lúc dựng sqmx");
            int sum = 0;
            for (int i = 0; i < 100; i++) sum += p.Next();
            Assert.AreEqual(150, sum, "3 bước mỗi 2 tick");
        }

        static (List<int> frames, int steps) Banner(int before)
        {
            var p = new StepPacer();
            for (int i = 0; i < before; i++) p.Next();
            var frames = new List<int>();
            int steps = 0;
            for (int t = 31; t <= 46; t++)
            {
                steps += p.Next();
                frames.Add(BattleEndBanner.Frame(steps));
            }
            return (frames, steps);
        }

        [Test]
        public void The_banner_shows_16_ticks_from_T31_and_the_frames_depend_on_the_step_phase()
        {
            (List<int> one, int s1) = Banner(0);
            CollectionAssert.AreEqual(new[] { 0, 2, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 }, one, "T+31 chạy 1 bước");
            (List<int> two, int s2) = Banner(1);
            CollectionAssert.AreEqual(new[] { 0, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 }, two, "T+31 chạy 2 bước");
            Assert.AreEqual((24, 24), (s1, s2));
            Assert.Less(s1, BattleEndBanner.Length, "rời trận ở T+47 trước bước 51 (ẩn)");
            Assert.AreEqual(BattleFlowSpec.End.PauseTicks + 1 + BattleFlowSpec.End.LeaveTicks + 1, 47);
        }

        [Test]
        public void The_banner_is_centred_at_534_235_with_integer_halves()
        {
            (int cx, int cy) = BattleGeometry.BannerCenter(1068, 500);
            Assert.AreEqual((534, 235), (cx, cy), "sqmx.i(): (sqfr.e/2, sqfr.f/2 − 15)");
            Assert.AreEqual((448, 203), BattleGeometry.BannerTopLeft(cx, cy, 172, 65), "text_win 516/3 × 65");
            Assert.AreEqual((461, 207), BattleGeometry.BannerTopLeft(cx, cy, 146, 56), "text_lose 438/3 × 56");
            Assert.AreEqual((500, 285), BattleGeometry.BannerCenter(1000, 600));
        }
    }
}
