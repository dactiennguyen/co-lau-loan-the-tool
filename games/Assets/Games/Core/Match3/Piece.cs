namespace Games.Core.Match3
{
    /// <summary>
    /// Mã viên trên bàn. Viên thường 0..5, vàng 0x46. Viên đặc biệt 10..69 có loại = mã % 10
    /// (10 là kiếm lửa), ăn chung với viên thường cùng loại và khi bị ăn thì nổ thêm 3×3.
    /// Ô trống là -1, ô chưa biết là -2.
    /// </summary>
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

        /// <summary>Các loại viên thường, theo thứ tự dùng cho trọng số (vàng ở cuối).</summary>
        public static readonly short[] Kinds = { Sword, Heart, YinYang, Peach, Drop, Star, Gold };

        public static short Kind(short v) => v >= 10 && v < Gold ? (short)(v % 10) : v;

        public static bool IsSpecial(short v) => v >= 10 && v < Gold;

        public static bool IsPiece(short v) => v >= 0;

        /// <summary>Vị trí của loại trong <see cref="Kinds"/>, -1 nếu không phải viên.</summary>
        public static int KindIndex(short v)
        {
            short k = Kind(v);
            if (k == Gold) return 6;
            return k >= 0 && k <= 5 ? k : -1;
        }
    }
}
