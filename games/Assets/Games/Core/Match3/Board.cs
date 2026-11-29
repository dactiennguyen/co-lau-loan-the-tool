using System;

namespace Games.Core.Match3
{
    /// <summary>Một nước đổi chỗ hai ô kề nhau, toạ độ (hàng, cột), hàng 0 ở trên.</summary>
    public readonly struct Move : IEquatable<Move>
    {
        public readonly int R1, C1, R2, C2;

        public Move(int r1, int c1, int r2, int c2)
        {
            R1 = r1; C1 = c1; R2 = r2; C2 = c2;
        }

        public int From(int size) => R1 * size + C1;
        public int To(int size) => R2 * size + C2;

        public bool IsAdjacent => Math.Abs(R1 - R2) + Math.Abs(C1 - C2) == 1;

        /// <summary>Cùng hai ô, không kể thứ tự.</summary>
        public bool Equals(Move o) =>
            (R1 == o.R1 && C1 == o.C1 && R2 == o.R2 && C2 == o.C2) ||
            (R1 == o.R2 && C1 == o.C2 && R2 == o.R1 && C2 == o.C1);

        public override bool Equals(object obj) => obj is Move m && Equals(m);

        public override int GetHashCode()
        {
            int a = R1 * 16 + C1, b = R2 * 16 + C2;
            return a < b ? a * 256 + b : b * 256 + a;
        }

        public override string ToString() => $"({R1},{C1})↔({R2},{C2})";
    }

    /// <summary>Bàn N×N lưu theo hàng: index = hàng × N + cột.</summary>
    public sealed class Board
    {
        public const int DefaultSize = 8;

        public readonly int Size;
        public readonly short[] Cells;

        public Board(int size = DefaultSize)
        {
            Size = size;
            Cells = new short[size * size];
        }

        public Board(short[] cells, int size = DefaultSize)
        {
            if (cells.Length != size * size) throw new ArgumentException($"Cần {size * size} ô, có {cells.Length}");
            Size = size;
            Cells = (short[])cells.Clone();
        }

        public short this[int r, int c]
        {
            get => Cells[r * Size + c];
            set => Cells[r * Size + c] = value;
        }

        public short this[int i]
        {
            get => Cells[i];
            set => Cells[i] = value;
        }

        public Board Clone() => new Board(Cells, Size);

        public void Swap(Move m)
        {
            int a = m.From(Size), b = m.To(Size);
            short t = Cells[a];
            Cells[a] = Cells[b];
            Cells[b] = t;
        }

        public bool IsFullyKnown()
        {
            foreach (short v in Cells) if (v < 0) return false;
            return true;
        }

        public override string ToString()
        {
            var sb = new System.Text.StringBuilder();
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    short v = this[r, c];
                    sb.Append(v < 0 ? " ." : v == Piece.Gold ? " G" : Piece.IsSpecial(v) ? " *" : " " + v);
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
