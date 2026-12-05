using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Map
{
    /// <summary>Một cạnh của đồ thị cổng: đứng ở bản đồ <see cref="From"/>, vào cổng <see cref="Portal"/> thì tới <see cref="To"/>.</summary>
    public readonly struct MapEdge : IEquatable<MapEdge>
    {
        public readonly int From;
        public readonly uint Portal;
        public readonly int To;

        public MapEdge(int from, uint portal, int to)
        {
            From = from;
            Portal = portal;
            To = to;
        }

        public bool Equals(MapEdge o) => From == o.From && Portal == o.Portal && To == o.To;
        public override bool Equals(object? o) => o is MapEdge e && Equals(e);
        public override int GetHashCode() => (From * 397 ^ (int)Portal) * 397 ^ To;
        public override string ToString() => $"M{From} --{Portal}--> M{To}";
    }

    // docs/app/quest-pathfind.md#qua-cổng-sang-bản-đồ-khác
    /// <summary>
    /// Đồ thị cổng cho tìm đường qua bản đồ (<c>com.mh.b.sqf</c>, gói MapGraph như <c>s2c/1274</c>): các cạnh theo thứ tự gói và
    /// cấp cần của từng bản đồ. Chưa có gói thì rỗng (<see cref="Empty"/>), tìm đường báo "Chức năng đang được cập nhật."
    /// </summary>
    public sealed class MapGraph
    {
        public static readonly MapGraph None = new MapGraph(Array.Empty<MapEdge>(), Array.Empty<(int, int)>());

        readonly MapEdge[] _edges;
        readonly (int map, int level)[] _levels;

        public MapGraph(IReadOnlyList<MapEdge> edges, IReadOnlyList<(int map, int level)> levels)
        {
            _edges = new MapEdge[edges.Count];
            for (int i = 0; i < edges.Count; i++) _edges[i] = edges[i];
            _levels = new (int, int)[levels.Count];
            for (int i = 0; i < levels.Count; i++) _levels[i] = levels[i];
        }

        public IReadOnlyList<MapEdge> Edges => _edges;
        public IReadOnlyList<(int map, int level)> Levels => _levels;

        /// <summary><c>sqf.b()</c> 0x1a7209c: chưa có cạnh nào.</summary>
        public bool Empty => _edges.Length == 0;

        /// <summary><c>sqf.d(map)</c> 0x1a732f8: cấp của dòng đầu có bản đồ đó, không có thì 0.</summary>
        public int Level(int map)
        {
            foreach ((int m, int level) in _levels)
                if (m == map) return level;
            return 0;
        }

        /// <summary><c>sqf.a(from, portal)</c> 0x1a73b64: bản đồ tới của cạnh đầu khớp, không có thì −1.</summary>
        public int To(int from, uint portal)
        {
            foreach (MapEdge e in _edges)
                if (e.From == from && e.Portal == portal) return e.To;
            return -1;
        }

        /// <summary><c>sqg.a</c> 0x1a75264, bố cục của gói MapGraph (S2C 30).</summary>
        public static MapGraph Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var edges = new MapEdge[n];
            for (int i = 0; i < n; i++)
            {
                int from = r.U16();
                uint portal = r.U32();
                edges[i] = new MapEdge(from, portal, r.U16());
            }
            int m = r.U16();
            var levels = new (int, int)[m];
            for (int i = 0; i < m; i++)
            {
                int map = r.U16();
                levels[i] = (map, r.U16());
            }
            r.End();
            return new MapGraph(edges, levels);
        }

        public byte[] Write()
        {
            var w = new PacketWriter().U16(_edges.Length);
            foreach (MapEdge e in _edges) w.U16(e.From).U32(e.Portal).U16(e.To);
            w.U16(_levels.Length);
            foreach ((int map, int level) in _levels) w.U16(map).U16(level);
            return w.ToArray();
        }
    }

    /// <summary>
    /// Chặng đường qua bản đồ (<c>com.mh.b.sqi</c>): cổng của cạnh đầu, bản đồ kế và bản đồ đích tới được.
    /// <see cref="OnMap"/> (<c>sqi.a</c> = (−1, −1, −1)) là đã đứng ở một bản đồ đích.
    /// </summary>
    public readonly struct MapLeg : IEquatable<MapLeg>
    {
        public static readonly MapLeg OnMap = new MapLeg(uint.MaxValue, -1, -1);

        public readonly uint Portal;
        public readonly int Next;
        public readonly int Target;

        public MapLeg(uint portal, int next, int target)
        {
            Portal = portal;
            Next = next;
            Target = target;
        }

        public bool IsOnMap => Next < 0;

        public bool Equals(MapLeg o) => Portal == o.Portal && Next == o.Next && Target == o.Target;
        public override bool Equals(object? o) => o is MapLeg l && Equals(l);
        public override int GetHashCode() => ((int)Portal * 397 ^ Next) * 397 ^ Target;
        public override string ToString() => IsOnMap ? "OnMap" : $"{Portal} -> M{Next} (M{Target})";
    }

    /// <summary>
    /// Kết quả <c>sqh.a</c> (<c>com.mh.b.sqj</c>): <see cref="Leg"/> null là không đi được; khi đó <see cref="LevelBlocked"/> cho biết
    /// bỏ luật cấp thì có đường ("Chưa đủ cấp để tới bản đồ này") hay không ("Không tìm được đường tới đích").
    /// </summary>
    public readonly struct MapRouteResult
    {
        public readonly MapLeg? Leg;
        public readonly bool LevelBlocked;

        public MapRouteResult(MapLeg? leg, bool levelBlocked)
        {
            Leg = leg;
            LevelBlocked = levelBlocked;
        }
    }

    // docs/app/quest-pathfind.md#qua-cổng-sang-bản-đồ-khác
    /// <summary>Tìm chặng qua bản đồ như <c>com.mh.b.sqh</c> (REA 05/12, captures/evidence-questpath-0512/map/REPORT.md).</summary>
    public static class MapRoute
    {
        /// <summary>
        /// <c>sqh.a(sqf, bản đồ đang đứng, sqpo.h, cấp)</c> 0x1a78060: đứng ở một bản đồ đích thì <see cref="MapLeg.OnMap"/>; không thì
        /// BFS có luật cấp; không ra thì BFS bỏ luật cấp chỉ để biết vì sao.
        /// </summary>
        public static MapRouteResult Find(MapGraph graph, int current, IReadOnlyList<int> targets, int level)
        {
            if (Contains(targets, current)) return new MapRouteResult(MapLeg.OnMap, false);
            MapLeg? leg = Bfs(graph, current, targets, level, true);
            if (leg != null) return new MapRouteResult(leg, false);
            return new MapRouteResult(null, Bfs(graph, current, targets, level, false) != null);
        }

        /// <summary>
        /// BFS <c>sqh.a(...Z)</c> 0x1a79194: nút đầu không xét; mỗi nút lấy ra duyệt mọi cạnh theo thứ tự gói; nút đã vào hàng thì bỏ;
        /// có luật cấp thì bỏ cạnh khi cấp của bản đồ tới &gt; cấp nhân vật (0x1a79f7c, bằng thì qua); xét đích lúc vừa thấy nút,
        /// đích đầu thấy được là xong. Ít chặng nhất, bằng nhau thì theo thứ tự gói.
        /// </summary>
        public static MapLeg? Bfs(MapGraph graph, int current, IReadOnlyList<int> targets, int level, bool levelCheck)
        {
            IReadOnlyList<MapEdge> edges = graph.Edges;
            var queue = new List<int>(edges.Count + 1) { current };
            // Chặng đầu (cổng, bản đồ kế) của đường tới từng nút đã vào hàng.
            var first = new Dictionary<int, (uint portal, int next)> { [current] = (uint.MaxValue, -1) };
            for (int head = 0; head < queue.Count; head++)
            {
                int node = queue[head];
                foreach (MapEdge e in edges)
                {
                    if (e.From != node || first.ContainsKey(e.To)) continue;
                    if (levelCheck && graph.Level(e.To) > level) continue;
                    (uint portal, int next) hop = node == current ? (e.Portal, e.To) : first[node];
                    if (Contains(targets, e.To)) return new MapLeg(hop.portal, hop.next, e.To);
                    first[e.To] = hop;
                    queue.Add(e.To);
                }
            }
            return null;
        }

        static bool Contains(IReadOnlyList<int> list, int v)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (list[i] == v) return true;
            return false;
        }
    }
}
