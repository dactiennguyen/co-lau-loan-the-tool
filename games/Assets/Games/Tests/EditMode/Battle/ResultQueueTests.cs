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
            q.HoldBlow(new MoveResult { Blow = true });
            q.Abort = abort;
            Assert.AreSame(abort, q.TakeAbort());
            Assert.IsNull(q.Abort);
            Assert.AreEqual(0, q.HeldBlows);
            Assert.IsNull(q.TakeHeldBlow());
            Assert.AreEqual(0, q.Count);
        }

        [Test]
        public void The_held_blow_is_taken_once()
        {
            var q = new ResultQueue();
            var blow = new MoveResult { Blow = true };
            q.HoldBlow(blow);
            Assert.AreSame(blow, q.TakeHeldBlow());
            Assert.IsNull(q.TakeHeldBlow());
        }

        // Bạch Hổ, Luyện Ngục: nước diễn lâu, hai đòn theo giờ tới trước khi áp: giữ cả hai, đúng thứ tự.
        [Test]
        public void Every_held_blow_is_kept_in_arrival_order()
        {
            var q = new ResultQueue();
            MoveResult a = new MoveResult { Blow = true }, b = new MoveResult { Blow = true };
            q.HoldBlow(a);
            q.HoldBlow(b);
            Assert.AreEqual(2, q.HeldBlows);
            Assert.AreSame(a, q.TakeHeldBlow());
            Assert.AreSame(b, q.TakeHeldBlow());
            Assert.IsNull(q.TakeHeldBlow());
        }
    }
}
