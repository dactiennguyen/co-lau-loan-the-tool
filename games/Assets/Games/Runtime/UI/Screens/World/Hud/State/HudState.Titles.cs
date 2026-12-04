using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public TitleState Titles { get; } = new TitleState();
    }

    public sealed class TitleState
    {
        public sealed class TitleEntry
        {
            public int ItemId, Group;
            public bool Owned;
            public long ExpiresMs;
            public string Source = "";
            public string Name = "";
            public int Icon = -1;
            public string Desc = "";
            public int Graphic = -1;
        }

        public int Worn = -1;
        public List<TitleEntry> Entries = new List<TitleEntry>();
    }
}
