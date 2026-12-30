using System;
using Games.Core.Match3;
using Games.Core.Trials;

namespace Games.Core.Ai
{
    /// <summary>
    /// Phần thêm của tự đánh trong trận Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md mục 6): chọn Đỡ hay Phản theo máu và số viên còn
    /// thiếu, viên nào đáng ăn để phá chiêu, lúc nào để dành chưởng. Các số lấy từ mô phỏng của server (<c>trials::balance</c>).
    /// </summary>
    public static class TrialPlan
    {
        /// <summary>Lúc sứ quân choáng, sát thương nhân bấy nhiêu.</summary>
        const double OpenFactor = 2;
        /// <summary>Mất hơn phần máu này thì Đỡ cho chắc.</summary>
        const double HurtGuards = 0.45;
        /// <summary>Còn dưới bấy nhiêu lượt mà Phản còn thiếu hơn bấy nhiêu viên thì quay sang Đỡ.</summary>
        const int LateTurns = 3;
        const double LateMissing = 3;
        /// <summary>Một lượt ăn được nhiều nhất cỡ này viên của một loại: thiếu hơn thì coi như Phản không kịp.</summary>
        const double PiecesPerTurn = 3.5;
        /// <summary>Giá trị tính bằng kiếm: một viên Đỡ, một viên Phản, làm xong Phản; một viên tim khi cạn máu (máu còn dùng cho ải sau).</summary>
        const double GuardSwords = 1, CounterSwords = 0.87, BreakSwords = 4, HeartSwords = 1;
        /// <summary>Phản còn thiếu không quá bấy nhiêu viên thì để dành chưởng cho lúc gấp đôi.</summary>
        const double SaveMissing = 3;
        /// <summary>Thẻ Phá Trận: một viên tính bằng bấy nhiêu viên ở thanh Phản, theo bậc (0: không có thẻ).</summary>
        static readonly double[] BreakerPiece = { 1, 1.5, 1.75 };

        /// <summary>Số nhân sát thương của mình lúc này.</summary>
        public static double Factor(TrialCharge? t) => t != null && t.Double ? OpenFactor : 1;

        static double Missing(TrialCharge t) => (t.CounterNeed - t.CounterHave) / (double)TrialCharge.Piece;

        static double CounterPieces(Outcome o, TrialCharge t) =>
            o.Cleared[t.CounterKind] * BreakerPiece[Math.Min(t.HandLevel(TrialCards.Breaker), BreakerPiece.Length - 1)];

        /// <summary>Đang nhắm Đỡ (true) hay Phản (false).</summary>
        public static bool Guards(in AiSide me, TrialCharge t) => Hurt(me) > HurtGuards || t.Left < LateTurns && Missing(t) > LateMissing;

        static double Hurt(in AiSide me) => me.HpMax > 0 && !double.IsInfinity(me.HpMax) ? Math.Max(0, 1 - me.Hp / me.HpMax) : 0;

        /// <summary>Nước ăn <paramref name="o"/> làm xong Phản.</summary>
        public static bool Breaks(Outcome o, TrialCharge? t) => t != null && t.Charging && CounterPieces(o, t) >= Missing(t);

        /// <summary>Phần đáng thêm (HP) của các viên <paramref name="o"/> ăn được.</summary>
        public static double Worth(Outcome o, in AiSide me, TrialCharge? t)
        {
            if (t == null) return 0;
            double sword = me.Sword / Factor(t), swords = HeartSwords * Hurt(me) * o.Count(Piece.Heart);
            if (t.Charging)
            {
                double missing = Missing(t), pieces = Math.Min(CounterPieces(o, t), missing);
                if (pieces >= missing) swords += BreakSwords;
                if (Guards(me, t)) swords += GuardSwords * Math.Min(o.Cleared[t.GuardKind], Math.Max(0, t.GuardNeed - t.GuardHave));
                else if (missing <= PiecesPerTurn * t.Left) swords += CounterSwords * pieces;
            }
            return swords * sword;
        }

        /// <summary>Đang nhắm Phản và sắp được: để dành chưởng đánh cho lúc gấp đôi.</summary>
        public static bool SavesSkill(in AiSide me, TrialCharge? t) =>
            t != null && t.Charging && !t.Double && Missing(t) <= SaveMissing && !Guards(me, t);
    }
}
