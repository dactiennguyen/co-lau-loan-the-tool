using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Games.Core.Controls;

namespace Games.Core.Map
{
    // docs/app/quest-pathfind.md#bộ-tìm-đường-của-remake
    /// <summary>
    /// Tìm chuỗi phím (bit cần ảo của <see cref="KeyFeed"/>, mỗi phần tử một tick 40 ms) đưa nhân vật tới chỗ nghỉ thoả
    /// <c>goal</c>: thử các thao tác trên bản sao <see cref="PlatformBody"/> cùng bản sao <see cref="KeyFeed"/>, nên khi bấm thật
    /// qua đúng đường phím của người chơi thì ra đúng chỗ đã thử. Thuật toán chọn đường của game gốc (com.mh.b.sql/sqy) chưa đọc.
    /// </summary>
    public static class PathPlanner
    {
        public const int Up = StickSpec.Up, Down = StickSpec.Down, Left = StickSpec.Left, Right = StickSpec.Right;

        /// <summary>Tìm trọn trong một lần gọi (test, đo). Trong game dùng <see cref="PathSearch"/> chia qua nhiều tick.
        /// null khi không tìm được trong <paramref name="maxNodes"/> chỗ nghỉ; <paramref name="failure"/> nói vì sao.</summary>
        public static List<int>? Plan(PlatformBody start, KeyFeed feed, Func<PlatformBody, bool> goal, float targetX, out string failure,
            int maxNodes = PathPlannerSpec.MaxNodes)
        {
            var search = new PathSearch(start, feed, goal, targetX, maxNodes);
            while (search.Step(double.PositiveInfinity) == PathSearch.State.Running) { }
            failure = search.Failure;
            return search.Result;
        }

        // Từ một chỗ nghỉ: chạy ngắn/vừa/dài, nhảy chéo, nhảy thẳng rồi lượn, nhảy tại chỗ, giữ lên (thang), giữ xuống (thang,
        // xuống bục).
        internal static int[][] Macros(PlatformBody b) => b.OnLadder ? LadderMacros : GroundMacros;

        static readonly int[][] GroundMacros = Build(false), LadderMacros = Build(true);

        static int[][] Build(bool ladder)
        {
            var list = new List<int[]>();
            foreach (int d in new[] { Left, Right })
            {
                foreach (int n in new[] { 3, 8, 24 }) list.Add(Repeat(d, n));
                list.Add(Join(new[] { d | Up }, Repeat(d, 40)));
                list.Add(Join(new[] { Up }, Repeat(0, 6), Repeat(d, 34)));
            }
            list.Add(new[] { Up });
            list.Add(Repeat(Up, ladder ? 40 : 1));
            list.Add(Repeat(Down, ladder ? 40 : 2));
            return list.ToArray();
        }

        static int[] Repeat(int mask, int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = mask;
            return a;
        }

        static int[] Join(params int[][] parts)
        {
            var all = new List<int>();
            foreach (int[] p in parts) all.AddRange(p);
            return all.ToArray();
        }
    }

    /// <summary>
    /// Một lần tìm đường giữ trạng thái giữa các tick: mỗi <see cref="Step"/> chỉ chạy tới ngân sách thời gian rồi trả lại, để
    /// không đứng hình (docs/app/quest-pathfind.md#bộ-tìm-đường-của-remake). Thử các thao tác trên bản sao
    /// <see cref="PlatformBody"/> cùng bản sao <see cref="KeyFeed"/>, nên khi bấm thật qua đúng đường phím của người chơi thì ra
    /// đúng chỗ đã thử. Thuật toán chọn đường của game gốc (com.mh.b.sql/sqy) chưa đọc.
    /// </summary>
    public sealed class PathSearch
    {
        public enum State { Running, Found, Failed }

        sealed class Node
        {
            public PlatformBody Body = null!;
            public KeyFeed Feed = null!;
            public Path? Masks;
        }

        /// <summary>Chuỗi phím dạng danh sách liên kết ngược: mỗi chỗ nghỉ chỉ giữ phần thêm, không chép cả chuỗi.</summary>
        sealed class Path
        {
            public readonly Path? Parent;
            public readonly int[] Tail;
            public readonly int Count;

            public Path(Path? parent, int[] tail)
            {
                Parent = parent;
                Tail = tail;
                Count = (parent?.Count ?? 0) + tail.Length;
            }

            public List<int> ToList()
            {
                var all = new int[Count];
                int end = Count;
                for (Path? p = this; p != null; p = p.Parent)
                {
                    end -= p.Tail.Length;
                    Array.Copy(p.Tail, 0, all, end, p.Tail.Length);
                }
                return new List<int>(all);
            }
        }

        readonly Func<PlatformBody, bool> _goal;
        readonly float _targetX;
        readonly int _maxNodes;
        readonly Dictionary<(int, int, bool), int> _seen = new Dictionary<(int, int, bool), int>();
        readonly MinHeap<Node> _queue = new MinHeap<Node>();
        readonly List<int> _scratch = new List<int>(PathPlannerSpec.SettleTicks + 64);
        Node? _current;
        int _macro;

        public State Status { get; private set; } = State.Running;
        public List<int>? Result { get; private set; }
        public string Failure { get; private set; } = "";
        public int Expanded { get; private set; }
        /// <summary>Số lần <see cref="PlatformBody.Step()"/> trên bản sao (để đo).</summary>
        public long Simulated { get; private set; }

