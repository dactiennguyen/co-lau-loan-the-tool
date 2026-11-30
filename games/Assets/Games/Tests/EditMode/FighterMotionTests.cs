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
    }
}
