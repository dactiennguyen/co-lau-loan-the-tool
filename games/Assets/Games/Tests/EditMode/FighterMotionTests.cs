using Games.Core.Art;
using Games.Core.Battle;
using Games.Core.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class FighterMotionTests
    {
        static (FighterMotion player, FighterMotion mob) Duel()
        {
            var player = new FighterMotion(false, 0, 232, 420, BattleFighterSpec.Player.FrameW, BattleFighterSpec.Player.FrameH);
            var mob = new FighterMotion(true, 1, 860 - 117, 420, 117, 71, m => m == BattleFighterSpec.Swing ? 8 : m == BattleFighterSpec.Hurt ? 8 : m == BattleFighterSpec.Lunge ? 1 : 28, 5);
            return (player, mob);
        }

        [Test]
        public void Only_actions_0_and_6_count_as_settled_for_the_end_wait()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            Assert.IsTrue(p.Settled && m.Settled, "sqa.f() 0x6d6d70: r == 0");
            p.Cast();
            Assert.AreEqual(BattleFighterSpec.Cast, p.State);
            Assert.IsTrue(p.Settled, "sqa.f(): r == 6 cũng là rảnh (fix-result/sqa_f.py)");
            p.Attack(m, Hits, false, false, false, false, false);
            Assert.IsFalse(p.Settled, "r = 2");
            (p, m) = Duel();
            p.Hit(false, false);
            Assert.IsFalse(p.Settled, "r = 3");
            (p, m) = Duel();
            p.Hit(true, false);
            Assert.IsFalse(p.Settled, "r = 7");
            (p, m) = Duel();
            p.Die();
            Assert.IsFalse(p.Settled, "r = 4");
        }

        [Test]
        public void The_loser_pose_is_action_4_for_players_and_for_mobs_with_at_least_5_actions()
        {
            var player = new FighterMotion(false, 0, 232, 420, BattleFighterSpec.Player.FrameW, BattleFighterSpec.Player.FrameH);
            player.Die();
            Assert.AreEqual(BattleFighterSpec.Down, player.State, "sqeb.d() 0xb48668: b(4)");
            Assert.AreEqual(BattleFighterSpec.Player.DownMotion, player.Motion);
            var four = new FighterMotion(true, 1, 743, 420, 117, 71, a => 8, 4);
            four.Die();
            Assert.AreEqual(BattleFighterSpec.Idle, four.State, "sqea.d() 0xb2d85c: cmp len, 5; b.ge → không b(4)");
            var five = new FighterMotion(true, 1, 743, 420, 117, 71, a => 8, 5);
            five.Die();
            Assert.AreEqual(BattleFighterSpec.Down, five.State, "sqea.d() 0xb2d988 / sqed.d() 0xb72714: b(4)");
        }

        [Test]
        public void One_v_one_stands_in_slots_two_and_five()
        {
            Assert.AreEqual((232, 420), BattleGeometry.Spot(2, 1068, 500, 48));
            Assert.AreEqual((860, 420), BattleGeometry.Spot(5, 1068, 500, 48));
        }

        static int Hits => BattleFighterSpec.Flags.SwordHits - BattleFighterSpec.Spark.Trim;

        [Test]
        public void The_player_swing_loops_while_the_hit_counter_runs_and_hits_on_step_three_of_each_loop()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            p.Attack(m, Hits, false, false, false, false, false);
            Assert.AreEqual(BattleFighterSpec.Lunge, p.State);
            var hurt = new System.Collections.Generic.List<int>();
            int back = -1, idle = -1, arrive = -1;
            for (int t = 0; t < 60; t++)
            {
                int before = m.State;
                p.Step();
                m.Step();
                if (arrive < 0 && p.State == BattleFighterSpec.Swing) arrive = t;
                if (m.State == BattleFighterSpec.Hurt && (before != BattleFighterSpec.Hurt || m.Tick == 1)) hurt.Add(t);
                if (back < 0 && p.State == BattleFighterSpec.Back) back = t;
                if (idle < 0 && back >= 0 && p.State == BattleFighterSpec.Idle) idle = t;
            }
            Assert.AreEqual(2, arrive);
            Assert.AreEqual(new[] { 5, 14, 23, 32 }, hurt.ToArray());
            Assert.AreEqual(37, back);
            Assert.AreEqual(40, idle);
            Assert.AreEqual(232, p.X);
            Assert.AreEqual(420, p.Y);
        }

        [Test]
        public void The_player_hops_home_ten_units_up_for_two_ticks()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            p.Attack(m, Hits, false, false, false, false, false);
            int t = 0;
            while (p.State != BattleFighterSpec.Back && t++ < 100) p.Step();
            p.Step();
            Assert.AreEqual(420 - 10, p.Y);
            p.Step();
            Assert.AreEqual(420 - 10, p.Y);
            p.Step();
            Assert.AreEqual(BattleFighterSpec.Idle, p.State);
            Assert.AreEqual(420, p.Y);
        }

        [Test]
        public void A_miss_steps_the_player_back_ten_then_forward_and_shows_the_miss_text()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            string text = null;
            p.Text += t => text = t;
            m.Attack(p, Hits, true, false, false, false, false);
            for (int i = 0; i < 11; i++) m.Step();
            Assert.AreEqual(BattleFighterSpec.Fx.Miss, text);
            Assert.AreEqual(BattleFighterSpec.Dodge, p.State);
            int minX = p.X;
            for (int i = 0; i < 12; i++) { p.Step(); minX = System.Math.Min(minX, p.X); }
            Assert.AreEqual(232 - BattleFighterSpec.PlayerDodge, minX);
            Assert.AreEqual(232, p.X);
            Assert.AreEqual(BattleFighterSpec.Idle, p.State);
        }

        [Test]
        public void Full_rage_waits_thirteen_ticks_before_the_dash()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            int fx = 0;
            p.Effect += c => fx = c;
            p.Attack(m, BattleFighterSpec.Flags.SwordHits, false, false, false, true, false);
            Assert.AreEqual(BattleFighterSpec.Fx.Rage, fx);
            Assert.AreEqual(BattleFighterSpec.Idle, p.State);
            for (int i = 0; i < BattleFighterSpec.Delay - 1; i++) p.Step();
            Assert.AreEqual(BattleFighterSpec.Idle, p.State);
            p.Step();
            Assert.AreEqual(BattleFighterSpec.Lunge, p.State);
        }

        [Test]
        public void The_mob_hits_at_the_start_of_every_loop_after_the_first_then_turns_and_walks_home()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            int home = m.X;
            m.Attack(p, Hits, false, false, false, false, false);
            var hits = new System.Collections.Generic.List<int>();
            int turn = -1, idle = -1;
            for (int t = 0; t < 50; t++)
            {
                p.Step();
                int before = p.State, tick = p.Tick;
                m.Step();
                if (p.State == BattleFighterSpec.Hurt && p.Tick == 0 && (before != BattleFighterSpec.Hurt || tick != 0)) hits.Add(t);
                if (turn < 0 && m.FacingAway) turn = t;
                if (idle < 0 && turn >= 0 && m.State == BattleFighterSpec.Idle) idle = t;
            }
            Assert.AreEqual(new[] { 10, 18, 26 }, hits.ToArray());
            Assert.AreEqual(33, turn);
            Assert.AreEqual(36, idle);
            Assert.AreEqual(home, m.X);
            Assert.IsFalse(m.FacingAway);
        }

        [Test]
        public void The_right_side_draws_on_top_only_while_it_swings_lunges_or_returns()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            Assert.IsFalse(m.Leading);
            m.Attack(p, BattleFighterSpec.Flags.SwordHits, false, false, false, false, false);
            Assert.IsTrue(m.Leading);
            m.Die();
            Assert.IsFalse(m.Leading);
        }

        static (System.Collections.Generic.List<int> hurt, int back, int idle) Timeline(FighterMotion p, FighterMotion m, int ticks)
        {
            var hurt = new System.Collections.Generic.List<int>();
            int back = -1, idle = -1;
            for (int t = 0; t < ticks; t++)
            {
                int before = m.State;
                p.Step();
                m.Step();
                if (m.State == BattleFighterSpec.Hurt && (before != BattleFighterSpec.Hurt || m.Tick == 1)) hurt.Add(t);
                if (back < 0 && p.State == BattleFighterSpec.Back) back = t;
                if (idle < 0 && back >= 0 && p.State == BattleFighterSpec.Idle) idle = t;
            }
            return (hurt, back, idle);
        }

        [Test]
        public void The_sword_skill_rush_of_29_hits_three_times_and_is_home_at_tick_31()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            p.Attack(m, 34 - BattleFighterSpec.Spark.Trim, false, false, false, false, false);
            (var hurt, int back, int idle) = Timeline(p, m, 50);
            Assert.AreEqual(new[] { 5, 14, 23 }, hurt.ToArray(), "game_pl_29_00000.out: g = 29, ba vòng vung 9 bước");
            Assert.AreEqual(28, back);
            Assert.AreEqual(31, idle);
        }

        [Test]
        public void The_player_swings_with_row_two_and_lunges_and_hops_home_with_rows_one_and_nine()
        {
            Assert.AreEqual(9, BattleFighterSpec.Player.Swing.Length, "sqeb.t = c20, bảng sqci.b 9 bước (sqll.c 0x11b9c88)");
            Assert.AreEqual(18, BattleFighterSpec.Player.Lunge.Length, "sqeb.u = b19, bảng 18 bước (0x11b9ca0)");
            (FighterMotion p, FighterMotion m) = Duel();
            p.Attack(m, Hits, false, false, false, false, false);
            var rows = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.HashSet<int>>();
            for (int t = 0; t < 45; t++)
            {
                p.Step();
                m.Step();
                if (!rows.ContainsKey(p.State)) rows[p.State] = new System.Collections.Generic.HashSet<int>();
                rows[p.State].Add(p.Motion);
            }
            CollectionAssert.AreEquivalent(new[] { 1 }, rows[BattleFighterSpec.Lunge]);
            CollectionAssert.AreEquivalent(new[] { 2 }, rows[BattleFighterSpec.Swing]);
            CollectionAssert.AreEquivalent(new[] { 9 }, rows[BattleFighterSpec.Back]);
        }

        [Test]
        public void A_new_attack_while_hopping_home_keeps_row_nine()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            p.Attack(m, Hits, false, false, false, false, false);
            for (int t = 0; t < 38; t++) { p.Step(); m.Step(); }
            Assert.AreEqual(BattleFighterSpec.Back, p.State);
            p.Attack(m, Hits, false, false, false, false, false);
            Assert.AreEqual(BattleFighterSpec.Player.BackMotion, p.Motion, "overlap_player_T38: hình vẫn d21 (hàng 9)");
            p.Step();
            Assert.AreEqual(BattleFighterSpec.Player.BackMotion, p.Motion);
            p.Step();
            p.Step();
            Assert.AreEqual(BattleFighterSpec.Idle, p.State);
        }

        [Test]
        public void The_dodge_steps_back_with_row_nine_and_returns_with_row_one()
        {
            (FighterMotion p, _) = Duel();
            p.Hit(true, false);
            Assert.AreEqual(BattleFighterSpec.Player.BackMotion, p.Motion, "b(7) với c = 0 → hàng 9");
            bool turned = false;
            for (int t = 0; t < 20 && p.State == BattleFighterSpec.Dodge; t++)
            {
                p.Step();
                turned |= p.X == 232 - BattleFighterSpec.PlayerDodge;
                if (p.State == BattleFighterSpec.Dodge) Assert.AreEqual(turned ? BattleFighterSpec.Player.LungeMotion : BattleFighterSpec.Player.BackMotion, p.Motion, "game_mob_31_10000: b(7) với c = 1 → hàng 1");
            }
            Assert.IsTrue(turned);
            Assert.AreEqual(BattleFighterSpec.Idle, p.State);
        }

        static System.Collections.Generic.List<string> Sounds(FighterMotion attacker, FighterMotion other, int ticks, FighterMotion first)
        {
            var log = new System.Collections.Generic.List<string>();
            int now = -1;
            attacker.Sound += k => log.Add(now + " " + k);
            FighterMotion second = first == attacker ? other : attacker;
            for (now = 0; now < ticks; now++)
            {
                first.Step();
                second.Step();
            }
            return log;
        }

        [Test]
        public void The_player_plays_atk_swing_at_every_slash_loop_start_and_a_hit_sound_on_every_hit()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            var log = new System.Collections.Generic.List<string>();
            System.Action<string> call = k => log.Add("-1 " + k);
            p.Sound += call;
            p.Attack(m, Hits, false, false, false, false, false);
            p.Sound -= call;
            log.AddRange(Sounds(p, m, 45, p));
            CollectionAssert.AreEqual(new[]
            {
                "-1 atk_dash", "2 atk_swing", "5 atk_hit", "11 atk_swing", "14 atk_hit", "20 atk_swing", "23 atk_hit", "29 atk_swing", "32 atk_hit",
            }, log, "game_pl_31_00000.out: sqa.b() khi tới nơi và khi sqfp.c(t, o) = o < t; sqa.c() mỗi lần trúng");
        }

        [Test]
        public void The_mob_plays_atk_swing_before_the_hit_sound_on_each_loop_start()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            m.Attack(p, Hits, false, false, false, false, false);
            CollectionAssert.AreEqual(new[]
            {
                "2 atk_swing", "10 atk_swing", "10 atk_hit", "18 atk_swing", "18 atk_hit", "26 atk_swing", "26 atk_hit",
            }, Sounds(m, p, 45, p), "game_mob_31_00000.out: sqed.b() rồi sqed.c() cùng tick");
        }

        [Test]
        public void The_hit_sound_picks_miss_then_block_then_heavy_and_heavy_only_on_the_first_hit()
        {
            string[] Hits4(bool miss, bool block, bool heavy, out int shakes)
            {
                (FighterMotion p, FighterMotion m) = Duel();
                int n = 0;
                p.Heavy += () => n++;
                p.Attack(m, Hits, miss, block, heavy, false, false);
                var hits = Sounds(p, m, 45, p).FindAll(s => !s.EndsWith(BattleFighterSpec.Fx.Swing));
                shakes = n;
                return hits.ToArray();
            }
            CollectionAssert.AreEqual(new[] { "5 atk_hit_heavy", "14 atk_hit", "23 atk_hit", "32 atk_hit" }, Hits4(false, false, true, out int s1),
                "sqa.k = 0 sau mỗi lần trúng (f_heavy_trace.out)");
            Assert.AreEqual(1, s1, "sqla.a(20) + sqdb.a() chỉ ở lần trúng đầu");
            CollectionAssert.AreEqual(new[] { "5 atk_miss", "14 atk_miss", "23 atk_miss", "32 atk_miss" }, Hits4(true, true, true, out int s2), "sqfp.a(1, 1, 1)");
            Assert.AreEqual(1, s2, "rung theo k, không theo âm (game_pl_31_11000.out)");
            CollectionAssert.AreEqual(new[] { "5 atk_block", "14 atk_block", "23 atk_block", "32 atk_block" }, Hits4(false, true, true, out _), "sqfp.a(0, 1, 1)");
            CollectionAssert.AreEqual(new[] { "5 atk_hit", "14 atk_hit", "23 atk_hit", "32 atk_hit" }, Hits4(false, false, false, out int s3));
            Assert.AreEqual(0, s3);
        }

        [Test]
        public void The_heavy_hit_shake_runs_twenty_ticks_through_the_sqnf_tables()
        {
            var shake = new ScreenShake();
            shake.Step();
            Assert.AreEqual((0, 0), (shake.X, shake.Y));
            shake.Start();
            var seen = new System.Collections.Generic.List<(int, int)>();
            for (int t = 0; t < 22; t++)
            {
                shake.Step();
                seen.Add((shake.X, shake.Y));
            }
            var cycle = new[] { (0, 0), (0, -7), (0, 7), (7, 0), (-7, 0) };
            for (int t = 0; t < 19; t++) Assert.AreEqual(cycle[t % 5], seen[t], "shake_tick.out q = " + (19 - t));
            Assert.AreEqual((0, 0), seen[19], "q = 0");
            Assert.AreEqual((0, 0), seen[21]);
        }

        static FxSheet Fx(string path) => FxSheet.Read(System.IO.File.ReadAllBytes(System.IO.Path.Combine(UnityEngine.Application.dataPath, "GameAssets", path)));

        [Test]
        public void A_dead_mob_plays_its_non_looping_action_once_and_stays_on_the_last_step()
        {
            FxSheet chicken = Fx("mobs/100009.fx.bytes");
            Assert.IsFalse(chicken.Action(BattleFighterSpec.Down).Loop, "tấm 100009 động tác 4: cờ lặp 0");
            var mob = new FighterMotion(true, 1, 743, 420, 117, 71, a => chicken.Action(a).Length, chicken.Actions.Length, a => chicken.Action(a).Loop);
            mob.Die();
            var steps = new System.Collections.Generic.List<int>();
            for (int t = 0; t < 30; t++)
            {
                mob.Step();
                steps.Add(chicken.Action(mob.State).StepAt(mob.Tick));
            }
            Assert.AreEqual(11, mob.Tick, "sqfa.a_30 0xc31af4: không lặp thì dừng ở bước cuối");
            Assert.AreEqual(-1, steps[steps.Count - 1], "bước cuối −1 = ẩn");
            CollectionAssert.AreEqual(new[] { -1, 0, -1, 0 }, steps.GetRange(0, 4), "nháy");
            mob.Attack(new FighterMotion(false, 0, 232, 420, 84, 81), 31, false, false, false, false, false);
            for (int t = 0; t < 12; t++) mob.Step();
            Assert.Less(mob.Tick, chicken.Action(BattleFighterSpec.Swing).Length, "động tác lặp vẫn quay vòng");
        }

        [Test]
        public void Rage_fire_runs_actions_zero_one_two_then_turns_off()
        {
            FxSheet rage = Fx("vfx/battle/9200.fx.bytes");
            var seen = new System.Collections.Generic.List<(int, int)>();
            for (int t = 0; t < 14; t++) seen.Add(FighterMotion.RageAt(t, a => rage.Action(a)?.Length ?? 0));
            CollectionAssert.AreEqual(new[] { (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 2), (1, 3), (1, 4), (2, 0), (2, 1), (-1, -1), (-1, -1), (-1, -1) },
                seen, "sqec.b_ 0xb627e0: 4 tick động tác 0, 5 tick động tác 1, 2 tick động tác 2, rồi F = false (giả lập ec.py)");
            Assert.IsTrue(FighterMotion.RageFront(1, 3));
            Assert.IsTrue(FighterMotion.RageFront(1, 4));
            Assert.IsFalse(FighterMotion.RageFront(1, 2));
            Assert.IsFalse(FighterMotion.RageFront(0, 3));
            Assert.AreEqual(12, rage.Action(BattleFighterSpec.Rage.FrontFrameAction).Steps[0][0].Frame, "sqdx.a(3, 0, 0) = khung 12");
        }

        [Test]
        public void Rage_front_spots_follow_sqec_c_and_the_third_sits_a_frame_height_plus_9_above()
        {
            int frameH = 132 / BattleFighterSpec.Fx.SheetDivisor;
            Assert.AreEqual((105f, 195f), FighterMotion.RageSpot(100, 200, BattleFighterSpec.Rage.Front[0], frameH), "sqdx.b(t, A + 5, B − 5, 5, 40) 0xb68d08");
            Assert.AreEqual((99f, 193f), FighterMotion.RageSpot(100, 200, BattleFighterSpec.Rage.Front[1], frameH), "sqdx.b(t, A − 1, B − 7, 5, 36) 0xb6a6ec");
            Assert.AreEqual((102f, 125f), FighterMotion.RageSpot(100, 200, BattleFighterSpec.Rage.Front[2], frameH), "sqdx.b(t, A + 2, B − sqdx.b(t) − 9, 0, 33) 0xb6b768, c = 2");
            Assert.AreEqual((102f, 59f), FighterMotion.RageSpot(100, 200, BattleFighterSpec.Rage.Front[2], 132), "c = 1: B − 141");
        }

        [Test]
        public void Rage_front_turned_frame_moves_right_by_width_and_takes_the_anchor_from_the_unturned_size()
        {
            Assert.AreEqual((-32f, 68f), FighterMotion.RageFrontTopLeft(100, 200, 150, 132, 40, true),
                "sql.a47 0x25886d0, phép 5: x += w (0x2588de8) rồi neo theo w, h chưa xoay (0x25890e0), xoay −90 quanh góc trên-trái");
            Assert.AreEqual((118f, 68f), FighterMotion.RageFrontTopLeft(100, 200, 150, 132, 36, true));
            Assert.AreEqual((25f, 68f), FighterMotion.RageFrontTopLeft(100, 200, 150, 132, 33, false));
        }

        [Test]
        public void Rage_shield_and_cast_ball_draw_at_half_size_and_the_ball_sits_beside_the_head()
        {
            Assert.AreEqual(2, BattleFighterSpec.Fx.SheetDivisor, "sqdw.a(9200 | 9207 | 9210, 2) = 2 (dw.py)");
            FxAction ball = Fx("vfx/battle/9210.fx.bytes").Action(BattleFighterSpec.Ball.Action);
            int w = ball.Width / BattleFighterSpec.Fx.SheetDivisor;
            Assert.AreEqual(102, w);
            Assert.AreEqual((179, 347), FighterMotion.BallAt(232, 339, 84, w, false), "sqnm.a_7 0x1696648, h = 0: (A − 53, B + 8), B = đỉnh hộp");
            Assert.AreEqual((272, 347), FighterMotion.BallAt(232, 339, 100, w, true), "h = 2: A + C − w + 42");
        }

        [Test]
        public void Every_state_change_is_reported_even_into_the_same_state()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            var states = new System.Collections.Generic.List<int>();
            p.StateSet += states.Add;
            p.Hit(false, false);
            p.Hit(false, false);
            p.Cast();
            CollectionAssert.AreEqual(new[] { BattleFighterSpec.Hurt, BattleFighterSpec.Hurt, BattleFighterSpec.Cast }, states);
        }
    }
}
