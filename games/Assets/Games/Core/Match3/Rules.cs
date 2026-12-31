using System;
using System.Collections.Generic;

namespace Games.Core.Match3
{
    public readonly struct Fall
    {
        public readonly int From, To;
        public Fall(int from, int to) { From = from; To = to; }
    }

    public readonly struct Spawn
    {
        public readonly int Cell;
        public readonly short Value;
        public Spawn(int cell, short value) { Cell = cell; Value = value; }
    }

    public sealed class Wave
    {
        public readonly List<int> Cleared = new List<int>();
        public readonly List<int> Blasted = new List<int>();
        public readonly List<Fall> Falls = new List<Fall>();
        public readonly List<Spawn> Spawns = new List<Spawn>();
        public int LongestRun;
    }

    public sealed class Outcome
    {
        public readonly int[] Cleared = new int[Piece.Kinds.Count];
        public readonly int[] InRuns = new int[Piece.Kinds.Count];
        public readonly int[] BySkill = new int[Piece.Kinds.Count];
        public readonly List<(short kind, int length)> Runs = new List<(short, int)>();
        public readonly List<Wave> Waves = new List<Wave>();
        // docs/app/events/07-auto-battle.md#thêm-lượt
        public int ExtraTurns;
        /// <summary>Viên phá theo hàng (từ trên xuống, mỗi hàng đủ <see cref="Piece.Kinds"/>) và theo cột: ô lúc viên bị phá.</summary>
        public readonly int[] Rows = new int[Match3Spec.BoardSize * Piece.Kinds.Count];
        public readonly int[] Cols = new int[Match3Spec.BoardSize];
        /// <summary>Các ô có viên bị phá ở bất kỳ đợt nào, bit thấp là ô đầu; chỉ có ở bàn đủ cỡ, như <see cref="Cols"/>.</summary>
        public ulong Cells;
        public bool ExtraTurn => ExtraTurns > 0;

        public int Count(short kind) => Of(Cleared, kind);

        public int RunCount(short kind) => Of(InRuns, kind);

        public int SkillCount(short kind) => Of(BySkill, kind);

        static int Of(int[] counts, short kind)
        {
            int i = Piece.KindIndex(kind);
            return i < 0 ? 0 : counts[i];
        }

        public int Total
        {
            get { int n = 0; foreach (int c in Cleared) n += c; return n; }
        }
    }

    public interface IRefill
    {
        short Next();
    }

    public static class Rules
    {
        public static bool[] FindRuns(Board b, out int longest) => FindRuns(b, out longest, null);

        public static bool[] FindRuns(Board b, out int longest, List<(short kind, int length)>? runs)
        {
            int n = b.Size;
            bool[] hit = new bool[n * n];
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
                    if (v >= 0 && len >= Match3Spec.MinRun)
                    {
                        for (int k = c; k < end; k++) hit[r * n + k] = true;
                        if (len > longest) longest = len;
                        runs?.Add((Piece.Kind(v), len));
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
                    if (v >= 0 && len >= Match3Spec.MinRun)
                    {
                        for (int k = r; k < end; k++) hit[k * n + c] = true;
                        if (len > longest) longest = len;
                        runs?.Add((Piece.Kind(v), len));
                    }
                    r = end;
                }
            }
            return hit;
        }

