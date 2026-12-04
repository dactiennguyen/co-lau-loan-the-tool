using System;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using NUnit.Framework;

namespace Games.Tests
{
    public class AutoDriverTests
    {
        sealed class FixedAdvisor : IBattleAdvisor
        {
            public AutoChoice Choice;
            public bool SawRejected;
            public int SawBonus = -1;

            public void Observe(MoveResult result, Outcome settled, Fighter before, int side) { }

            public AutoChoice Decide(Board board, BattleStart start, AutoPlayConfig cfg, bool rejected, int bonusLeft)
            {
                SawRejected = rejected;
                SawBonus = bonusLeft;
                return Choice;
            }
        }

        static int Ceil(int ms) => (ms + BattleFlowSpec.TickMs - 1) / BattleFlowSpec.TickMs;

        [Test]
        public void The_wait_draws_one_number_from_the_auto_rng()
        {
            var expect = new Random(9);
            var d = new AutoDriver(new FixedAdvisor(), new AutoPlayConfig(), new Random(9));
            int want = Math.Max(1, Ceil(BattleFlowSpec.Auto.BaseMs + expect.Next(BattleFlowSpec.Auto.SpreadMs + 1)));
            Assert.AreEqual(want, d.NextWait(0));
        }

        [Test]
        public void The_wait_lasts_past_the_last_result_plus_the_gap()
        {
            var d = new AutoDriver(new FixedAdvisor(), new AutoPlayConfig(), new Random(9));
            d.NoteResult(100);
            int floor = 100 + Ceil(BattleFlowSpec.Auto.AfterResultMs + BattleFlowSpec.Auto.GapMs) - 105;
            Assert.AreEqual(floor, d.NextWait(105));
        }

        [Test]
        public void Count_down_fires_on_the_tick_the_delay_reaches_zero()
        {
            var d = new AutoDriver(new FixedAdvisor(), new AutoPlayConfig(), new Random(1)) { Delay = 2 };
            Assert.IsFalse(d.CountDown());
            Assert.IsTrue(d.CountDown());
            Assert.IsFalse(d.CountDown());
            Assert.AreEqual(0, d.Delay);
        }

        [Test]
        public void Stopping_for_this_battle_turns_auto_off_until_cleared()
        {
            var d = new AutoDriver(new FixedAdvisor(), new AutoPlayConfig(), new Random(1)) { On = true };
            Assert.IsTrue(d.Active);
            d.Stopped = true;
            Assert.IsFalse(d.Active);
        }

        [Test]
        public void Choosing_an_hp_potion_marks_it_taken_and_passes_the_turn_state()
        {
            var advisor = new FixedAdvisor { Choice = new AutoChoice { Kind = AutoChoiceKind.Item, Slot = 3, HpPotion = true } };
            var cfg = new AutoPlayConfig();
            var d = new AutoDriver(advisor, cfg, new Random(1)) { RejectedThisTurn = true };
            AutoChoice c = d.Decide(new Board(), new BattleStart(), 2);
            Assert.AreEqual(3, c.Slot);
            Assert.IsTrue(cfg.PotionTaken);
            Assert.IsTrue(advisor.SawRejected);
            Assert.AreEqual(2, advisor.SawBonus);

            var mp = new AutoPlayConfig();
            advisor.Choice = new AutoChoice { Kind = AutoChoiceKind.Item, Slot = 4 };
            new AutoDriver(advisor, mp, new Random(1)).Decide(new Board(), new BattleStart(), 0);
            Assert.IsFalse(mp.PotionTaken, "bình nội lực không tính");
        }
    }
}
