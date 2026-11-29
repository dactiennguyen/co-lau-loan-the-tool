using System;
using System.Collections.Generic;
using Games.Core.Match3;

namespace Games.Core.Ai
{
    /// <summary>
    /// Trọng số chọn nước của quái. Mỗi nước hợp lệ có điểm
    /// x = Σ Piece[k] × số viên loại k của đợt đầu + Cascade × số viên của các đợt sau
    ///   + ExtraTurn (nếu được thêm lượt) + FirstFound (nếu là nước hợp lệ đầu tiên khi quét),
    /// rồi quái bốc thăm với xác suất tỉ lệ e^x. Khi đủ nội lực, quái dùng kỹ năng với xác suất CastChance.
    /// </summary>
    [Serializable]
    public sealed class MobAiWeights
    {
        public string name = "";
        /// <summary>Theo <see cref="Piece.Kinds"/>: kiếm, tim, âm dương, đào, giọt, sao, vàng.</summary>
        public double[] piece = new double[7];
        public double cascade;
        public double extraTurn;
        public double firstFound;
        public double castChance = 0.5;

        public MobAiWeights Clone()
        {
            var w = (MobAiWeights)MemberwiseClone();
            w.piece = (double[])piece.Clone();
            return w;
        }
    }

    /// <summary>Một nước quái có thể đi, với điểm và xác suất.</summary>
    public sealed class MobOption
    {
        public Move Move;
        public double Score;
        public double P;
        public int[] FirstWave = new int[7];
        public int Cascade;
        public bool ExtraTurn;
    }

    public static class MobAi
    {
        /// <summary>Các nước hợp lệ với xác suất quái chọn từng nước.</summary>
        public static List<MobOption> Options(Board b, MobAiWeights w)
        {
            var list = new List<MobOption>();
            List<Move> moves = Rules.LegalMoves(b);
            double max = double.NegativeInfinity;
            for (int m = 0; m < moves.Count; m++)
            {
                Board t = b.Clone();
                t.Swap(moves[m]);
                bool[] first = Rules.FindRuns(t, out _);
                var o = new MobOption { Move = moves[m] };
                int firstCount = 0;
                for (int i = 0; i < first.Length; i++)
                {
                    if (!first[i]) continue;
                    int k = Piece.KindIndex(t[i]);
                    if (k >= 0) o.FirstWave[k]++;
                    firstCount++;
                }
                Outcome outcome = Rules.Settle(t, null);
                o.Cascade = outcome.Total - firstCount;
                o.ExtraTurn = outcome.ExtraTurn;
                double x = m == 0 ? w.firstFound : 0;
                for (int k = 0; k < 7; k++) x += w.piece[k] * o.FirstWave[k];
                x += w.cascade * o.Cascade + (o.ExtraTurn ? w.extraTurn : 0);
                o.Score = x;
                if (x > max) max = x;
                list.Add(o);
            }
            double sum = 0;
            foreach (MobOption o in list) { o.P = Math.Exp(o.Score - max); sum += o.P; }
            foreach (MobOption o in list) o.P /= sum;
            return list;
        }

        /// <summary>Bốc thăm một nước theo xác suất. Null khi không còn nước.</summary>
        public static Move? Choose(Board b, MobAiWeights w, Random rng)
        {
            List<MobOption> options = Options(b, w);
            if (options.Count == 0) return null;
            double x = rng.NextDouble(), acc = 0;
            foreach (MobOption o in options)
            {
                acc += o.P;
                if (x < acc) return o.Move;
            }
            return options[options.Count - 1].Move;
        }

        /// <summary>Có dùng kỹ năng lượt này không: đủ nội lực thì bốc thăm theo CastChance.</summary>
        public static bool WantsSkill(int mana, int cost, MobAiWeights w, Random rng) =>
            mana >= cost && rng.NextDouble() < w.castChance;
    }
}