        // docs/app/events/07-auto-battle.md#thêm-lượt
        public static int BonusTurns(Board b)
        {
            int n = b.Size, turns = 0;
            int[,] len = new int[n * n, 2];
            bool[,] atEnd = new bool[n * n, 2];
            for (int dir = 0; dir < 2; dir++)
                for (int line = 0; line < n; line++)
                {
                    int i = 0;
                    while (i < n)
                    {
                        short v = dir == 0 ? b[line * n + i] : b[i * n + line];
                        int end = i + 1;
                        if (v >= 0)
                            while (end < n)
                            {
                                short w = dir == 0 ? b[line * n + end] : b[end * n + line];
                                if (w < 0 || Piece.Kind(w) != Piece.Kind(v)) break;
                                end++;
                            }
                        int run = end - i;
                        if (v >= 0 && run >= Match3Spec.MinRun)
                        {
                            if (run >= Match3Spec.ExtraTurnRun) turns++;
                            for (int k = i; k < end; k++)
                            {
                                int cell = dir == 0 ? line * n + k : k * n + line;
                                len[cell, dir] = run;
                                atEnd[cell, dir] = k == i || k == end - 1;
                            }
                        }
                        i = end;
                    }
                }
            for (int cell = 0; cell < n * n; cell++)
                if (len[cell, 0] == Match3Spec.MinRun && len[cell, 1] == Match3Spec.MinRun && (atEnd[cell, 0] || atEnd[cell, 1])) turns++;
            return turns;
        }

        public static bool HasRun(Board b)
        {
            FindRuns(b, out int longest);
            return longest >= Match3Spec.MinRun;
        }

        public static List<int> Blast(Board b, bool[] hit)
        {
            int n = b.Size;
            var added = new List<int>();
            var queue = new Queue<int>();
            bool[] done = new bool[n * n];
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

        public static Outcome Settle(Board b, IRefill? refill, IReadOnlyList<int>? removed = null)
        {
            int n = b.Size;
            var o = new Outcome();
            bool first = true;
            while (true)
            {
                bool[] hit = FindRuns(b, out int longest, o.Runs);
                bool[] inRun = (bool[])hit.Clone();
                bool[] bySkill = new bool[hit.Length];
                if (first && removed != null)
                    foreach (int i in removed)
                        if (i >= 0 && i < hit.Length && b[i] >= 0 && !hit[i]) hit[i] = bySkill[i] = true;
                first = false;

                bool any = false;
                foreach (bool h in hit) if (h) { any = true; break; }
                if (!any) break;

                var wave = new Wave { LongestRun = longest };
                o.ExtraTurns += BonusTurns(b);
                wave.Blasted.AddRange(Blast(b, hit));

                for (int i = 0; i < hit.Length; i++)
                {
                    if (!hit[i]) continue;
                    int k = Piece.KindIndex(b[i]);
                    if (k >= 0)
                    {
                        o.Cleared[k]++;
                        if (n == Match3Spec.BoardSize)
                        {
                            o.Rows[i / n * Piece.Kinds.Count + k]++;
                            o.Cols[i % n]++;
                            o.Cells |= 1UL << i;
                        }
                        if (inRun[i]) o.InRuns[k]++;
                        if (bySkill[i]) o.BySkill[k]++;
                    }
                    wave.Cleared.Add(i);
                    b[i] = Piece.Empty;
                }

                Gravity(b, wave.Falls);
                Fill(b, refill, wave.Spawns);
                o.Waves.Add(wave);
            }
            return o;
        }

        public static void Gravity(Board b, List<Fall>? falls = null)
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

        public static void Fill(Board b, IRefill? refill, List<Spawn>? spawns = null)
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

        public static Outcome Play(Board b, Move m, IRefill refill)
        {
            if (!IsLegal(b, m)) throw new InvalidOperationException($"Nước không hợp lệ {m}");
            b.Swap(m);
            return Settle(b, refill);
        }

        public static Board NewBoard(IRefill refill, int size = Match3Spec.BoardSize, int maxTries = Match3Spec.MaxTries)
        {
            for (int t = 0; t < maxTries; t++)
            {
                var b = new Board(size);
                for (int i = 0; i < b.Cells.Length; i++) b[i] = Piece.Kind(refill.Next());
                if (!HasRun(b) && LegalMoves(b).Count > 0) return b;
            }
            throw new InvalidOperationException("Không dựng được bàn hợp lệ");
        }

        public static void Reshuffle(Board b, Random rng, int maxTries = Match3Spec.MaxTries)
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
