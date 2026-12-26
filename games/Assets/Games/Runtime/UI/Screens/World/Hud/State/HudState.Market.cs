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
            /// <summary>Giá cả chồng (bằng <see cref="Currency"/>). long: giá trần của server (admin <c>price_max</c>) có thể quá int.</summary>
            public long Price;
            /// <summary>Tiền của giá: <see cref="Games.Core.Market.MarketCurrency.Xu"/> hay <see cref="Games.Core.Market.MarketCurrency.Kim"/>
            /// (Chợ trời bán bằng Kim, khác game gốc, chủ game chọn 13/12).</summary>
            public int Currency;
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
            /// <summary>Lỗ, sao, đá của món (đuôi đá trong bản ghi <c>MarketPage</c>, giao thức 21).</summary>
            public int Holes, Stars;
            public List<GemSocket> Gems = new List<GemSocket>();
        }

        public List<MarketCategory> Categories = new List<MarketCategory>();
        public int CategoryIndex, Page = 1, Pages = 1;
        public List<MarketItem> Items = new List<MarketItem>();
        public List<MarketItem> Selling = new List<MarketItem>();
        public long ListFee = -1;
        public int ListHours;
        /// <summary>Khoảng giá Xu, phí chợ Xu (%) của server (MarketInfo); MaxPrice 0 = chưa biết (không chặn trên máy).</summary>
        public long MinPrice, MaxPrice;
        public int FeePercent;
        /// <summary>Bán bằng Kim (giao thức 17): tắt thì ẩn ô chọn Xu/Kim ở Đăng bán; tin Kim đang có vẫn mua được.</summary>
        public bool KimEnabled;
        public long KimMinPrice, KimMaxPrice;
        public int KimFeePercent;
        /// <summary>Tiền đang chọn ở Đăng bán (mặc định Xu): giữ khi cửa sổ vẽ lại.</summary>
        public int SellCurrency;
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
        /// <summary>Lọc theo tiền của tab Mua: <see cref="Games.Core.Market.MarketCurrency.Any"/> (không lọc), Xu hay Kim.</summary>
        public int CurrencyFilter = Games.Core.Market.MarketCurrency.Any;
        /// <summary>Tab Mua đang lọc theo tên hay theo tiền (danh sách rỗng thì báo "không khớp").</summary>
        public bool Filtered => Query.Trim().Length > 0 || Games.Core.Market.MarketCurrency.Valid(CurrencyFilter);
        /// <summary>Offline: toàn bộ món giả của tab Mua trước khi lọc, xếp (null khi chưa tìm lần nào hay ở chế độ Online).</summary>
        public List<MarketItem> OfflineAll;
        /// <summary>Offline: số trang của danh sách giả lúc chưa lọc (để bỏ lọc thì trả lại).</summary>
        public int OfflinePages;
    }
}
