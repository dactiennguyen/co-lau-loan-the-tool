using System;
using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using NUnit.Framework;

namespace Games.Tests
{
    public class HintTimerTests
    {
        static readonly int HintTicks = BattleFlowSpec.HintMs / BattleFlowSpec.TickMs;

        static Board Playable()
        {
            var b = new Board();
            string[] rows =
            {
                "01230123", "12301230", "23012301", "33123012",
                "01230123", "12301230", "23012301", "00123012",
            };
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++) b[r, c] = (short)(rows[r][c] - '0');
            return b;
        }

        [Test]
        public void The_hint_is_due_after_the_hint_delay_once_per_turn()
        {
            var h = new HintTimer(new Random(1));
            h.Restart(100);
            Assert.IsFalse(h.Due(100 + HintTicks - 1));
            Assert.IsTrue(h.Due(100 + HintTicks));
            h.Pick(Playable());
            Assert.IsFalse(h.Due(100 + HintTicks * 3), "mỗi lượt gợi ý một lần");
            h.Restart(500);
            Assert.IsFalse(h.Due(500));
            Assert.IsTrue(h.Due(500 + HintTicks));
        }

        [Test]
        public void The_hint_draws_one_number_from_the_seeded_rng()
        {
            Board b = Playable();
            List<Move> moves = Rules.LegalMoves(b);
            Assert.Greater(moves.Count, 1, "bàn mẫu có nhiều nước");
            var rng = new Random(42);
            var expect = new Random(42);
            var h = new HintTimer(rng);
            Assert.AreEqual(moves[expect.Next(moves.Count)], h.Pick(b));
            Assert.AreEqual(expect.Next(), rng.Next(), "đúng một lần rút");
        }
    }
}
