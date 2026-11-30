using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class WorldRegion
        {
            public int Level;
            public bool Locked;
        }

        public List<WorldRegion> WorldRegions = new List<WorldRegion>();
        public int CurrentRegion = -1;
    }
}
