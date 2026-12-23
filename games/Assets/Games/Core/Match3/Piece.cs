using System.Collections.Generic;

namespace Games.Core.Match3
{
    public static class Piece
    {
        public const short Sword = 0;
        public const short Heart = 1;
        public const short YinYang = 2;
        public const short Peach = 3;
        public const short Drop = 4;
        public const short Star = 5;
        public const short Gold = 0x46;
        public const short FireSword = 10;
        public const short Empty = -1;
        public const short Unknown = -2;

        public static readonly IReadOnlyList<short> Kinds = new short[] { Sword, Heart, YinYang, Peach, Drop, Star, Gold };

        public static short Kind(short v) => v >= FireSword && v < Gold ? (short)(v % Match3Spec.SpecialStride) : v;

        public static bool IsSpecial(short v) => v >= FireSword && v < Gold;

        public static bool IsPiece(short v) => v >= 0;

        public static int KindIndex(short v)
        {
            short k = Kind(v);
            if (k == Gold) return Kinds.Count - 1;
            return k >= Sword && k <= Star ? k : -1;
        }
    }
}
