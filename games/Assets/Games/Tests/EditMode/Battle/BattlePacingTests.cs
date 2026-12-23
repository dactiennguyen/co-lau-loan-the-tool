using Games.Core.Battle.Rules;
using Games.Core.Match3;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattlePacingTests
    {
        [Test]
        public void Pass_through_states_follow_the_state_machine()
        {
            Assert.AreEqual(BattleState.Idle, BattlePacing.Follows(BattleState.SwapBack));
            Assert.AreEqual(BattleState.Drop, BattlePacing.Follows(BattleState.Clear));
            Assert.AreEqual(BattleState.Scan, BattlePacing.Follows(BattleState.Drop));
            Assert.AreEqual(BattleState.Clear, BattlePacing.Follows(BattleState.Scan));
            Assert.AreEqual(BattleState.Input, BattlePacing.Follows(BattleState.Turn));
            Assert.AreEqual(BattleState.Fill, BattlePacing.Follows(BattleState.NewBoard));
            Assert.AreEqual(BattleState.NewBoard, BattlePacing.Follows(BattleState.NoMove));
            foreach (BattleState s in new[] { BattleState.Fill, BattleState.Swap, BattleState.Input, BattleState.Idle, BattleState.Skill,
                         BattleState.End, BattleState.Leave, BattleState.Gone })
                Assert.IsNull(BattlePacing.Follows(s), s.ToString());
        }

        [Test]
        public void The_drop_wait_is_the_fall_of_the_longest_column_plus_one()
        {
            var w = new Wave();
            w.Falls.Add(new Fall(0, 24));
            Assert.AreEqual(BattlePacing.DropTicks(BattleBoardSpec.Cell * 3) + BattleFlowSpec.DropExtra, BattlePacing.DropWait(w, 8));
        }
    }
}
