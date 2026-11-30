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
            var mob = new FighterMotion(true, 1, 860 - 116, 420, 116, 71, m => m == F.Swing ? 8 : m == F.Hurt ? 8 : 28, 5);
            return (player, mob);
        }

        [Test]
        public void One_v_one_stands_in_slots_two_and_five()
        {
            Assert.AreEqual((232, 420), BattleGeometry.Spot(2, 1068, 500, 48));
            Assert.AreEqual((860, 420), BattleGeometry.Spot(5, 1068, 500, 48));
        }

        [Test]
        public void The_player_lunges_in_two_ticks_hits_on_tick_twelve_of_the_swing_and_hops_home()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            p.Attack(m, F.Flags.SwordHits, false, false, false, false, false);
            Assert.AreEqual(F.Lunge, p.State);
            int target = m.X + m.W / 2 - p.W;
            p.Step();
            p.Step();
            Assert.AreEqual(target, p.X);
            Assert.AreEqual(F.Swing, p.State);
            for (int i = 0; i < F.Player.Swing.Length - F.ImpactFromEnd; i++) p.Step();
            Assert.AreEqual(F.Idle, m.State);
            p.Step();
            Assert.AreEqual(F.Hurt, m.State);
            int ticks = 0;
            while (p.State == F.Swing && ticks < 100) { p.Step(); ticks++; }
            Assert.AreEqual(F.Back, p.State);
            p.Step();
            Assert.AreEqual(420 - 10, p.Y);
            p.Step();
            Assert.AreEqual(F.Idle, p.State);
            Assert.AreEqual(232, p.X);
            Assert.AreEqual(420, p.Y);
        }

        [Test]
        public void A_miss_steps_the_player_back_ten_then_forward_and_shows_the_miss_text()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            string text = null;
            p.Text += t => text = t;
            m.Attack(p, F.Flags.SwordHits, true, false, false, false, false);
            for (int i = 0; i < 6; i++) m.Step();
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
        public void The_mob_hits_on_the_first_tick_of_its_swing_then_turns_and_walks_home()
        {
            (FighterMotion p, FighterMotion m) = Duel();
            int home = m.X;
            m.Attack(p, F.Flags.SwordHits, false, false, false, false, false);
            int ticks = 0;
            while (m.State != F.Swing && ticks < 20) { m.Step(); ticks++; }
            Assert.AreEqual(F.Idle, p.State);
            m.Step();
            Assert.AreEqual(F.Hurt, p.State);
            while (!(m.State == F.Lunge && m.FacingAway) && ticks < 100) { m.Step(); ticks++; }
            Assert.IsTrue(m.FacingAway);
            while (m.State != F.Idle && ticks < 200) { m.Step(); ticks++; }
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
