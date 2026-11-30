using System.Collections.Generic;
using Games.Core.World;

namespace Games
{
    public interface IPlayerFeed
    {
        void Poll(long nowMs, List<MapPlayer> entered, List<PlayerMove> moved, List<int> left);
    }
}
