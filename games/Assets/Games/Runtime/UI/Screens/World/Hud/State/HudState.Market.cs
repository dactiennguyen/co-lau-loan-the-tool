using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class MarketCategory
        {
            public int Id, Count;
            public string Name = "";
        }

        public sealed class MarketItem
        {
            public int ItemId, Icon = -1, Price, Quantity = 1, Quality = ItemSpec.Quality.None, Plus;
            public string Name = "", Seller = "", Uuid = "";
            public string TimeLeft = "";
        }

        public List<MarketCategory> MarketCategories = new List<MarketCategory>();
        public int MarketCategoryIndex, MarketPage = 1, MarketPages = 1;
        public List<MarketItem> MarketItems = new List<MarketItem>();
        public List<MarketItem> MarketSelling = new List<MarketItem>();
        public long MarketListFee = -1;
        public int MarketListHours;
        public string MarketSellNote = "";
    }
}
