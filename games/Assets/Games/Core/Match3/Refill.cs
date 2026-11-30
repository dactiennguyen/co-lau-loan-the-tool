using System;
using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.Match3
{
    public sealed class ListRefill : IRefill
    {
        readonly IReadOnlyList<short> _list;
        int _at;

        public ListRefill(IReadOnlyList<short> list) { _list = list; }

        public int Used => _at;

        public short Next() => _at < _list.Count ? _list[_at++] : Piece.Empty;
    }

    public sealed class RandomRefill : IRefill
    {
        readonly Random _rng;
        readonly double[] _cumulative;
        readonly double _fireShare;

        public RandomRefill(Random rng, double[] weights = null, double fireShareOfSwords = Match3Spec.FireShareOfSwords)
        {
            _rng = rng ?? new Random();
            weights ??= (double[])Match3Spec.EvenWeights.Clone();
            if (weights.Length != Piece.Kinds.Length) throw new ArgumentException("Cần 7 tỉ lệ");
            _cumulative = new double[weights.Length];
            double sum = 0;
            for (int i = 0; i < weights.Length; i++) { sum += Math.Max(0, weights[i]); _cumulative[i] = sum; }
            for (int i = 0; i < weights.Length; i++) _cumulative[i] /= sum;
            _fireShare = fireShareOfSwords;
        }

        public short Next()
        {
            double x = _rng.NextDouble();
            int i = 0;
            while (i < _cumulative.Length - 1 && x >= _cumulative[i]) i++;
            short v = Piece.Kinds[i];
            if (v == Piece.Sword && _rng.NextDouble() < _fireShare) v = Piece.FireSword;
            return v;
        }
    }

    public static class BoardHash
    {
        static readonly uint[] Table = Build();

        static uint[] Build()
        {
            uint[] t = new uint[256];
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
