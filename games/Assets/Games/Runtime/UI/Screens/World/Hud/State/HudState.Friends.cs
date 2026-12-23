using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class Friend
        {
            /// <summary>Mã nhân vật (server: u64).</summary>
            public long Id;

            public int Level;
            public string Name = "";
            public bool Online;
        }

        public List<Friend> Friends = new List<Friend>();
    }
}
