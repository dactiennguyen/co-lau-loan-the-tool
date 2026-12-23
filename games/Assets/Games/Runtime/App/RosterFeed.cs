using System.Collections.Generic;
using Games.Core.Players;

namespace Games
{
    public sealed class RosterFeed : IPlayerFeed, IPlayerAway
    {
        readonly IPlayerFeed _inner;
        // Phần nguồn trong vừa thêm vào danh sách của người gọi; dùng lại mỗi lần Poll (gọi mỗi khung hình), không cấp phát mới.
        readonly List<MapPlayer> _entered = new List<MapPlayer>();
        readonly List<int> _left = new List<int>();

        public readonly PlayerRoster Roster = new PlayerRoster();

        public RosterFeed(IPlayerFeed inner) => _inner = inner;

        public bool Away(int id) => _inner is IPlayerAway away && away.Away(id);

        public void Poll(long nowMs, List<MapPlayer> entered, List<PlayerMove> moved, List<int> left)
        {
            int e = entered.Count, l = left.Count;
            _inner.Poll(nowMs, entered, moved, left);
            if (entered.Count == e && left.Count == l) return; // không ai vào, ra: danh sách không đổi
            _entered.Clear();
            for (int i = e; i < entered.Count; i++) _entered.Add(entered[i]);
            _left.Clear();
            for (int i = l; i < left.Count; i++) _left.Add(left[i]);
            Roster.Apply(_entered, _left);
        }
    }
}
