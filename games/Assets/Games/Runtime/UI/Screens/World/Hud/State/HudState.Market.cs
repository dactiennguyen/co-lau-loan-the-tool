using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;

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
            public int ItemId, Icon = -1, Price, Quantity = 1, Plus;
            public Quality Quality = Quality.None;
            public string Name = "", Seller = "", Uuid = "";
            public string TimeLeft = "";
            /// <summary>Mã tin của server (chế độ Online); 0 với món giả.</summary>
            public ulong Id;
            public int Element;
            /// <summary>Độ bền; -1 khi món không có độ bền.</summary>
            public int Durability = -1, MaxDurability;
            /// <summary>Chỉ số món (mã it0, tổng): Online lấy từ bản ghi của MarketPage.</summary>
            public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();
        }

        public List<MarketCategory> MarketCategories = new List<MarketCategory>();
        public int MarketCategoryIndex, MarketPage = 1, MarketPages = 1;
        public List<MarketItem> MarketItems = new List<MarketItem>();
        public List<MarketItem> MarketSelling = new List<MarketItem>();
        public long MarketListFee = -1;
        public int MarketListHours;
        public string MarketSellNote = "";
        /// <summary>Trang của tab Đang bán (Online: MarketPage mục 255).</summary>
        public int MarketSellingPage = 1, MarketSellingPages = 1;
        /// <summary>Tab đang mở của Chợ trời (0 Mua, 1 Bán, 2 Đang bán): giữ khi cửa sổ vẽ lại vì gói server.</summary>
        public int MarketTab;

        /// <summary>Từ khoá tìm của tab Mua ("" là không lọc). Game gốc không có (yêu cầu người dùng 03/12).</summary>
        public string MarketQuery = "";
        /// <summary>Chữ đang gõ trong ô tìm, chưa bấm "Tìm" (giữ khi cửa sổ vẽ lại). Chỉ nút Tìm và nút xếp chép sang <see cref="MarketQuery"/>.</summary>
        public string MarketDraft = "";
        /// <summary>Cách xếp của tab Mua: 0 Mới nhất, 1 Giá tăng, 2 Giá giảm (giá mỗi cái; như MarketMessages.Sort*).</summary>
        public int MarketSort;
        /// <summary>Offline: toàn bộ món giả của tab Mua trước khi lọc, xếp (null khi chưa tìm lần nào hay ở chế độ Online).</summary>
        public List<MarketItem> MarketOfflineAll;
        /// <summary>Offline: số trang của danh sách giả lúc chưa lọc (để bỏ lọc thì trả lại).</summary>
        public int MarketOfflinePages;
    }
}
