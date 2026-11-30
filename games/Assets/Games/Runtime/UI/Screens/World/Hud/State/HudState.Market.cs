using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class MarketCategory
        {
            public int id, count;
            public string name = "";
        }

        public sealed class MarketItem
        {
            public int itemId, icon = -1, price, quantity = 1, quality;
            public string name = "", seller = "", uuid = "";
            public string timeLeft = "";
        }

        public List<MarketCategory> marketCategories = new List<MarketCategory>();
        public int marketCategory, marketPage = 1, marketPages = 1;
        public List<MarketItem> marketItems = new List<MarketItem>();
        public List<MarketItem> marketSelling = new List<MarketItem>();
    }
}
