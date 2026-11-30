using System;
using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.Match3
{
    public sealed class ListRefill : IRefill
    {
        readonly IReadOnlyList<short> list;
        int at;

        public ListRefill(IReadOnlyList<short> list) { this.list = list; }

        public int Used => at;

        public short Next() => at < list.Count ? list[at++] : Piece.Empty;
    }

    public sealed class RandomRefill : IRefill
    {
        readonly Random rng;
        readonly double[] cumulative;
        readonly double fireShare;

        public RandomRefill(Random rng, double[] weights = null, double fireShareOfSwords = Match3Spec.FireShareOfSwords)
        {
            this.rng = rng ?? new Random();
            weights ??= (double[])Match3Spec.EvenWeights.Clone();
            if (weights.Length != Piece.Kinds.Length) throw new ArgumentException("Cần 7 tỉ lệ");
            cumulative = new double[weights.Length];
            double sum = 0;
            for (int i = 0; i < weights.Length; i++) { sum += Math.Max(0, weights[i]); cumulative[i] = sum; }
            for (int i = 0; i < weights.Length; i++) cumulative[i] /= sum;
            fireShare = fireShareOfSwords;
        }

        public short Next()
        {
            double x = rng.NextDouble();
            int i = 0;
            while (i < cumulative.Length - 1 && x >= cumulative[i]) i++;
            short v = Piece.Kinds[i];
            if (v == Piece.Sword && rng.NextDouble() < fireShare) v = Piece.FireSword;
            return v;
        }
    }

    public static class BoardHash
    {
        static readonly uint[] Table = Build();

        static uint[] Build()
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? Match3Spec.CrcPolynomial ^ (c >> 1) : c >> 1;
                t[i] = c;
            }
            return t;
        }

        public static uint Crc32(Board b)
        {
            uint crc = Match3Spec.CrcSeed;
            foreach (short v in b.Cells) crc = Table[(crc ^ (byte)v) & 0xFF] ^ (crc >> 8);
            return crc ^ Match3Spec.CrcSeed;
        }
    }
}
