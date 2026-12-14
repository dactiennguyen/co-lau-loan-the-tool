using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class FighterOverlapTests
    {
        const int N = 31;

        static (FighterMotion player, FighterMotion mob, List<(int t, int n)> draws, List<(int t, string key)> sounds) Duel(int roll)
        {
            var draws = new List<(int, int)>();
            int now = -1;
            var player = new FighterMotion(false, 0, 232, 420, BattleFighterSpec.Player.FrameW, BattleFighterSpec.Player.FrameH, rand: n =>
            {
                draws.Add((now, n));
                return roll;
            });
            var mob = new FighterMotion(true, 1, 860 - 117, 420, 117, 71, m => m == BattleFighterSpec.Swing ? 8 : m == BattleFighterSpec.Hurt ? 8 : m == BattleFighterSpec.Lunge ? 1 : 28, 5);
            var sounds = new List<(int, string)>();
            player.Sound += k => sounds.Add((now, k));
            mob.Sound += k => sounds.Add((now, k));
            Clock = t => now = t;
            return (player, mob, draws, sounds);
        }

        static System.Action<int> Clock;

        [Test]
        public void Rage_arriving_during_the_hop_home_shows_the_fire_but_never_dashes()
        {
            (FighterMotion p, FighterMotion m, List<(int t, int n)> draws, List<(int t, string key)> sounds) = Duel(7);
            var fx = new List<int>();
            p.Effect += fx.Add;
            int stepAt40 = -1;
            for (int t = 0; t <= 60; t++)
            {
                Clock(t);
                if (t == 0) p.Attack(m, N, false, false, false, false, false);
                if (t == 38) p.Attack(m, N, false, false, false, true, false);
                p.Step();
                m.Step();
                if (t == 40) stepAt40 = p.Tick;
            }
            CollectionAssert.AreEqual(new[] { BattleFighterSpec.Fx.Rage }, fx, "sqec.a 9200 vẫn hiện");
            Assert.IsFalse(sounds.Exists(s => s.t >= 38 && s.key == BattleFighterSpec.Fx.Dash), "sqeb.b(0) 0xb499a4 xoá i = 13 lúc về đứng ở T40");
            Assert.AreEqual(BattleFighterSpec.Idle, p.State);
            Assert.AreEqual(232, p.X);
            Assert.AreEqual(8, stepAt40, "o = sqtf.a(18) = 7 rồi +1 trong cùng tick");
            CollectionAssert.AreEqual(new[] { (-1, 18), (40, 18) }, draws, "b(0) trong hàm dựng và lúc về đứng");
        }

        [Test]
        public void Any_player_state_change_cancels_a_pending_rage_dash()
        {
            (FighterMotion p, FighterMotion m, _, List<(int t, string key)> sounds) = Duel(0);
            Clock(0);
            p.Attack(m, N, false, false, false, true, false);
            p.Hit(false, false);
            for (int t = 0; t < 30; t++)
            {
                Clock(t);
                p.Step();
                m.Step();
            }
            Assert.IsFalse(sounds.Exists(s => s.key == BattleFighterSpec.Fx.Dash), "sqeb.b(3) cũng xoá i");
            Assert.AreEqual(BattleFighterSpec.Idle, p.State);
        }

        [Test]
        public void A_mob_hit_while_hurt_keeps_its_hurt_step()
        {
            (FighterMotion p, FighterMotion m, _, _) = Duel(0);
            var seen = new Dictionary<int, (int state, int tick)>();
            for (int t = 0; t <= 40; t++)
            {
                Clock(t);
                if (t == 0) p.Attack(m, N, false, false, false, false, false);
                if (t == 12) p.Attack(m, N, false, false, false, true, false);
                p.Step();
                m.Step();
                seen[t] = (m.State, m.Tick);
            }
            Assert.AreEqual((BattleFighterSpec.Hurt, 1), seen[23]);
            Assert.AreEqual((BattleFighterSpec.Hurt, 5), seen[27], "sqed.a(ZZ) 0xb77a18: sqfa.b_(3) khi l = 3 giữ o");
            Assert.AreEqual((BattleFighterSpec.Hurt, 7), seen[29]);
            Assert.AreEqual(BattleFighterSpec.Idle, seen[30].state);
        }

        [Test]
        public void A_mob_told_to_attack_while_dodging_arrives_ends_the_dodge_and_rests_where_it_stopped()
        {
            (FighterMotion p, FighterMotion m, _, List<(int t, string key)> sounds) = Duel(0);
            var xs = new Dictionary<int, int>();
            for (int t = 0; t <= 26; t++)
            {
                Clock(t);
                if (t == 0) p.Attack(m, N, true, false, false, false, false);
                if (t == 6) m.Attack(p, N, false, false, false, false, false);
                p.Step();
                m.Step();
                xs[t] = m.X;
                if (t == 6) Assert.AreEqual(BattleFighterSpec.Idle, m.State, "a_() 0xb7d340: tới nơi b(1) rồi khối né b(0)");
            }
            Assert.AreEqual(750, xs[5]);
            Assert.AreEqual(749, xs[6], "sqed.a đặt f = 749, e = 1 (chung với né)");
            for (int t = 7; t <= 13; t++) Assert.AreEqual(749, xs[t]);
            CollectionAssert.AreEqual(new[] { 756, 761, 764, 757, 750, 749 }, new[] { xs[14], xs[15], xs[16], xs[17], xs[18], xs[19] });
            CollectionAssert.Contains(sounds, (6, BattleFighterSpec.Fx.Dash));
            CollectionAssert.Contains(sounds, (6, BattleFighterSpec.Fx.Swing));
            Assert.IsFalse(sounds.Exists(s => s.t > 6 && s.key == BattleFighterSpec.Fx.Hit), "đòn của quái không bao giờ trúng");
        }

        [Test]
        public void The_mob_idle_step_keeps_counting_through_a_dodge()
        {
            (FighterMotion p, FighterMotion m, _, _) = Duel(0);
            int last = m.Tick;
            for (int t = 0; t <= 24; t++)
            {
                Clock(t);
                if (t == 0) p.Attack(m, N, true, false, false, false, false);
                p.Step();
                m.Step();
                Assert.AreEqual(BattleFighterSpec.Idle, m.State);
                Assert.AreEqual((last + 1) % 28, m.Tick, "quái né không gọi b(), o đếm liền");
                last = m.Tick;
            }
        }

        [Test]
        public void A_mob_missed_again_while_dodging_keeps_its_dodge_and_shows_no_second_text()
        {
            (FighterMotion p, FighterMotion m, _, _) = Duel(0);
            var texts = new List<string>();
            m.Text += texts.Add;
            var xs = new List<int>();
            m.Hit(true, false);
            for (int t = 0; t < 7; t++)
            {
                if (t == 2) m.Hit(true, false);
                m.Step();
                xs.Add(m.X);
            }
            CollectionAssert.AreEqual(new[] { BattleFighterSpec.Fx.Miss }, texts, "r_mobmiss.out: sqed.a(ZZ) 0xb77a18 với G ≠ −1000 chỉ ghi H = 1");
            CollectionAssert.AreEqual(new[] { 750, 755, 758, 751, 744, 743, 743 }, xs, "r_mobmiss.out tick 0–6");
            Assert.AreEqual(BattleFighterSpec.Idle, m.State);
        }

        [Test]
        public void A_new_mob_shows_idle_step_0_on_its_first_tick()
        {
            (FighterMotion p, FighterMotion m, _, _) = Duel(0);
            Assert.AreEqual(-1, m.Tick, "r_mobinit.out: sqfa.a(sqdx, 0) 0xc132bc o = −1, sqed.b(0) giữ");
            for (int t = 0; t < 4; t++)
            {
                Clock(t);
                p.Step();
                m.Step();
                Assert.AreEqual(t, m.Tick, "r_mobinit.out: T" + t + " o = " + t);
            }
        }

        [Test]
        public void An_attack_during_the_dodge_back_keeps_the_back_row_until_the_dodge_ends()
        {
            (FighterMotion p, FighterMotion m, _, _) = Duel(7);
            var seen = new Dictionary<int, (int state, int motion, int x)>();
            for (int t = 0; t <= 24; t++)
            {
                Clock(t);
                if (t == 0) m.Attack(p, N, true, false, false, false, false);
                if (t == 20)
                {
                    p.Attack(m, N, false, false, false, true, false);
                    Assert.AreEqual(BattleFighterSpec.Player.BackMotion, p.Motion, "A20: sqeb.a chỉ ghi c, G vẫn là v (hàng 9)");
                }
                p.Step();
                m.Step();
                seen[t] = (p.State, p.Motion, p.X);
            }
            Assert.AreEqual((BattleFighterSpec.Dodge, BattleFighterSpec.Player.BackMotion, 227), seen[19]);
            Assert.AreEqual((BattleFighterSpec.Dodge, BattleFighterSpec.Player.BackMotion, 230), seen[20], "g_mob_31_10000_20_31_00100_pl.out T20 row 9");
            Assert.AreEqual((BattleFighterSpec.Dodge, BattleFighterSpec.Player.BackMotion, 233), seen[21]);
            Assert.AreEqual((BattleFighterSpec.Dodge, BattleFighterSpec.Player.BackMotion, 236), seen[22]);
            Assert.AreEqual((BattleFighterSpec.Idle, BattleFighterSpec.Player.StandMotion, 238), seen[23], "tới nơi: b(0)");
        }

        [Test]
        public void The_player_idle_starts_at_a_random_step_after_every_hurt_or_dodge()
        {
            foreach ((string flags, int[] at) in new[] { ("00000", new[] { 35 }), ("10000", new[] { 16, 24, 32 }) })
            {
                (FighterMotion p, FighterMotion m, List<(int t, int n)> draws, _) = Duel(7);
                var stepAt = new Dictionary<int, int>();
                for (int t = 0; t <= 45; t++)
                {
                    Clock(t);
                    if (t == 0) m.Attack(p, N, flags[0] == '1', false, false, false, false);
                    p.Step();
                    m.Step();
                    stepAt[t] = p.Tick;
                }
                var expected = new List<(int, int)> { (-1, 18) };
                foreach (int t in at)
                {
                    expected.Add((t, 18));
                    Assert.AreEqual(8, stepAt[t], flags + " T" + t);
                }
                CollectionAssert.AreEqual(expected, draws, flags);
            }
        }

        [Test]
        public void Crit_vibration_pulses_at_d_0_5_10_15_and_restarts_on_a_new_heavy_hit()
        {
            var v = new CritVibration();
            var pulses = new List<(int, int, int)>();
            int now = 0;
            v.Pulse += (ms, a) => pulses.Add((now, ms, a));
            v.Start();
            for (now = 1; now <= 20; now++) v.Step();
            CollectionAssert.AreEqual(new[] { (0, 120, 255), (5, 60, 179), (10, 60, 115), (15, 60, 64) }, pulses, "sqdb clinit 0xa2f224, sqdb.b() 0xa2d72c");
            Assert.IsFalse(v.Running);
            pulses.Clear();
            now = 0;
            v.Start();
            for (now = 1; now <= 6; now++) v.Step();
            now = 7;
            v.Start();
            for (now = 8; now <= 30; now++) v.Step();
            CollectionAssert.AreEqual(new[] { (0, 120, 255), (5, 60, 179), (7, 120, 255), (12, 60, 179), (17, 60, 115), (22, 60, 64) }, pulses,
                "sqdb.a() đặt lại d = 0");
        }

        [Test]
        public void The_variant_picker_matches_sqfp_a_iif()
        {
            float[] rs = { 0f, 0.1f, 0.3f, 0.49f, 0.5f, 0.51f, 0.7f, 0.99f };
            int[][] want =
            {
                new[] { 0, 0, 0, 0, 0, 0, 0, 0 }, new[] { 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1, 1, 1, 1, 1, 1, 1, 1 }, new[] { 0, 0, 0, 0, 0, 0, 0, 0 }, new[] { 0, 0, 0, 0, 1, 1, 1, 1 },
                new[] { 1, 1, 1, 1, 2, 2, 2, 2 }, new[] { 0, 0, 0, 0, 2, 2, 2, 2 }, new[] { 0, 0, 0, 0, 1, 1, 1, 1 }, new[] { 0, 0, 0, 1, 1, 1, 2, 2 },
            };
            int row = 0;
            for (int n = 1; n <= 3; n++)
                for (int last = 0; last <= n; last++, row++)
                    for (int i = 0; i < rs.Length; i++)
                        Assert.AreEqual(want[row][i], SoundMixer.Variant(n, last, rs[i]), $"n={n} last={last} r={rs[i]} (0xc7b040)");
            Assert.AreEqual(0, SoundMixer.Variant(2, -1, 0.25f), "r_first.out: sqfp.a(2, -1, 0.25) → _01");
            Assert.AreEqual(1, SoundMixer.Variant(2, -1, 0.75f), "r_first.out: sqfp.a(2, -1, 0.75) → _02");
        }

        [Test]
        public void The_first_play_of_a_key_has_no_last_variant()
        {
            foreach ((float r, int first, int second) in new[] { (0.25f, 0, 1), (0.75f, 1, 0) })
            {
                var mix = new SoundMixer();
                Assert.IsTrue(mix.Play(BattleFighterSpec.Fx.HitMiss, 2, 1000, v => 100, () => r, out SoundShot a));
                Assert.IsTrue(mix.Play(BattleFighterSpec.Fx.HitMiss, 2, 2000, v => 100, () => r, out SoundShot b));
                Assert.AreEqual(first, a.Variant, "jadx sqnl(): d = −1; r_first.out r = " + r);
                Assert.AreEqual(second, b.Variant);
            }
        }

        [Test]
        public void Sounds_alternate_variants_per_key_after_a_random_first_pick_with_the_sqfp_volumes_times_80_percent()
        {
            var mix = new SoundMixer();
            long now = 100000;
            string[] keys = { BattleFighterSpec.Fx.HitHeavy, BattleFighterSpec.Fx.HitHeavy, BattleFighterSpec.Fx.HitHeavy, BattleFighterSpec.Fx.Hit, BattleFighterSpec.Fx.HitMiss, BattleFighterSpec.Fx.HitBlock, BattleFighterSpec.Fx.HitBlock };
            var want = new[] { (0, 0.93f, 0.97f), (1, 0.71f, 0.97f), (0, 0.93f, 0.97f), (0, 0.68f, 1f), (0, 0.47f, 0.97f), (0, 0.71f, 0.97f), (1, 0.67f, 0.97f) };
            for (int i = 0; i < keys.Length; i++)
            {
                now += 1000;
                Assert.IsTrue(mix.Play(keys[i], 2, now, v => 100, () => 0f, out SoundShot s));
                Assert.AreEqual(want[i].Item1, s.Variant, keys[i] + " #" + i);
                Assert.AreEqual(want[i].Item2 * 0.8f, s.Volume, 1e-5f, "sqnj.c 0x1689a2c: play(c[i] * sqfr.w / 100, …)");
                Assert.AreEqual(want[i].Item3, s.Pitch, 1e-5f, "random(0.97, 1.03) chỉ khi có 2 biến thể");
            }
            Assert.AreEqual(80, SoundSpec.Master, "sqfr clinit 0xc93168: w = 80");
        }

        [Test]
        public void The_same_sound_within_50_ms_is_dropped_and_at_most_six_play_at_once()
        {
            var mix = new SoundMixer();
            Assert.IsTrue(mix.Play(BattleFighterSpec.Fx.Hit, 1, 1000, i => 446, () => 0f, out _));
            Assert.IsFalse(mix.Play(BattleFighterSpec.Fx.Hit, 1, 1049, i => 446, () => 0f, out _), "now − e < 50");
            Assert.IsTrue(mix.Play(BattleFighterSpec.Fx.Hit, 1, 1050, i => 446, () => 0f, out _));

            var full = new SoundMixer();
            string[] eight = { BattleFighterSpec.Fx.Dash, BattleFighterSpec.Fx.Swing, BattleFighterSpec.Fx.Hit, BattleFighterSpec.Fx.HitMiss, BattleFighterSpec.Fx.HitBlock, BattleFighterSpec.Fx.HitHeavy, BattleFighterSpec.Fx.ReviveSound, "atk_vs" };
            for (int i = 0; i < eight.Length; i++)
                Assert.AreEqual(i < SoundSpec.Voices, full.Play(eight[i], 2, 100001 + i, v => 300, () => 0f, out _), eight[i]);

            var voices = new SoundMixer();
            int[] len = { 319, 203, 446, 194, 600, 1600 };
            string[] keys = { BattleFighterSpec.Fx.Dash, BattleFighterSpec.Fx.Swing, BattleFighterSpec.Fx.Hit, BattleFighterSpec.Fx.HitMiss, BattleFighterSpec.Fx.HitBlock, BattleFighterSpec.Fx.ReviveSound };
            for (int i = 0; i < keys.Length; i++)
            {
                int l = len[i];
                Assert.IsTrue(voices.Play(keys[i], 1, 100001, v => l, () => 0f, out SoundShot s));
                Assert.AreEqual(i, s.Voice);
            }
            Assert.IsTrue(voices.Play("atk_vs", 1, 100319, v => 1300, () => 0f, out SoundShot vs));
            Assert.AreEqual(1, vs.Voice, "chỗ trống đầu tiên (end ≤ now), không phải chỗ 3");
            Assert.IsFalse(voices.Play("atk_vs", 1, 100320, v => 1300, () => 0f, out _), "cùng khoá trong 50 ms");
            Assert.IsTrue(voices.Play("board_turn", 1, 100320, v => 175, () => 0f, out SoundShot bt));
            Assert.AreEqual(0, bt.Voice, "chỗ 0 hết ở 100320 = now");
        }

        [Test]
        public void Sound_length_is_the_pcm_byte_count_over_88200()
        {
            Assert.AreEqual(442, SoundMixer.LengthMs((39054 - 44) / 2, 1), "sfx_atk_hit_heavy_01.wav 39054 byte");
            Assert.AreEqual(880, SoundMixer.LengthMs((77660 - 44) / 2, 1));
            Assert.AreEqual(319, SoundMixer.LengthMs((28240 - 44) / 2, 1), "sfx_atk_dash_01.wav: r_slots.out 100001 → 100320");
            Assert.AreEqual(1000, SoundMixer.LengthMs(0, 1), "r_endtime_zero.out: length 44 → +1000");
            Assert.AreEqual(1000, SoundMixer.LengthMs((132 - 44) / 2, 1), "r_endtime_zero.out: length 132 → +1000");
        }

        [Test]
        public void A_voice_stays_busy_for_the_length_divided_by_the_pitch()
        {
            Assert.AreEqual(101618, SoundMixer.EndAt(101000, 600, 0.97f), "r_endtime.out atk_block_02 PR=0");
            Assert.AreEqual(101582, SoundMixer.EndAt(101000, 600, 1.03f), "r_endtime.out atk_block_02 PR=1");
            Assert.AreEqual(102112, SoundMixer.EndAt(102000, SoundMixer.LengthMs((9726 - 44) / 2, 1), 0.97f), "board_drop_02");
            Assert.AreEqual(102105, SoundMixer.EndAt(102000, 109, 1.03f));
            Assert.AreEqual(103907, SoundMixer.EndAt(103000, 880, 0.97f), "atk_hit_heavy_02");
            Assert.AreEqual(103854, SoundMixer.EndAt(103000, 880, 1.03f));

            var mix = new SoundMixer();
            Assert.IsTrue(mix.Play(BattleFighterSpec.Fx.HitBlock, 2, 1000, v => 600, () => 0f, out SoundShot block));
            Assert.AreEqual(0, block.Voice);
            Assert.AreEqual(0.97f, block.Pitch, 1e-6f);
            string[] five = { BattleFighterSpec.Fx.Dash, BattleFighterSpec.Fx.Swing, BattleFighterSpec.Fx.Hit, BattleFighterSpec.Fx.ReviveSound, "atk_vs" };
            for (int i = 0; i < five.Length; i++)
                Assert.IsTrue(mix.Play(five[i], 1, 1000, v => 5000, () => 0f, out _));
            Assert.IsFalse(mix.Play("board_turn", 1, 1617, v => 175, () => 0f, out _), "atk_block_02 ở pitch 0,97 bận tới 1618");
            Assert.IsTrue(mix.Play("board_turn", 1, 1618, v => 175, () => 0f, out SoundShot turn));
            Assert.AreEqual(0, turn.Voice);
        }

        [Test]
        public void A_fighter_named_Bach_Ho_roars_right_after_the_dash_sound()
        {
            (FighterMotion p, FighterMotion m, _, List<(int t, string key)> sounds) = Duel(0);
            m.Roars = FighterMotion.RoarsFor(" Bạch Hổ Vương ");
            Clock(0);
            m.Attack(p, N, false, false, false, false, false);
            p.Attack(m, N, true, false, false, false, false);
            List<string> keys = sounds.ConvertAll(s => s.key);
            CollectionAssert.AreEqual(new[] { BattleFighterSpec.Fx.Dash, BattleFighterSpec.Fx.Roar, BattleFighterSpec.Fx.Dash }, keys, "sqa.a() 0x6d4d2c: atk_dash rồi boss_tiger_roar khi u; u = sqfp.b(tên) 0xc7d7d0");
            Assert.IsFalse(FighterMotion.RoarsFor("Gà Điên"));
            Assert.IsFalse(FighterMotion.RoarsFor(null));
        }

        // docs/app/battle-fighters.md#quái-né-lúc-về-chỗ
        [Test]
        public void A_mob_dodging_while_it_walks_home_still_reaches_home_and_rests()
        {
            var me = new FighterMotion(false, 0, 200, 400, 80, 120);
            var mob = new FighterMotion(true, 1, 700, 400, 120, 120, m => 8, 8, m => m != BattleFighterSpec.Swing);
            me.Opponent = mob;
            mob.Opponent = me;
            for (int t = 0; t < 300; t++)
            {
                // Mình lao tới, quái đánh trả ngay chỗ đó, rồi đòn kế của mình trượt đúng lúc quái vung xong và quay về.
                if (t == 0) me.Attack(mob, 9, false, false, false, false, false);
                if (t == 2) mob.Attack(me, 9, true, false, false, true, false);
                if (t == 18) me.Attack(mob, 9, true, false, false, false, false);
                me.Step();
                mob.Step();
            }
            Assert.AreEqual(BattleFighterSpec.Idle, mob.State, "trước đây: kẹt ở động tác lao, x 715");
            Assert.AreEqual(mob.HomeX, mob.X);
            Assert.IsTrue(me.Settled && mob.Settled);
        }

        [Test]
        public void Random_overlapping_attacks_and_misses_always_end_with_both_fighters_at_rest()
        {
            var stuck = new List<int>();
            for (int seed = 0; seed < 5000; seed++)
            {
                var rng = new System.Random(seed);
                var me = new FighterMotion(false, 0, 200, 400, 80, 120);
                var mob = new FighterMotion(true, 1, 700, 400, 120, 120, m => 8, 8, m => m != BattleFighterSpec.Swing);
                me.Opponent = mob;
                mob.Opponent = me;
                for (int t = 0; t < 400; t++)
                {
                    if (t < 200 && rng.Next(25) == 0)
                        me.Attack(mob, rng.Next(1, 15), rng.Next(3) == 0, rng.Next(5) == 0, rng.Next(4) == 0, rng.Next(6) == 0, rng.Next(6) == 0);
                    if (t < 200 && rng.Next(25) == 0)
                        mob.Attack(me, rng.Next(1, 15), rng.Next(3) == 0, rng.Next(5) == 0, rng.Next(4) == 0, rng.Next(6) == 0, false);
                    me.Step();
                    mob.Step();
                }
                if (!me.Settled || !mob.Settled) stuck.Add(seed);
            }
            CollectionAssert.IsEmpty(stuck, "trước đây khoảng 0,6 % số lần quái kẹt ở động tác lao hay vung");
        }

        [Test]
        public void Settle_puts_a_fighter_back_home_at_rest()
        {
            var mob = new FighterMotion(true, 1, 700, 400, 120, 120, m => 8, 8);
            var me = new FighterMotion(false, 0, 200, 400, 80, 120);
            mob.Attack(me, 11, false, false, false, false, false);
            for (int t = 0; t < 5; t++) mob.Step();
            Assert.IsFalse(mob.Settled);
            mob.Settle();
            Assert.AreEqual(BattleFighterSpec.Idle, mob.State);
            Assert.AreEqual(700, mob.X);
            Assert.AreEqual(400, mob.Y);
            Assert.IsFalse(mob.FacingAway);
            for (int t = 0; t < 50; t++) mob.Step();
            Assert.IsTrue(mob.Settled);
            Assert.AreEqual(700, mob.X);
        }
    }
}
