using System.Collections.Generic;

namespace Games.Core.Trials
{
    /// <summary>
    /// "Tự leo": máy đi tiếp giữa hai ải thay người chơi (docs/remake/thap-nhi-ai-plan.md mục 6), tách khỏi Tự động ngoài bản đồ và
    /// Đánh hộ. Trong trận thì tự đánh như thường, có tính Đỡ và Phản (<c>Games.Core.Ai.AutoAi</c>). Hết lượt leo thì tự tắt.
    /// </summary>
    public sealed class TrialClimber
    {
        /// <summary>Thẻ máy ưu tiên khi không có thẻ nào lên bậc.</summary>
        static readonly IReadOnlyList<int> Order = new[]
        {
            TrialCards.Nourish, TrialCards.Vigor, TrialCards.Breaker, TrialCards.LastStand, TrialCards.Chain, TrialCards.FireAttack,
        };

        public bool On { get; set; }

        /// <summary>Gói phải gửi lúc này; null khi không có việc (chưa xuất trận, đã hết lượt).</summary>
        public static byte[]? Next(TrialInfo info) => info.State switch
        {
            TrialState.Ready => TrialMessages.Enter(),
            TrialState.Cards => TrialMessages.Pick(Choose(info), -1),
            TrialState.Camp => TrialMessages.Camp(false),
            _ => null,
        };

        /// <summary>Thẻ máy lấy: lên bậc trước, rồi theo <see cref="Order"/>; tay đầy mà không lên bậc được thì thôi (−1).</summary>
        public static int Choose(TrialInfo info)
        {
            int best = -1, bestRank = int.MaxValue;
            for (int i = 0; i < info.Offer.Count; i++)
            {
                TrialCard c = info.Offer[i];
                bool held = info.Holds(c.Id);
                if (!held && info.HandFull) continue;
                int rank = Rank(c.Id) + (held ? 0 : Order.Count + 1);
                if (rank >= bestRank) continue;
                bestRank = rank;
                best = i;
            }
            return best;
        }

        static int Rank(int card)
        {
            for (int i = 0; i < Order.Count; i++)
                if (Order[i] == card) return i;
            return Order.Count;
        }
    }

    /// <summary>Mã thẻ Quân Lệnh của server.</summary>
    public static class TrialCards
    {
        public const int FireAttack = 1, Chain = 2, Nourish = 3, LastStand = 4, Vigor = 5, Breaker = 6;
    }
}
