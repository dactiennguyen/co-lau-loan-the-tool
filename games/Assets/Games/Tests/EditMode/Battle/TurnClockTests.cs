using Games.Core.Battle.Rules;
using NUnit.Framework;

namespace Games.Tests
{
    public class TurnClockTests
    {
        const int Tick = BattleFlowSpec.TickMs;

        [Test]
        public void Elapsed_and_remaining_count_ticks_from_the_turn_start()
        {
            var c = new TurnClock(30000, timed: false);
            c.OpenTurn(10);
            Assert.AreEqual(10, c.StartTick);
            Assert.IsTrue(c.Started);
            Assert.AreEqual(5 * Tick, c.ElapsedMs(15));
            Assert.AreEqual(30000 - 5 * Tick, c.RemainingMs(15));
        }

        [Test]
        public void A_normal_battle_restarts_the_clock_every_turn()
        {
            var c = new TurnClock(30000, timed: false);
            c.OpenTurn(10);
            c.OpenTurn(40);
            Assert.AreEqual(40, c.StartTick);
        }

        [Test]
        public void A_timed_battle_keeps_the_blow_clock_across_own_turns()
        {
            var c = new TurnClock(30000, timed: true);
            c.StartAt(3);
            c.OpenTurn(40);
            Assert.AreEqual(3, c.StartTick, "nước của mình không đặt lại đồng hồ đòn quái");

            var fresh = new TurnClock(30000, timed: true);
            fresh.OpenTurn(40);
            Assert.AreEqual(40, fresh.StartTick, "chưa đặt mốc lần nào thì lượt đầu đặt");
        }

        [Test]
        public void A_blow_restarts_the_clock_and_takes_its_next_delay()
        {
            var c = new TurnClock(30000, timed: true);
            c.Restart(50, 27000);
            Assert.AreEqual((50, 27000), (c.StartTick, c.TurnMs));
            c.Restart(80, 0);
            Assert.AreEqual((80, 27000), (c.StartTick, c.TurnMs), "0 giữ độ dài cũ");
        }

        [Test]
        public void The_end_blow_restarts_only_the_time_bar()
        {
            var c = new TurnClock(30000, timed: true);
            c.StartAt(10);
            Assert.AreEqual(10 * Tick, c.BlowElapsedMs(20));
            c.MarkEndBlow(18);
            Assert.AreEqual(2 * Tick, c.BlowElapsedMs(20));
            Assert.AreEqual(10 * Tick, c.ElapsedMs(20), "đồng hồ số giữ nguyên");
        }

        [Test]
        public void The_clock_stops_outside_turn_states_unless_kept_once()
        {
            var c = new TurnClock(30000, timed: false);
            Assert.IsFalse(c.StopsOn(BattleState.Swap, false));
            Assert.IsFalse(c.StopsOn(BattleState.SwapBack, false));
            Assert.IsFalse(c.StopsOn(BattleState.Turn, false));
            Assert.IsFalse(c.StopsOn(BattleState.Input, false));
            Assert.IsTrue(c.StopsOn(BattleState.Idle, false));
            c.KeepRunningOnce();
            Assert.IsFalse(c.StopsOn(BattleState.Idle, false));
            Assert.IsTrue(c.StopsOn(BattleState.Idle, false), "giữ một lần");
        }

        [Test]
        public void A_timed_battle_clock_runs_until_the_battle_ends()
        {
            var c = new TurnClock(30000, timed: true);
            Assert.IsFalse(c.StopsOn(BattleState.Clear, false));
            Assert.IsFalse(c.StopsOn(BattleState.Skill, false));
            Assert.IsTrue(c.StopsOn(BattleState.End, false));
            Assert.IsTrue(c.StopsOn(BattleState.Idle, true));
        }
    }
}
