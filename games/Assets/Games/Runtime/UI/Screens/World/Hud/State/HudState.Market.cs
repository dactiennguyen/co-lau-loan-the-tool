using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public MarketState Market { get; } = new MarketState();
    }

    public sealed class MarketState
    {
        public sealed class MarketCategory
        {
            public int Id, Count;
            public string Name = "";
        }

        public sealed class MarketItem
        {
            public int ItemId, Icon = -1, Quantity = 1, Plus;
            /// <summary>Giá cả chồng (Xu). long: giá trần của server (admin <c>price_max</c>) có thể quá int.</summary>
            public long Price;
            public Quality Quality = Quality.None;
            public string Name = "", Seller = "", Uuid = "";
            public string TimeLeft = "";
            /// <summary>Mã tin của server (chế độ Online); 0 với món giả.</summary>
            public ulong Id;
            public int Element;
            /// <summary>Độ bền; -1 khi món không có độ bền.</summary>
            public int Durability = -1, MaxDurability;
            /// <summary>Chỉ số món (mã it0, tổng): Online lấy từ bản ghi của gói <c>MarketPage</c>.</summary>
            public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();
        }

        public List<MarketCategory> Categories = new List<MarketCategory>();
        public int CategoryIndex, Page = 1, Pages = 1;
        public List<MarketItem> Items = new List<MarketItem>();
        public List<MarketItem> Selling = new List<MarketItem>();
        public long ListFee = -1;
        public int ListHours;
        public string SellNote = "";
        /// <summary>Trang của tab Đang bán (Online: gói <c>MarketPage</c> mục 255).</summary>
        public int SellingPage = 1, SellingPages = 1;
        /// <summary>Tab đang mở của Chợ trời (0 Mua, 1 Bán, 2 Đang bán): giữ khi cửa sổ vẽ lại vì gói server.</summary>
        public int Tab;

        /// <summary>Từ khoá tìm của tab Mua ("" là không lọc). Game gốc không có (yêu cầu người dùng 03/12).</summary>
        public string Query = "";
        /// <summary>Chữ đang gõ trong ô tìm, chưa bấm "Tìm" (giữ khi cửa sổ vẽ lại). Chỉ nút Tìm và nút xếp chép sang <see cref="Query"/>.</summary>
        public string Draft = "";
        /// <summary>Cách xếp của tab Mua: 0 Mới nhất, 1 Giá tăng, 2 Giá giảm (giá mỗi cái; như MarketMessages.Sort*).</summary>
        public int Sort;
        /// <summary>Offline: toàn bộ món giả của tab Mua trước khi lọc, xếp (null khi chưa tìm lần nào hay ở chế độ Online).</summary>
        public List<MarketItem> OfflineAll;
        /// <summary>Offline: số trang của danh sách giả lúc chưa lọc (để bỏ lọc thì trả lại).</summary>
        public int OfflinePages;
    }
}
