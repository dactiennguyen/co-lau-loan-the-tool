using System;
using Games.Core.Match3;
using Games.Core.Trials;

namespace Games.Core.Ai
{
    /// <summary>
    /// Phần thêm của tự đánh trong trận Thập Nhị Ải (game-server/docs/rules/trials.md): chọn Đỡ hay Phản theo máu và số viên còn
    /// thiếu, viên nào đáng ăn để phá chiêu, lúc nào để dành chưởng. Các số lấy từ mô phỏng của server (<c>trials::balance</c>).
    /// </summary>
    public static class TrialPlan
    {
        /// <summary>Mất hơn phần máu này thì Đỡ cho chắc.</summary>
        const double HurtGuards = 0.45;
        /// <summary>Còn dưới bấy nhiêu lượt mà Phản còn thiếu hơn bấy nhiêu lượt khéo (<see cref="Pace"/>) thì quay sang Đỡ.</summary>
        const int LateTurns = 3;
        const double LateMissing = 0.86;
        /// <summary>Một lượt khéo thì thanh được cỡ này: viên của một loại, phần hơn của nửa bàn, gạch. Thiếu hơn số đó mỗi lượt thì coi như Phản không kịp.</summary>
        const double PieceTurn = 3.5, HalfTurn = 4, BrickTurn = 0.8;
        /// <summary>Giá trị tính bằng kiếm: một viên Đỡ, một viên Phản, làm xong Phản; một viên tim khi cạn máu (máu còn dùng cho ải sau).</summary>
        const double GuardSwords = 1, CounterSwords = 0.87, BreakSwords = 4, HeartSwords = 1;
        /// <summary>Vỡ một viên gạch; phá trúng vuốt hổ; một viên Đỡ khỏi trúng tên; mỗi viên kiếm làm đòn mạnh thêm.</summary>
        const double BrickSwords = 0.7, ClawSwords = 3, ArrowSwords = 1.7, DecreeSwords = 0.5;
        /// <summary>Thẻ Phá Trận: một viên tính bằng bấy nhiêu viên ở thanh Phản, theo bậc (0: không có thẻ).</summary>
        static readonly double[] BreakerPiece = { 1, 1.5, 1.75 };

        /// <summary>Số nhân sát thương của mình lúc này: sứ quân choáng, đang có khiên hay thành, đang bị cướp sức đánh.</summary>
        public static double Factor(TrialCharge? t)
        {
            if (t == null) return 1;
            bool walled = t.Charging && !t.Double && (t.Trick == TrialTrick.Ward || t.Trick == TrialTrick.Wall);
            double open = t.Double ? 1 + t.OpenPercent / 100.0 : walled ? 1 - t.Value / 100.0 : 1;
            return Math.Max(MinFactor, open * (1 - t.Stolen / 100.0));
        }

        const double MinFactor = 0.05;

        static double Pace(TrialCharge t) => t.CounterKind == TrialGem.Bricks ? BrickTurn : t.CounterKind == TrialGem.Outside ? HalfTurn : PieceTurn;

        /// <summary>Phản chỉ còn thiếu cỡ một lượt.</summary>
        static bool Near(TrialCharge t) => Missing(t) <= LateMissing * Pace(t);

        static double Missing(TrialCharge t) => (t.CounterNeed - t.CounterHave) / (double)TrialCharge.Piece;

        /// <summary>Bỏ khỏi <paramref name="o"/> các viên phá dưới nước: server không tính chúng.</summary>
        public static void Drown(Outcome o, TrialCharge? t)
        {
            if (t == null || !t.Charging || t.Trick != TrialTrick.Tide) return;
            int kinds = Piece.Kinds.Count;
            for (int row = 0; row < Match3Spec.BoardSize; row++)
            {
                if (!t.InZone(row * Match3Spec.BoardSize)) continue;
                for (int k = 0; k < kinds; k++)
                {
                    o.Cleared[k] -= o.Rows[row * kinds + k];
                    o.Rows[row * kinds + k] = 0;
                }
            }
        }

