using System;
using System.Collections.Generic;

namespace Games.Core.Match3
{
    /// <summary>Một ô rơi từ <see cref="From"/> xuống <see cref="To"/> trong một đợt.</summary>
    public readonly struct Fall
    {
        public readonly int From, To;
        public Fall(int from, int to) { From = from; To = to; }
    }

    /// <summary>Viên mới rơi vào ô <see cref="Cell"/>.</summary>
    public readonly struct Spawn
    {
        public readonly int Cell;
        public readonly short Value;
        public Spawn(int cell, short value) { Cell = cell; Value = value; }
    }

    /// <summary>Một đợt: các ô bị xoá (cả ô bị nổ), các ô rơi, các viên mới. Dùng để vẽ hoạt hình.</summary>
    public sealed class Wave
    {
        public readonly List<int> Cleared = new List<int>();
        public readonly List<int> Blasted = new List<int>();
        public readonly List<Fall> Falls = new List<Fall>();
        public readonly List<Spawn> Spawns = new List<Spawn>();
        public int LongestRun;
    }

    /// <summary>Kết quả một nước: số viên mỗi loại đã ăn (theo <see cref="Piece.Kinds"/>), các đợt, thêm lượt.</summary>
    public sealed class Outcome
    {
        public readonly int[] Cleared = new int[Piece.Kinds.Length];
        public readonly List<Wave> Waves = new List<Wave>();
        public bool ExtraTurn;

        public int Count(short kind)
        {
            int i = Piece.KindIndex(kind);
            return i < 0 ? 0 : Cleared[i];
        }

        public int Total
        {
            get { int n = 0; foreach (int c in Cleared) n += c; return n; }
        }
    }

    /// <summary>Nguồn viên mới cho các ô trống.</summary>
    public interface IRefill
    {
        /// <summary>Viên tiếp theo, hoặc <see cref="Piece.Empty"/> khi hết.</summary>
        short Next();
    }

    /// <summary>
    /// Luật bàn cờ match-3:
    /// 1. đổi chỗ hai ô kề nhau, hợp lệ khi tạo được ít nhất một đoạn ≥ 3;
    /// 2. mọi đoạn ngang/dọc ≥ 3 cùng loại bị xoá trong cùng một đợt; viên đặc biệt bị xoá thì nổ thêm 3×3, nổ lan;
    /// 3. trong mỗi cột, viên còn lại rơi xuống đáy;
    /// 4. lấp ô trống từng cột trái → phải, trong cột từ ô trống dưới cùng lên;
    /// 5. còn đoạn mới thì lặp lại 2–4;
    /// 6. có đoạn ≥ 4 ở bất kỳ đợt nào thì được thêm lượt.
    /// </summary>
    public static class Rules
    {
        public const int MinRun = 3;
        public const int ExtraTurnRun = 4;

        /// <summary>Các ô thuộc một đoạn ≥ 3 và độ dài đoạn dài nhất. Ô trống/chưa biết không tạo đoạn.</summary>
        public static bool[] FindRuns(Board b, out int longest)
        {
            int n = b.Size;
            var hit = new bool[n * n];
            longest = 0;
            for (int r = 0; r < n; r++)
            {
                int c = 0;
                while (c < n)
                {
                    short v = b[r, c];
                    int end = c + 1;
                    if (v >= 0)
                        while (end < n && b[r, end] >= 0 && Piece.Kind(b[r, end]) == Piece.Kind(v)) end++;
                    int len = end - c;
                    if (v >= 0 && len >= MinRun)
                    {
                        for (int k = c; k < end; k++) hit[r * n + k] = true;
                        if (len > longest) longest = len;
                    }
                    c = end;
                }
            }
            for (int c = 0; c < n; c++)
            {
                int r = 0;
                while (r < n)
                {
                    short v = b[r, c];
                    int end = r + 1;
                    if (v >= 0)
                        while (end < n && b[end, c] >= 0 && Piece.Kind(b[end, c]) == Piece.Kind(v)) end++;
                    int len = end - r;
                    if (v >= 0 && len >= MinRun)
                    {
                        for (int k = r; k < end; k++) hit[k * n + c] = true;
                        if (len > longest) longest = len;
                    }
                    r = end;
                }
            }
            return hit;
        }

        public static bool HasRun(Board b)
        {
            FindRuns(b, out int longest);
            return longest >= MinRun;
        }

        /// <summary>Thêm vào <paramref name="hit"/> vùng 3×3 quanh mọi viên đặc biệt đang bị xoá, lan tới khi hết.</summary>
        public static List<int> Blast(Board b, bool[] hit)
        {
            int n = b.Size;
            var added = new List<int>();
            var queue = new Queue<int>();
            var done = new bool[n * n];
            for (int i = 0; i < hit.Length; i++)
                if (hit[i] && Piece.IsSpecial(b[i])) queue.Enqueue(i);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                if (done[i]) continue;
                done[i] = true;
                int r0 = i / n, c0 = i % n;
                for (int r = r0 - 1; r <= r0 + 1; r++)
                for (int c = c0 - 1; c <= c0 + 1; c++)
                {
                    if (r < 0 || c < 0 || r >= n || c >= n) continue;
                    int j = r * n + c;
                    if (hit[j] || b[j] < 0) continue;
                    hit[j] = true;
                    added.Add(j);
                    if (Piece.IsSpecial(b[j])) queue.Enqueue(j);
                }
            }
            return added;
        }

