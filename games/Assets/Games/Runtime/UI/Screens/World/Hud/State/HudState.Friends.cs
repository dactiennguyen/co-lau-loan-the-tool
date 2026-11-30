using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class Friend
        {
            public int id, level;
            public string name = "";
            public bool online;
        }

        public List<Friend> friends = new List<Friend>();
    }
}
