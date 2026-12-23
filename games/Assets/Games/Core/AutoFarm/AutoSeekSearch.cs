using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Games.Core.Controls;
using Games.Core.Map;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
    /// <summary>
    /// Bộ tìm đường cũ của remake (macro phím, A* theo số tick), từ 05/12 chỉ còn cho <see cref="AutoSeek"/> của tự động; "Ấn để
    /// tìm đường" dùng <see cref="PathPlanner"/> như game gốc (docs/app/quest-pathfind.md#thuật-toán-tìm-đường).
    /// Tìm chuỗi phím (bit cần ảo của <see cref="KeyFeed"/>, mỗi phần tử một tick 40 ms) đưa nhân vật tới chỗ nghỉ thoả
    /// <c>goal</c>: thử các thao tác trên bản sao <see cref="PlatformBody"/> cùng bản sao <see cref="KeyFeed"/>, nên khi bấm thật
    /// qua đúng đường phím của người chơi thì ra đúng chỗ đã thử. Thuật toán chọn đường của game gốc (com.mh.b.sql/sqy) chưa đọc.
    /// </summary>
    public static class AutoSeekPlanner
    {
        public const int Up = StickSpec.Up, Down = StickSpec.Down, Left = StickSpec.Left, Right = StickSpec.Right;

        /// <summary>Tìm trọn trong một lần gọi (test, đo). Trong game dùng <see cref="AutoSeekSearch"/> chia qua nhiều tick.
        /// null khi không tìm được trong <paramref name="maxNodes"/> chỗ nghỉ; <paramref name="failure"/> nói vì sao.</summary>
        public static List<int>? Plan(PlatformBody start, KeyFeed feed, Func<PlatformBody, bool> goal, float targetX, out string failure,
            int maxNodes = AutoSeekSearchSpec.MaxNodes)
        {
            var search = new AutoSeekSearch(start, feed, goal, targetX, maxNodes);
            while (search.Step(double.PositiveInfinity) == AutoSeekSearch.State.Running) { }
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
    public sealed class AutoSeekSearch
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
            /// <summary>Số tick 0 cuối <see cref="Tail"/> chỉ để chờ nhân vật đứng lại (không thuộc thao tác).</summary>
            public readonly int Settle;

            public Path(Path? parent, int[] tail, int settle)
            {
                Parent = parent;
                Tail = tail;
                Settle = settle;
                Count = (parent?.Count ?? 0) + tail.Length;
            }

            /// <summary>Cả chuỗi phím; <paramref name="dropSettle"/> thì bỏ các tick chờ đứng giữa hai thao tác (giữ của thao tác
            /// cuối).</summary>
            public List<int> ToList(bool dropSettle = false)
            {
                var parts = new List<Path>();
                for (Path? p = this; p != null; p = p.Parent) parts.Add(p);
                var all = new List<int>(Count);
                for (int i = parts.Count - 1; i >= 0; i--)
                {
                    Path p = parts[i];
                    int n = dropSettle && i > 0 ? p.Tail.Length - p.Settle : p.Tail.Length;
                    for (int k = 0; k < n; k++) all.Add(p.Tail[k]);
                }
                return all;
            }
        }

        readonly Func<PlatformBody, bool> _goal;
        readonly float _targetX;
        readonly int _maxNodes;
        readonly Dictionary<(int, int, bool), int> _seen = new Dictionary<(int, int, bool), int>();
        readonly MinHeap<Node> _queue = new MinHeap<Node>();
        readonly List<int> _scratch = new List<int>(AutoSeekSearchSpec.SettleTicks + 64);
        readonly Node _start;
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

        public AutoSeekSearch(PlatformBody start, KeyFeed feed, Func<PlatformBody, bool> goal, float targetX, int maxNodes = AutoSeekSearchSpec.MaxNodes)
        {
            _goal = goal;
            _targetX = targetX;
            _maxNodes = maxNodes;
            StartX = start.X;
            StartY = start.Y;
            StartState = start.State;
            _start = Make(start, feed, null);
            _queue.Enqueue(Make(start, feed, null), 0);
        }

        /// <summary>Bản sao nhân vật cùng bản sao phím nối vào nó (thử trước một chuỗi phím mà không đụng bản thật).</summary>
        public static (PlatformBody body, KeyFeed feed) Copy(PlatformBody b, KeyFeed feed)
        {
            Node n = Make(b, feed, null);
            return (n.Body, n.Feed);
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
                int[][] macros = AutoSeekPlanner.Macros(_current!.Body);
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
                    Result = node.Masks == null ? new List<int>() : Smooth(node.Masks);
                    Status = State.Found;
                    return false;
                }
                var key = ((int)(b.X / AutoSeekSearchSpec.CellSize), (int)(b.Y / AutoSeekSearchSpec.CellSize), b.OnLadder);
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
            for (int i = 0; i < AutoSeekSearchSpec.SettleTicks && !Rest(n.Body, still); i++)
            {
                float x = n.Body.X, y = n.Body.Y;
                Tick(n, 0);
                still = n.Body.X == x && n.Body.Y == y ? still + 1 : 0;
            }
            if (!Rest(n.Body, still)) return;
            n.Masks = new Path(from.Masks, _scratch.ToArray(), _scratch.Count - macro.Length);
            int h = (int)(Math.Abs(n.Body.X - _targetX) / AutoSeekSearchSpec.HeuristicDiv);
            _queue.Enqueue(n, n.Masks.Count + h);
        }

        /// <summary>Đường không đứng lại giữa các thao tác (chạy liền một mạch) nếu thử trên bản sao vẫn tới đích; không thì đường
        /// đã tìm (mỗi thao tác chờ đứng hẳn).</summary>
        List<int> Smooth(Path path)
        {
            List<int> raw = path.ToList();
            List<int> joined = path.ToList(dropSettle: true);
            if (joined.Count == raw.Count) return raw;
            Node n = Make(_start.Body, _start.Feed, null);
            foreach (int mask in joined) Tick(n, mask);
            int still = 0;
            for (int i = 0; i < AutoSeekSearchSpec.SettleTicks && !Rest(n.Body, still); i++)
            {
                float x = n.Body.X, y = n.Body.Y;
                Tick(n, 0);
                still = n.Body.X == x && n.Body.Y == y ? still + 1 : 0;
            }
            return Rest(n.Body, still) && !n.Body.OnLadder && _goal(n.Body) ? joined : raw;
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

    /// <summary>Thông số của bộ tìm đường cũ (remake, không phải của game gốc), giữ nguyên cho <see cref="AutoSeek"/>.</summary>
    public static class AutoSeekSearchSpec
    {
        public const int MaxNodes = 6000;
        public const int SettleTicks = 120;
        public const int CellSize = 10;
        public const int HeuristicDiv = 13;

        /// <summary>Đuổi thẳng (<see cref="AutoSeek"/>): thử thêm chừng này tick ngoài quãng đường chia tốc chạy (quái tự đi, lúc
        /// đổi hướng).</summary>
        public const int ChaseSlackTicks = 12;

        // Tìm chia qua nhiều tick (AutoSeekSearch.Step): mỗi tick logic chạy tối đa ngần này mili giây rồi để nhân vật đứng chờ.
        public const double SearchBudgetMs = 4;
    }
}