        /// <summary>Một thanh được thêm bao nhiêu từ <paramref name="o"/>. Vùng và nửa bàn luôn là các cột trọn vẹn.</summary>
        static int Pieces(Outcome o, TrialCharge t, int kind)
        {
            int n = 0;
            if (kind == TrialGem.Bricks)
            {
                for (ulong hit = o.Cells & t.Zone; hit != 0; hit &= hit - 1) n++;
                return n;
            }
            if (kind < TrialGem.Half) return o.Cleared[kind];
            for (int c = 0; c < Match3Spec.BoardSize; c++)
                if (t.InZone(c) == (kind != TrialGem.Outside)) n += o.Cols[c];
            return n;
        }

        /// <summary>Thanh Đỡ được thêm (giằng co: hay bớt) bao nhiêu.</summary>
        static int GuardPieces(Outcome o, TrialCharge t) =>
            Pieces(o, t, t.GuardKind) - (t.Trick == TrialTrick.Shift ? Pieces(o, t, t.CounterKind) : 0);

        static double CounterPieces(Outcome o, TrialCharge t)
        {
            int n = Pieces(o, t, t.CounterKind);
            // Gạch đếm nguyên viên: thẻ Phá Trận đã làm thành thiếu sẵn gạch.
            if (t.CounterKind == TrialGem.Bricks) return n;
            double all = n * BreakerPiece[Math.Min(t.HandLevel(TrialCards.Breaker), BreakerPiece.Length - 1)];
            return t.Trick == TrialTrick.Shift ? all - Pieces(o, t, t.GuardKind) : all;
        }

        /// <summary>Đang nhắm Đỡ (true) hay Phản (false). Giằng co thì theo một bên tới cùng: sắp ra đòn thì theo bên gần đầy hơn, Đỡ đầy rồi thì giữ.</summary>
        public static bool Guards(in AiSide me, TrialCharge t)
        {
            bool full = t.GuardHave >= t.GuardNeed;
            if (t.Trick == TrialTrick.Shift) return full || t.Left < LateTurns && t.GuardHave * t.CounterNeed > t.CounterHave * t.GuardNeed;
            if (full) return false;
            return Hurt(me) > HurtGuards || t.Left < LateTurns && !Near(t);
        }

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
                bool guards = Guards(me, t), last = t.Left <= 1, breaks = pieces >= missing;
                if (breaks) swords += BreakSwords;
                // Quy viên của nửa bàn, gạch về viên thường.
                double same = PieceTurn / Pace(t), guardSame = t.Trick == TrialTrick.Shift ? same : 1;
                int guard = GuardPieces(o, t);
                // Lượt cuối: Phản dở dang không được gì, viên Đỡ nào cũng bớt đòn.
                if (guards || last && !breaks) swords += GuardSwords * guardSame * Math.Min(guard, Math.Max(0, t.GuardNeed - t.GuardHave));
                if (!guards && (!last || breaks) && missing <= Pace(t) * t.Left) swords += CounterSwords * same * pieces;
                if (t.CounterKind == TrialGem.Bricks) swords += BrickSwords * pieces;
                if (t.Trick == TrialTrick.Steal && (o.Cells & t.Zone) != 0) swords += ClawSwords;
                if (t.Trick == TrialTrick.Volley && t.GuardHave < t.GuardNeed && guard > 0) swords += ArrowSwords;
                if (t.Trick == TrialTrick.Decree && t.GuardHave < t.GuardNeed) swords -= DecreeSwords * o.Count(Piece.Sword);
            }
            return swords * sword;
        }

        /// <summary>Đang nhắm Phản và sắp được (gạch: còn một viên): để dành chưởng đánh cho lúc gấp đôi.</summary>
        public static bool SavesSkill(in AiSide me, TrialCharge? t) =>
            t != null && t.Charging && !t.Double && (Near(t) || Missing(t) <= 1) && !Guards(me, t);
    }
}
