using System.Collections.Generic;
using Games.Core.Players;

namespace Games
{
    public sealed class RosterFeed : IPlayerFeed
    {
        readonly IPlayerFeed _inner;

        public readonly PlayerRoster Roster = new PlayerRoster();

        public RosterFeed(IPlayerFeed inner) => _inner = inner;

        public void Poll(long nowMs, List<MapPlayer> entered, List<PlayerMove> moved, List<int> left)
        {
            int e = entered.Count, l = left.Count;
            _inner.Poll(nowMs, entered, moved, left);
            Roster.Apply(entered.GetRange(e, entered.Count - e), left.GetRange(l, left.Count - l));
        }
    }
}