        /// <summary>Vị trí lúc bắt đầu tìm: nhân vật đã dời khỏi đây thì kết quả không còn đúng.</summary>
        public readonly float StartX, StartY;
        public readonly MoveState StartState;

        public PathSearch(PlatformBody start, KeyFeed feed, Func<PlatformBody, bool> goal, float targetX, int maxNodes = PathPlannerSpec.MaxNodes)
        {
            _goal = goal;
            _targetX = targetX;
            _maxNodes = maxNodes;
            StartX = start.X;
            StartY = start.Y;
            StartState = start.State;
            _queue.Enqueue(Make(start, feed, null), 0);
        }

        public bool StartsAt(PlatformBody b) => b.X == StartX && b.Y == StartY && b.State == StartState;

        /// <summary>Chạy tới khi xong hay hết <paramref name="budgetMs"/> mili giây (kiểm sau mỗi thao tác thử).</summary>
        public State Step(double budgetMs)
        {
            if (Status != State.Running) return Status;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                if (_current == null && !Next()) return Status;
                int[][] macros = PathPlanner.Macros(_current!.Body);
                while (_macro < macros.Length)
                {
                    Expand(_current, macros[_macro++]);
                    if (clock.Elapsed.TotalMilliseconds >= budgetMs) return Status;
                }
                _current = null;
            }
        }

        /// <summary>Lấy chỗ nghỉ kế: tới đích thì xong; quá giới hạn hay hết chỗ thì hỏng.</summary>
        bool Next()
        {
            while (_queue.TryDequeue(out Node? node, out int cost))
            {
                PlatformBody b = node.Body;
                if (!b.OnLadder && _goal(b))
                {
                    Result = node.Masks?.ToList() ?? new List<int>();
                    Status = State.Found;
                    return false;
                }
                var key = ((int)(b.X / PathPlannerSpec.CellSize), (int)(b.Y / PathPlannerSpec.CellSize), b.OnLadder);
                if (_seen.TryGetValue(key, out int c) && c <= cost) continue;
                _seen[key] = cost;
                if (++Expanded > _maxNodes)
                {
                    Fail($"quá {_maxNodes} chỗ nghỉ");
                    return false;
                }
                _current = node;
                _macro = 0;
                return true;
            }
            Fail($"hết chỗ thử sau {Expanded} chỗ nghỉ");
            return false;
        }

        void Fail(string why)
        {
            Failure = why;
            Status = State.Failed;
            _current = null;
        }

        void Expand(Node from, int[] macro)
        {
            Node n = Make(from.Body, from.Feed, from.Masks);
            _scratch.Clear();
            foreach (int mask in macro) Tick(n, mask);
            int still = 0;
            for (int i = 0; i < PathPlannerSpec.SettleTicks && !Rest(n.Body, still); i++)
            {
                float x = n.Body.X, y = n.Body.Y;
                Tick(n, 0);
                still = n.Body.X == x && n.Body.Y == y ? still + 1 : 0;
            }
            if (!Rest(n.Body, still)) return;
            n.Masks = new Path(from.Masks, _scratch.ToArray());
            int h = (int)(Math.Abs(n.Body.X - _targetX) / PathPlannerSpec.HeuristicDiv);
            _queue.Enqueue(n, n.Masks.Count + h);
        }

        static Node Make(PlatformBody b, KeyFeed feed, Path? masks)
        {
            PlatformBody c = b.Clone();
            KeyFeed f = feed.Copy(code =>
            {
                c.KeyDown(code);
                return false;
            }, c.KeyUp);
            c.KeyTableCleared = f.Clear;
            return new Node { Body = c, Feed = f, Masks = masks };
        }

        void Tick(Node n, int mask)
        {
            n.Feed.Stick(mask);
            n.Body.Step();
            _scratch.Add(mask);
            Simulated++;
        }

        static bool Rest(PlatformBody b, int still) => b.State == MoveState.Stand || still >= 3;
    }

    /// <summary>Hàng đợi ưu tiên nhỏ nhất trước; Unity (.NET Standard 2.1) không có PriorityQueue.</summary>
    public sealed class MinHeap<T>
    {
        readonly List<(T item, int key)> _heap = new List<(T, int)>();

        public int Count => _heap.Count;

        public void Enqueue(T item, int key)
        {
            _heap.Add((item, key));
            for (int i = _heap.Count - 1; i > 0;)
            {
                int p = (i - 1) / 2;
                if (_heap[p].key <= _heap[i].key) break;
                (_heap[p], _heap[i]) = (_heap[i], _heap[p]);
                i = p;
            }
        }

        public bool TryDequeue([MaybeNullWhen(false)] out T item, out int key)
        {
            if (_heap.Count == 0)
            {
                item = default;
                key = 0;
                return false;
            }
            (item, key) = _heap[0];
            _heap[0] = _heap[_heap.Count - 1];
            _heap.RemoveAt(_heap.Count - 1);
            for (int i = 0; ;)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < _heap.Count && _heap[l].key < _heap[m].key) m = l;
                if (r < _heap.Count && _heap[r].key < _heap[m].key) m = r;
                if (m == i) break;
                (_heap[m], _heap[i]) = (_heap[i], _heap[m]);
                i = m;
            }
            return true;
        }
    }
}
