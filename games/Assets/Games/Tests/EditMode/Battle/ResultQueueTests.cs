using Games.Core.Battle.Rules;
using NUnit.Framework;

namespace Games.Tests
{
    public class ResultQueueTests
    {
        [Test]
        public void Results_come_out_in_arrival_order()
        {
            var q = new ResultQueue();
            MoveResult a = new MoveResult { Side = 1 }, b = new MoveResult { Side = 1, Skill = 1002 };
            q.Add(a);
            q.Add(b);
            Assert.AreEqual(2, q.Count);
            Assert.IsFalse(q.NextIsCast);
            Assert.AreSame(a, q.Take());
            Assert.IsTrue(q.NextIsCast);
            Assert.AreSame(b, q.Take());
            Assert.IsFalse(q.NextIsCast);
        }

        [Test]
        public void Taking_the_abort_drops_the_held_blow_and_every_waiting_result()
        {
            var q = new ResultQueue();
            var abort = new MoveResult { End = true, Aborted = true };
            q.Add(new MoveResult());
            q.HeldBlow = new MoveResult { Blow = true };
            q.Abort = abort;
            Assert.AreSame(abort, q.TakeAbort());
            Assert.IsNull(q.Abort);
            Assert.IsNull(q.HeldBlow);
            Assert.AreEqual(0, q.Count);
        }

        [Test]
        public void The_held_blow_is_taken_once()
        {
            var q = new ResultQueue();
            var blow = new MoveResult { Blow = true };
            q.HeldBlow = blow;
            Assert.AreSame(blow, q.TakeHeldBlow());
            Assert.IsNull(q.TakeHeldBlow());
        }
    }
}
