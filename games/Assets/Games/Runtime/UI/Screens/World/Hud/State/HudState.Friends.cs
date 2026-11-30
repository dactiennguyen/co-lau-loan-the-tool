using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class Friend
        {
            public int Id, Level;
            public string Name = "";
            public bool Online;
        }

        public List<Friend> Friends = new List<Friend>();
    }
}
