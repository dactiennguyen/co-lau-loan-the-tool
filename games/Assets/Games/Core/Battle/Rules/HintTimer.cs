using System;
using System.Collections.Generic;
using Games.Core.Match3;

namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Gợi ý nước của <see cref="BattleFlow"/>: lượt của mình chờ <see cref="BattleFlowSpec.HintMs"/> không đi thì chỉ một nước hợp lệ
    /// ngẫu nhiên, mỗi lượt một lần. Giữ RNG có seed của trận (chỉ gợi ý rút số từ nó).
    /// </summary>
    public sealed class HintTimer
    {
        readonly Random _rng;
        int _start;
        bool _shown;

        public HintTimer(Random rng) => _rng = rng;

        /// <summary>Lượt mới: đếm lại từ <paramref name="now"/>, cho gợi ý lại.</summary>
        public void Restart(int now)
        {
            _shown = false;
            _start = now;
        }

        public bool Due(int now) => !_shown && (now - _start) * BattleFlowSpec.TickMs >= BattleFlowSpec.HintMs;

        /// <summary>Chọn nước gợi ý (rút một số từ RNG khi bàn còn nước); null khi bàn hết nước. Lượt này không gợi ý nữa.</summary>
        public Move? Pick(Board board)
        {
            _shown = true;
            List<Move> moves = Match3.Rules.LegalMoves(board);
            if (moves.Count == 0) return null;
            return moves[_rng.Next(moves.Count)];
        }
    }
}
