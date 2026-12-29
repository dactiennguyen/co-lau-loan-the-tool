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
        public void The_end_blow_restarts_only_the_time_bar_when_the_mob_swings()
        {
            var c = new TurnClock(30000, timed: true);
            c.StartAt(10);
            Assert.AreEqual(10 * Tick, c.BlowElapsedMs(20));
            c.MarkSwing(18, end: true);
            Assert.AreEqual(2 * Tick, c.BlowElapsedMs(20));
            Assert.AreEqual(30000, c.BlowBarMs, "đòn hết trận giữ độ dài cũ");
            Assert.AreEqual(10 * Tick, c.ElapsedMs(20), "đồng hồ số giữ nguyên");
        }

        // Đòn tới ở tick 100 mà quái chờ nước của mình diễn xong, chém ở tick 150: thanh vẫn đầy tới lúc chém, rồi về 0 và đầy đúng lúc
        // đòn kế tới (tick 100 + 27 s).
        [Test]
        public void The_time_bar_restarts_when_the_mob_swings_and_fills_at_the_next_blow()
        {
            var c = new TurnClock(30000, timed: true);
            c.StartAt(0);
            c.Restart(100, 27000);
            Assert.AreEqual(140 * Tick, c.BlowElapsedMs(140), "chưa chém: thanh còn đoạn cũ");
            Assert.AreEqual(30000, c.BlowBarMs);
            c.MarkSwing(150, end: false);
            Assert.AreEqual(0, c.BlowElapsedMs(150));
            Assert.AreEqual(27000 - 50 * Tick, c.BlowBarMs, "đầy đúng lúc đòn kế tới");
            Assert.AreEqual(c.RemainingMs(170), c.BlowBarMs - c.BlowElapsedMs(170));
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
