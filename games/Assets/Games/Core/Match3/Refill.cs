using System;
using System.Collections.Generic;

namespace Games.Core.Match3
{
    /// <summary>Viên mới lấy lần lượt từ một danh sách (ví dụ danh sách server gửi). Hết thì trả ô trống.</summary>
    public sealed class ListRefill : IRefill
    {
        readonly IReadOnlyList<short> list;
        int at;

        public ListRefill(IReadOnlyList<short> list) { this.list = list; }

        public int Used => at;

        public short Next() => at < list.Count ? list[at++] : Piece.Empty;
    }

    /// <summary>
    /// Viên mới ngẫu nhiên theo tỉ lệ từng loại (mặc định đều 7 loại), một phần kiếm thành kiếm lửa.
    /// Tỉ lệ đo được ở game gốc: mỗi loại khoảng 14%, 1/10 số kiếm là kiếm lửa.
    /// </summary>
    public sealed class RandomRefill : IRefill
    {
        readonly Random rng;
        readonly double[] cumulative;
        readonly double fireShare;

        /// <param name="weights">Tỉ lệ theo <see cref="Piece.Kinds"/>; null là đều nhau.</param>
        /// <param name="fireShareOfSwords">Phần kiếm thành kiếm lửa (0..1).</param>
        public RandomRefill(Random rng, double[] weights = null, double fireShareOfSwords = 0.1)
        {
            this.rng = rng ?? new Random();
            weights ??= new double[] { 1, 1, 1, 1, 1, 1, 1 };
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

    /// <summary>CRC32 (IEEE) của các ô, mỗi ô một byte, theo hàng. Dùng để kiểm hai bên giữ cùng bàn.</summary>
    public static class BoardHash
    {
        static readonly uint[] Table = Build();

        static uint[] Build()
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                t[i] = c;
            }
            return t;
        }

        public static uint Crc32(Board b)
        {
            uint crc = 0xFFFFFFFFu;
            foreach (short v in b.Cells) crc = Table[(crc ^ (byte)v) & 0xFF] ^ (crc >> 8);
            return crc ^ 0xFFFFFFFFu;
        }
    }
}
