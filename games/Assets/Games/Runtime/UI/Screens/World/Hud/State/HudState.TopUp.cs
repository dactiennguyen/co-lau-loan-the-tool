using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class TopUpPack
        {
            public string productId = "", title = "", price = "";
            public int luong, bonus, sort;
            public bool hot, bought;
        }

        public bool topUpOpen = true;
        public List<TopUpPack> topUpPacks = new List<TopUpPack>();
        public int topUpPending;
        public long topUpDebt;
    }
}
