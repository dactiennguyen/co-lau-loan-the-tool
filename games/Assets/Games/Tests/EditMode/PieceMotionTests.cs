using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using NUnit.Framework;

namespace Games.Tests
{
    public class PieceMotionTests
    {
        [Test]
        public void The_bounce_amplitude_is_a_float_quarter_of_the_speed()
        {
            var p = new PieceMotion();
            p.Fall(0, 0, 0, 1, 1, 0);
            for (int i = 0; i < 20 && p.Row == BattleBoardSpec.RowFall; i++) p.Step();
            Assert.AreEqual(0, p.Bounce);
            PieceDraw d = p.Draw(0.5f);
            float t = 0.5f / BattleBoardSpec.BounceTicks;
            Assert.AreEqual(PieceMotion.Wobble(t, 28 * BattleBoardSpec.BounceGain), d.Shift, 1e-4);
        }
    }
}
