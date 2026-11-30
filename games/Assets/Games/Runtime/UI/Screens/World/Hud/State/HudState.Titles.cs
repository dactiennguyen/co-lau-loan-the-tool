using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class TitleEntry
        {
            public int itemId, group;
            public bool owned;
            public long expiresMs;
            public string source = "";
            public string name = "";
            public int icon = -1;
            public string desc = "";
            public int graphic = -1;
        }

        public int titleWorn = -1;
        public List<TitleEntry> titles = new List<TitleEntry>();
    }
}
