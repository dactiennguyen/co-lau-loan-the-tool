using Games.Core.Art;
using Games.Core.Battle;
using Games.Core.Specs;
using NUnit.Framework;
using F = Games.Core.Specs.BattleFighterSpec;

namespace Games.Tests
{
    public class FighterMotionTests
    {
        static (FighterMotion player, FighterMotion mob) Duel()
        {
            var player = new FighterMotion(false, 0, 232, 420, F.Player.FrameW, F.Player.FrameH);
            var mob = new FighterMotion(true, 1, 860 - 117, 420, 117, 71, m => m == F.Swing ? 8 : m == F.Hurt ? 8 : m == F.Lunge ? 1 : 28, 5);
            return (player, mob);
        }

        [Test]
        public void One_v_one_stands_in_slots_two_and_five()
        {
            Assert.AreEqual((232, 420), BattleGeometry.Spot(2, 1068, 500, 48));
            Assert.AreEqual((860, 420), BattleGeometry.Spot(5, 1068, 500, 48));
        }

        static int Hits => F.Flags.SwordHits - F.Spark.Trim;

        [Test]
        public void The_player_swing_loops_while_the_hit_counter_runs_and_hits_on_step_twelve_of_each_loop()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            p.Attack(m, Hits, false, false, false, false, false);
            Assert.AreEqual(F.Lunge, p.State);
            var hurt = new System.Collections.Generic.List<int>();
            int back = -1, idle = -1, arrive = -1;
            for (int t = 0; t < 60; t++)
            {
                int before = m.State;
                p.Step();
                m.Step();
                if (arrive < 0 && p.State == F.Swing) arrive = t;
                if (m.State == F.Hurt && (before != F.Hurt || m.Tick == 1)) hurt.Add(t);
                if (back < 0 && p.State == F.Back) back = t;
                if (idle < 0 && back >= 0 && p.State == F.Idle) idle = t;
            }
            Assert.AreEqual(2, arrive);
            Assert.AreEqual(new[] { 14, 32 }, hurt.ToArray());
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
            while (p.State != F.Back && t++ < 100) p.Step();
            p.Step();
            Assert.AreEqual(420 - 10, p.Y);
            p.Step();
            Assert.AreEqual(420 - 10, p.Y);
            p.Step();
            Assert.AreEqual(F.Idle, p.State);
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
            Assert.AreEqual(F.Fx.Miss, text);
            Assert.AreEqual(F.Dodge, p.State);
            int minX = p.X;
            for (int i = 0; i < 12; i++) { p.Step(); minX = System.Math.Min(minX, p.X); }
            Assert.AreEqual(232 - F.PlayerDodge, minX);
            Assert.AreEqual(232, p.X);
            Assert.AreEqual(F.Idle, p.State);
        }

        [Test]
        public void Full_rage_waits_thirteen_ticks_before_the_dash()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            int fx = 0;
            p.Effect += c => fx = c;
            p.Attack(m, F.Flags.SwordHits, false, false, false, true, false);
            Assert.AreEqual(F.Fx.Rage, fx);
            Assert.AreEqual(F.Idle, p.State);
            for (int i = 0; i < F.Delay - 1; i++) p.Step();
            Assert.AreEqual(F.Idle, p.State);
            p.Step();
            Assert.AreEqual(F.Lunge, p.State);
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
                if (p.State == F.Hurt && p.Tick == 0 && (before != F.Hurt || tick != 0)) hits.Add(t);
                if (turn < 0 && m.FacingAway) turn = t;
                if (idle < 0 && turn >= 0 && m.State == F.Idle) idle = t;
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
            m.Attack(p, F.Flags.SwordHits, false, false, false, false, false);
            Assert.IsTrue(m.Leading);
            m.Die();
            Assert.IsFalse(m.Leading);
        }

        static FxSheet Fx(string path) => FxSheet.Read(System.IO.File.ReadAllBytes(System.IO.Path.Combine(UnityEngine.Application.dataPath, "GameAssets", path)));

        [Test]
        public void A_dead_mob_plays_its_non_looping_action_once_and_stays_on_the_last_step()
        {
            FxSheet chicken = Fx("mobs/100009.fx.bytes");
            Assert.IsFalse(chicken.Action(F.Down).Loop, "tấm 100009 động tác 4: cờ lặp 0");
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
            Assert.Less(mob.Tick, chicken.Action(F.Swing).Length, "động tác lặp vẫn quay vòng");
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
            Assert.AreEqual(12, rage.Action(F.Rage.FrontFrameAction).Steps[0][0].Frame, "sqdx.a(3, 0, 0) = khung 12");
        }

        [Test]
        public void Rage_front_spots_follow_sqec_c_and_the_third_sits_a_frame_height_plus_9_above()
        {
            int frameH = 132 / F.Fx.SheetDivisor;
            Assert.AreEqual((105f, 195f), FighterMotion.RageSpot(100, 200, F.Rage.Front[0], frameH), "sqdx.b(t, A + 5, B − 5, 5, 40) 0xb68d08");
            Assert.AreEqual((99f, 193f), FighterMotion.RageSpot(100, 200, F.Rage.Front[1], frameH), "sqdx.b(t, A − 1, B − 7, 5, 36) 0xb6a6ec");
            Assert.AreEqual((102f, 125f), FighterMotion.RageSpot(100, 200, F.Rage.Front[2], frameH), "sqdx.b(t, A + 2, B − sqdx.b(t) − 9, 0, 33) 0xb6b768, c = 2");
            Assert.AreEqual((102f, 59f), FighterMotion.RageSpot(100, 200, F.Rage.Front[2], 132), "c = 1: B − 141");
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
            Assert.AreEqual(2, F.Fx.SheetDivisor, "sqdw.a(9200 | 9207 | 9210, 2) = 2 (dw.py)");
            FxAction ball = Fx("vfx/battle/9210.fx.bytes").Action(F.Ball.Action);
            int w = ball.Width / F.Fx.SheetDivisor;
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
            CollectionAssert.AreEqual(new[] { F.Hurt, F.Hurt, F.Cast }, states);
        }
    }
}
