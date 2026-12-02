using System.Collections.Generic;
using Games.Core.World;

namespace Games
{
    public interface IMapEventSource
    {
        MapData EnterGate(MapData from, MapPlace gate);
        void AfterFight(MapData map, int x, int y, List<GroundDropRecord> drops);
        bool Pick(MapData map, string uid);
        void Chat(MapData map, long nowMs, List<(int player, string text)> lines);
    }

    public static class MapEvents
    {
        public static IMapEventSource Source { get; set; }
    }
}