        /// <summary>
        /// Chạy hết chuỗi trên <paramref name="b"/> (đã đổi chỗ): xoá, rơi, lấp, lặp lại.
        /// <paramref name="removed"/> là các ô bị phá thẳng ở đợt đầu (kỹ năng), không cần đoạn.
        /// <paramref name="refill"/> null thì ô trống để trống (dùng để mô phỏng trên phần đã biết).
        /// </summary>
        public static Outcome Settle(Board b, IRefill refill, IReadOnlyList<int> removed = null)
        {
            int n = b.Size;
            var o = new Outcome();
            bool first = true;
            while (true)
            {
                bool[] hit = FindRuns(b, out int longest);
                if (first && removed != null)
                    foreach (int i in removed)
                        if (i >= 0 && i < hit.Length && b[i] >= 0) hit[i] = true;
                first = false;

                bool any = false;
                foreach (bool h in hit) if (h) { any = true; break; }
                if (!any) break;

                var wave = new Wave { LongestRun = longest };
                if (longest >= ExtraTurnRun) o.ExtraTurn = true;
                wave.Blasted.AddRange(Blast(b, hit));

                for (int i = 0; i < hit.Length; i++)
                {
                    if (!hit[i]) continue;
                    int k = Piece.KindIndex(b[i]);
                    if (k >= 0) o.Cleared[k]++;
                    wave.Cleared.Add(i);
                    b[i] = Piece.Empty;
                }

                Gravity(b, wave.Falls);
                Fill(b, refill, wave.Spawns);
                o.Waves.Add(wave);
            }
            return o;
        }

        /// <summary>Trong mỗi cột, viên còn lại rơi xuống đáy. Ô chưa biết (-2) cũng rơi như một viên.</summary>
        public static void Gravity(Board b, List<Fall> falls = null)
        {
            int n = b.Size;
            for (int c = 0; c < n; c++)
            {
                int write = n - 1;
                for (int r = n - 1; r >= 0; r--)
                {
                    short v = b[r, c];
                    if (v == Piece.Empty) continue;
                    if (write != r)
                    {
                        b[write, c] = v;
                        b[r, c] = Piece.Empty;
                        falls?.Add(new Fall(r * n + c, write * n + c));
                    }
                    write--;
                }
            }
        }

        /// <summary>Lấp ô trống: từng cột trái → phải, trong cột từ ô trống dưới cùng lên trên.</summary>
        public static void Fill(Board b, IRefill refill, List<Spawn> spawns = null)
        {
            if (refill == null) return;
            int n = b.Size;
            for (int c = 0; c < n; c++)
            for (int r = n - 1; r >= 0; r--)
            {
                if (b[r, c] != Piece.Empty) continue;
                short v = refill.Next();
                if (v == Piece.Empty) return;
                b[r, c] = v;
                spawns?.Add(new Spawn(r * n + c, v));
            }
        }

        /// <summary>
        /// Mọi nước hợp lệ. Thứ tự: hàng trên xuống, trong hàng trái sang, thử ô dưới trước ô bên phải.
        /// </summary>
        public static List<Move> LegalMoves(Board b)
        {
            int n = b.Size;
            var moves = new List<Move>();
            for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                TryAdd(b, moves, r, c, r + 1, c);
                TryAdd(b, moves, r, c, r, c + 1);
            }
            return moves;
        }

        static void TryAdd(Board b, List<Move> moves, int r1, int c1, int r2, int c2)
        {
            int n = b.Size;
            if (r2 >= n || c2 >= n) return;
            short a = b[r1, c1], d = b[r2, c2];
            if (a < 0 || d < 0 || Piece.Kind(a) == Piece.Kind(d)) return;
            var m = new Move(r1, c1, r2, c2);
            b.Swap(m);
            bool ok = HasRun(b);
            b.Swap(m);
            if (ok) moves.Add(m);
        }

        public static bool IsLegal(Board b, Move m)
        {
            if (!m.IsAdjacent) return false;
            foreach (Move x in LegalMoves(b)) if (x.Equals(m)) return true;
            return false;
        }

        /// <summary>Đổi chỗ rồi chạy hết chuỗi. Ném lỗi nếu nước không hợp lệ.</summary>
        public static Outcome Play(Board b, Move m, IRefill refill)
        {
            if (!IsLegal(b, m)) throw new InvalidOperationException($"Nước không hợp lệ {m}");
            b.Swap(m);
            return Settle(b, refill);
        }

        /// <summary>Bàn mới đầy, không có đoạn sẵn và còn ít nhất một nước.</summary>
        public static Board NewBoard(IRefill refill, int size = Board.DefaultSize, int maxTries = 1000)
        {
            for (int t = 0; t < maxTries; t++)
            {
                var b = new Board(size);
                for (int i = 0; i < b.Cells.Length; i++) b[i] = Piece.Kind(refill.Next());
                if (!HasRun(b) && LegalMoves(b).Count > 0) return b;
            }
            throw new InvalidOperationException("Không dựng được bàn hợp lệ");
        }

        /// <summary>Xếp lại các viên (khi hết nước) tới khi không có đoạn sẵn và còn nước.</summary>
        public static void Reshuffle(Board b, Random rng, int maxTries = 1000)
        {
            for (int t = 0; t < maxTries; t++)
            {
                for (int i = b.Cells.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    short x = b[i]; b[i] = b[j]; b[j] = x;
                }
                if (!HasRun(b) && LegalMoves(b).Count > 0) return;
            }
            throw new InvalidOperationException("Không xếp lại được bàn");
        }
    }
}
