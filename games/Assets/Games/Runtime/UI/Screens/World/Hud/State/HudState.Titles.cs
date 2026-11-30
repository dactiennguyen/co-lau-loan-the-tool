using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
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

        public int TitleWorn = -1;
        public List<TitleEntry> Titles = new List<TitleEntry>();
    }
}
