using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public WorldMapState WorldMap { get; } = new WorldMapState();
    }

    public sealed class WorldMapState
    {
        public sealed class WorldRegion
        {
            public int Level;
            public bool Locked;
        }

        public List<WorldRegion> Regions = new List<WorldRegion>();
        public int CurrentRegion = -1;
    }
}
