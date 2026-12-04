using System;
using System.Collections.Generic;
using Games.Core.Match3;
using Games.Core.Specs;

namespace Games.Core.Ai
{
    [Serializable]
    public sealed class MobAiWeights
    {
        public string name = "";
        public double[] piece = new double[Match3Spec.KindCount];
        public double cascade;
        public double extraTurn;
        public double firstFound;
        public double castChance = Match3Spec.Mob.CastChance;

        public MobAiWeights Clone()
        {
            var w = (MobAiWeights)MemberwiseClone();
            w.piece = (double[])piece.Clone();
            return w;
        }
    }

    public sealed class MobOption
    {
        public Move Move;
        public double Score;
        /// <summary>Chance the mob picks this move (softmax of <see cref="Score"/>).</summary>
        public double Probability;
        public int[] FirstWave = new int[Match3Spec.KindCount];
        public int Cascade;
        public bool ExtraTurn;
        /// <summary>Mọi viên nước này ăn trên các ô đã biết (cả các đợt rơi), cho AutoAi định giá.</summary>
        public Outcome Outcome;
    }

    public static class MobAi
    {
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
                o.Outcome = outcome;
                double x = m == 0 ? w.firstFound : 0;
                for (int k = 0; k < Match3Spec.KindCount; k++) x += w.piece[k] * o.FirstWave[k];
                x += w.cascade * o.Cascade + (o.ExtraTurn ? w.extraTurn : 0);
                o.Score = x;
                if (x > max) max = x;
                list.Add(o);
            }
            double sum = 0;
            foreach (MobOption o in list) { o.Probability = Math.Exp(o.Score - max); sum += o.Probability; }
            foreach (MobOption o in list) o.Probability /= sum;
            return list;
        }

        public static Move? Choose(Board b, MobAiWeights w, Random rng)
        {
            List<MobOption> options = Options(b, w);
            if (options.Count == 0) return null;
            double x = rng.NextDouble(), acc = 0;
            foreach (MobOption o in options)
            {
                acc += o.Probability;
                if (x < acc) return o.Move;
            }
            return options[options.Count - 1].Move;
        }

        public static bool WantsSkill(int mana, int cost, MobAiWeights w, Random rng) =>
            mana >= cost && rng.NextDouble() < w.castChance;
    }
}
