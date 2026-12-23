using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    // Bản làm lại (khác game gốc, 18/12): docs/app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6
    public class MobThrowTests
    {
        static FxSheet Fx(string path) => FxSheet.Read(System.IO.File.ReadAllBytes(System.IO.Path.Combine("Assets", "GameAssets", path)));

        static FighterMotion Player() => new FighterMotion(false, 0, 232, 420, BattleFighterSpec.Player.FrameW, BattleFighterSpec.Player.FrameH);

        static FighterMotion Mob(int swing, bool swingLoops = true) => new FighterMotion(true, 1, 860 - 117, 420, 117, 71,
            m => m == BattleFighterSpec.Swing ? swing : m == BattleFighterSpec.Hurt ? 8 : m == BattleFighterSpec.Lunge ? 1 : 28, 8,
            m => m != BattleFighterSpec.Swing || swingLoops);

        static readonly HashSet<string> HitSounds = new HashSet<string>
        {
            BattleFighterSpec.Fx.Hit, BattleFighterSpec.Fx.HitMiss, BattleFighterSpec.Fx.HitBlock, BattleFighterSpec.Fx.HitHeavy,
        };

        /// <summary>Chạy một đòn của quái tới khi quái đứng lại: tick ném (+ số tick bay, có nổ) và tick trúng.</summary>
        static (List<(int tick, int flight, bool burst)> throws, List<int> hits) Run(int swing, int hits, bool miss = false, bool swingLoops = true)
        {
            FighterMotion player = Player(), mob = Mob(swing, swingLoops);
            var throws = new List<(int, int, bool)>();
            var struck = new List<int>();
            int t = 0;
            mob.Throw += (flight, burst) => throws.Add((t, flight, burst));
            // Vòng vung 1 tick chỉ kêu ở lần trúng đầu: đếm cả lúc người chơi vào động tác đau.
            void Strike() { if (struck.Count == 0 || struck[^1] != t) struck.Add(t); }
            mob.Sound += key => { if (HitSounds.Contains(key)) Strike(); };
            player.StateSet += state => { if (state == BattleFighterSpec.Hurt) Strike(); };
            mob.Attack(player, hits, miss, false, false, false, false);
            for (t = 0; t < 400; t++)
            {
                player.Step();
                mob.Step();
                if (t > 2 && mob.State == BattleFighterSpec.Idle) break;
            }
            Assert.AreEqual(BattleFighterSpec.Idle, mob.State, "quái về đứng");
            return (throws, struck);
        }

        [TestCase(8, 11)]
        [TestCase(8, 31)]
        [TestCase(5, 11)]
        [TestCase(5, 20)]
        [TestCase(5, 36)]
        [TestCase(3, 40)]
        public void Every_throw_lands_on_the_tick_the_mob_strikes_and_every_strike_has_one(int swing, int hits)
        {
            (List<(int tick, int flight, bool burst)> throws, List<int> struck) = Run(swing, hits);
            Assert.Greater(struck.Count, 0, "đòn có trúng");
            Assert.AreEqual(struck.Count, throws.Count, "mỗi lần trúng một lần ném");
            for (int i = 0; i < throws.Count; i++)
            {
                Assert.AreEqual(swing, throws[i].flight, "bay đúng một vòng vung");
                Assert.AreEqual(struck[i], throws[i].tick + throws[i].flight, "nổ đúng tick trúng");
                Assert.IsTrue(throws[i].burst);
            }
        }

        [TestCase(1, 11)]
        [TestCase(1, 12)]
        [TestCase(1, 31)]
        [TestCase(2, 11)]
        [TestCase(2, 20)]
        public void A_very_short_swing_throws_one_shot_at_a_time_and_each_lands_on_a_strike(int swing, int hits)
        {
            (List<(int tick, int flight, bool burst)> throws, List<int> struck) = Run(swing, hits);
            Assert.Greater(throws.Count, 0);
            for (int i = 0; i < throws.Count; i++)
            {
                Assert.GreaterOrEqual(throws[i].flight, BattleFighterSpec.Throw.MinFlight, "bay đủ lâu để thấy");
                CollectionAssert.Contains(struck, throws[i].tick + throws[i].flight, "nổ đúng tick trúng");
                if (i > 0) Assert.GreaterOrEqual(throws[i].tick, throws[i - 1].tick + throws[i - 1].flight, "cái trước tới nơi rồi mới ném tiếp");
            }
        }

        [Test]
        public void Fire_monkey_really_swings_for_one_tick_and_throws()
        {
            FxSheet monkey = Fx("mobs/100099.fx.bytes");
            Assert.AreEqual(1, monkey.Action(BattleFighterSpec.Swing).Ticks.Length);
            Assert.IsTrue(MobThrow.Usable(monkey));
        }

        [Test]
        public void Chicken_timeline_throws_at_2_10_18_and_bursts_at_10_18_26()
        {
            // docs/app/battle-fighters.md#quái-ăn-kiếm: Gà Điên (vung 8 tick) n = 31 trúng ở tick 10, 18, 26.
            (List<(int tick, int flight, bool burst)> throws, List<int> struck) = Run(8, 31);
            Assert.AreEqual(new[] { 10, 18, 26 }, struck.ToArray());
            Assert.AreEqual(new[] { 2, 10, 18 }, throws.ConvertAll(x => x.tick).ToArray());
        }

        [Test]
        public void A_miss_still_throws_but_does_not_burst()
        {
            (List<(int tick, int flight, bool burst)> throws, _) = Run(8, 31, miss: true);
            Assert.Greater(throws.Count, 0);
            Assert.IsTrue(throws.TrueForAll(x => !x.burst));
        }

        [Test]
        public void A_swing_that_does_not_loop_never_strikes_and_never_throws()
        {
            (List<(int tick, int flight, bool burst)> throws, List<int> struck) = Run(8, 31, swingLoops: false);
            Assert.AreEqual(0, struck.Count);
            Assert.AreEqual(0, throws.Count);
        }

        [Test]
        public void A_player_never_throws()
        {
            FighterMotion player = Player(), mob = Mob(8);
            int n = 0;
            player.Throw += (_, _) => n++;
            player.Attack(mob, 31, false, false, false, false, false);
            for (int t = 0; t < 80; t++)
            {
                player.Step();
                mob.Step();
            }
            Assert.AreEqual(0, n);
        }

        [Test]
        public void A_shot_flies_straight_then_bursts_for_the_burst_length_then_is_gone()
        {
            var fx = new MobThrow(3);
            fx.Launch(300, 380, 5, true);
            MobThrow.Shot s = fx.Shots[0];
            Assert.AreEqual((300f, 380f), MobThrow.At(s, 250, 400), "tuổi 0 ở điểm ném");
            for (int age = 1; age < 5; age++)
            {
                fx.Step();
                Assert.IsTrue(s.Flying);
                (float x, float y) = MobThrow.At(s, 250, 400);
                Assert.AreEqual(300 - 10 * age, x, 1e-3);
                Assert.AreEqual(380 + 4 * age, y, 1e-3);
            }
            for (int burst = 0; burst < 3; burst++)
            {
                fx.Step();
                Assert.AreEqual(1, fx.Shots.Count);
                Assert.IsFalse(s.Flying);
                Assert.AreEqual(burst, s.BurstTick);
            }
            fx.Step();
            Assert.AreEqual(0, fx.Shots.Count);
        }

        [Test]
        public void A_shot_without_burst_ends_on_arrival_and_the_pool_drops_the_oldest()
        {
            var fx = new MobThrow(3);
            fx.Launch(0, 0, 2, false);
            fx.Step();
            fx.Step();
            Assert.AreEqual(0, fx.Shots.Count);
            for (int i = 0; i < BattleFighterSpec.Throw.Pool + 1; i++) fx.Launch(i, 0, 10, true);
            Assert.AreEqual(BattleFighterSpec.Throw.Pool, fx.Shots.Count);
            Assert.AreEqual(1f, fx.Shots[0].FromX);
            var none = new MobThrow(0);
            none.Launch(0, 0, 2, true);
            Assert.IsFalse(none.Shots[0].Burst, "tấm không có động tác 6: chỉ bay");
        }

        [Test]
        public void Only_sheets_with_a_drawn_action_5_throw()
        {
            FxSheet tiger = Fx("mobs/100189.fx.bytes");
            Assert.IsTrue(MobThrow.Usable(tiger), "Hổ Tinh: động tác 5 vệt chém, 6 nổ đỏ");
            Assert.AreEqual(3, MobThrow.BurstTicks(tiger));
            Assert.IsTrue(MobThrow.Usable(Fx("mobs/100229.fx.bytes")));
            Assert.IsFalse(MobThrow.Usable(Fx("mobs/100009.fx.bytes")), "Gà Điên: 5 động tác");
            Assert.IsFalse(MobThrow.Usable(null));
            var empty = new FxSheet { Actions = new[] { new FxAction { Id = 5, Steps = new FxPiece[0][], Ticks = new short[] { -1 } } } };
            Assert.IsFalse(MobThrow.Usable(empty), "như động tác 7: nhịp [-1]");
            var blank = new FxSheet { Actions = new[] { new FxAction { Id = 5, Steps = new[] { new FxPiece[0] }, Ticks = new short[] { 0 } } } };
            Assert.IsFalse(MobThrow.Usable(blank), "bước không có mảnh");
        }
    }
}
