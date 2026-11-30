using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class TopUpPack
        {
            public string ProductId = "", Title = "", Price = "";
            public int Luong, Bonus, Sort;
            public bool Hot, Bought;
        }

        public bool TopUpOpen = true;
        public List<TopUpPack> TopUpPacks = new List<TopUpPack>();
        public int TopUpPending;
        public long TopUpDebt;
    }
}
