using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Mail;
using Games.Core.Text;

namespace Games.UI.Screens
{
    /// <summary>
    /// Việc của cửa sổ Hòm thư. Trả câu cần báo người chơi (toast), "" hay null khi không có gì. Online
    /// (<c>RemoteMailMarket</c>): gửi gói rồi trả "" (kết quả về bằng gói server, cửa sổ tự vẽ lại; lỗi bằng Notice). Offline
    /// (<see cref="OfflineMailMarket"/>): đổi ngay <see cref="HudState"/>.
    /// </summary>
    public interface IHudMail
    {
        /// <summary>Người chơi mở cửa sổ ở tab Danh sách thư (Online: xin MailList).</summary>
        void ListOpened(HudState s);
        /// <summary>Chọn một thư (Online: MailOpen, nội dung tới sau).</summary>
        string Open(HudState s, HudState.Mail m);
        string Claim(HudState s, HudState.Mail m);
        string ClaimAll(HudState s);
        /// <summary>Xoá một thư không còn quà (cửa sổ đã hỏi lại).</summary>
        string Delete(HudState s, HudState.Mail m);
        /// <summary>Xóa hết: chỉ thư không còn gì để nhận, không bao giờ xoá thư còn quà.</summary>
        string DeleteSpent(HudState s);
        /// <summary>Người chơi mở tab Thư đã gửi (Online: xin MailSentList).</summary>
        void SentOpened(HudState s);
        /// <summary>Gửi thư kèm món (ô túi, số lượng); cửa sổ đã kiểm tra trên máy và hỏi lại.</summary>
        string Send(HudState s, string to, string title, string body, IReadOnlyList<(int slot, int quantity)> items);
    }

    /// <summary>Việc của cửa sổ Chợ trời; cùng quy ước trả lời như <see cref="IHudMail"/>.</summary>
    public interface IHudMarket
    {
        /// <summary>Người chơi mở cửa sổ (<paramref name="first"/>) hay đổi sang tab <paramref name="tab"/> (0 Mua, 1 Bán, 2 Đang bán).</summary>
        void Opened(HudState s, int tab, bool first);
        /// <summary>Trang <paramref name="page"/> (từ 1) của mục thứ <paramref name="category"/> (chỉ số trong <see cref="HudState.MarketCategories"/>).</summary>
        string Page(HudState s, int category, int page);
        /// <summary>Trang của tab Đang bán.</summary>
        string SellingPage(HudState s, int page);
        string Sell(HudState s, int slot, int quantity, long price);
        string Buy(HudState s, HudState.MarketItem it);
        /// <summary>Thu hồi món đang bán về túi.</summary>
        string Cancel(HudState s, HudState.MarketItem it);
        string Extend(HudState s, HudState.MarketItem it);
    }

    /// <summary>
    /// Hòm thư và Chợ trời của chế độ Offline: chạy trên dữ liệu giả trong <see cref="HudState"/>. Nhận quà và rao bán đi qua
    /// nguồn dữ liệu HUD của phiên (<see cref="Services.WorldData"/>, Games.Dev) như trước; các việc khác đổi danh sách ngay trên máy.
    /// </summary>
    public sealed class OfflineMailMarket : IHudMail, IHudMarket
    {
        readonly Func<IWorldDataSource> _world;

        /// <param name="world">nguồn dữ liệu HUD lúc gọi (đổi khi đổi chế độ); null: không có nguồn (test), nhận quà, rao bán không làm gì.</param>
        public OfflineMailMarket(Func<IWorldDataSource> world = null) => _world = world;

        IWorldDataSource World => _world?.Invoke();

        public void ListOpened(HudState s) { }

        public string Open(HudState s, HudState.Mail m)
        {
            if (m != null) m.Read = true;
            s.MailDot = s.Mails.Exists(x => !x.Read);
            return null;
        }

        public string Claim(HudState s, HudState.Mail m)
        {
            if (m == null || !m.Claimable) return null;
            string msg = World?.ClaimMail(s, m);
            s.MailDot = s.Mails.Exists(x => !x.Read);
            return msg;
        }

        public string ClaimAll(HudState s)
        {
            int n = 0;
            string last = null;
            foreach (HudState.Mail m in new List<HudState.Mail>(s.Mails))
            {
                if (!m.Claimable) continue;
                last = World?.ClaimMail(s, m);
                if (m.Claimed) n++;
            }
            return n > 0 ? L.F("mail.offline.claimed_n", ("n", n)) : last ?? L.T("mail.offline.nothing_to_claim");
        }

        public string Delete(HudState s, HudState.Mail m)
        {
            if (m == null) return null;
            if (m.Claimable) return MailMarketText.DeleteGift;
            s.Mails.Remove(m);
            s.MailExtras.Remove(m);
            if (s.MailSelected == m) s.MailSelected = null;
            s.MailDot = s.Mails.Exists(x => !x.Read);
            return null;
        }

        public string DeleteSpent(HudState s)
        {
            int n = s.Mails.RemoveAll(m => !m.Claimable);
            foreach (HudState.Mail m in new List<HudState.Mail>(s.MailExtras.Keys))
                if (!s.Mails.Contains(m)) s.MailExtras.Remove(m);
            if (s.MailSelected != null && !s.Mails.Contains(s.MailSelected)) s.MailSelected = null;
            s.MailDot = s.Mails.Exists(x => !x.Read);
            return n > 0 ? L.F("mail.offline.deleted_n", ("n", n)) : L.T("mail.offline.nothing_to_delete");
        }

        public void SentOpened(HudState s) { }

        public string Send(HudState s, string to, string title, string body, IReadOnlyList<(int slot, int quantity)> items)
        {
            MailError bad = MailMarketText.CheckSend(to, title, items);
            if (bad != MailError.None) return MailErrorText.Of(bad);
            if (s.Xu < MailMarketText.SendFee) return L.T("common.error.not_enough_xu");
            var sent = new HudState.SentMail { To = to.Trim(), Title = title.Trim(), Body = body ?? "", Time = MailMarketText.JustNow };
            foreach ((int slot, int quantity) in items)
            {
                ItemStack it = slot >= 0 && slot < s.BagItems.Count ? s.BagItems[slot] : null;
                if (it == null || quantity < 1 || quantity > it.Quantity) return L.T("mail.offline.not_enough_quantity");
                if (it.Locked) return MailMarketText.LockedItem;
            }
            foreach ((int slot, int quantity) in items)
            {
                ItemStack it = s.BagItems[slot];
                ItemStack copy = it.Clone();
                copy.Quantity = quantity;
                sent.Items.Add(copy);
                it.Quantity -= quantity;
                if (it.Quantity <= 0) s.BagItems[slot] = null;
            }
            s.Xu -= MailMarketText.SendFee;
            s.SentMails.Insert(0, sent);
            s.ClearMailForm();
            return L.F("mail.offline.sent_to", ("to", sent.To));
        }

        public void Opened(HudState s, int tab, bool first) { }

        public string Page(HudState s, int category, int page)
        {
            s.MarketCategoryIndex = category;
            Search(s);
            s.MarketPage = Math.Max(1, Math.Min(page, Math.Max(1, s.MarketPages)));
            return null;
        }

        /// <summary>Lọc theo tên, xếp theo giá mỗi cái trên danh sách giả, cùng luật với server (game-server/docs/rules/market.md#tìm-và-xếp):
        /// giữ bản đầy đủ ở <see cref="HudState.MarketOfflineAll"/> để bỏ lọc thì món cũ hiện lại. Món giả không có mã tin, nên "Mới nhất"
        /// giữ thứ tự của danh sách giả, giá bằng nhau cũng vậy (sắp xếp ổn định).</summary>
        public static void Search(HudState s)
        {
            if (s.MarketOfflineAll == null)
            {
                if (s.MarketQuery.Trim().Length == 0 && s.MarketSort == 0) return;
                s.MarketOfflineAll = new List<HudState.MarketItem>(s.MarketItems);
                s.MarketOfflinePages = s.MarketPages;
            }
            var rows = s.MarketOfflineAll.FindAll(it => MailMarketText.NameMatches(it.Name, s.MarketQuery));
            if (s.MarketSort != 0)
            {
                var keyed = new List<(long unit, int at, HudState.MarketItem it)>();
                for (int i = 0; i < rows.Count; i++) keyed.Add((MailMarketText.UnitPrice(rows[i].Price, rows[i].Quantity), i, rows[i]));
                int dir = s.MarketSort == 2 ? -1 : 1;
                keyed.Sort((a, b) => a.unit != b.unit ? dir * a.unit.CompareTo(b.unit) : a.at.CompareTo(b.at));
                rows = keyed.ConvertAll(k => k.it);
            }
            s.MarketItems.Clear();
            s.MarketItems.AddRange(rows);
            // Như Page::bounds của server: có lọc thì số trang theo số món khớp (20 món một trang).
            s.MarketPages = s.MarketQuery.Trim().Length == 0 ? s.MarketOfflinePages : Math.Max(1, (rows.Count + Games.Core.Market.MarketMessages.PageSize - 1) / Games.Core.Market.MarketMessages.PageSize);
        }

        public string SellingPage(HudState s, int page)
        {
            s.MarketSellingPage = Math.Max(1, Math.Min(page, Math.Max(1, s.MarketSellingPages)));
            return null;
        }

        public string Sell(HudState s, int slot, int quantity, long price) => World?.Sell(s, slot, quantity, price);

        public string Buy(HudState s, HudState.MarketItem it)
        {
            if (it == null || !s.MarketItems.Contains(it)) return L.T("market.offline.gone");
            if (s.Xu < it.Price) return L.T("common.error.not_enough_xu");
            int free = FreeSlot(s);
            if (free < 0) return L.T("common.error.bag_full");
            s.Xu -= it.Price;
            Put(s, free, Stack(it));
            s.MarketItems.Remove(it);
            s.MarketOfflineAll?.Remove(it);
            return Games.Core.Market.RemoteMarket.BoughtText;
        }

        public string Cancel(HudState s, HudState.MarketItem it)
        {
            if (it == null || !s.MarketSelling.Contains(it)) return null;
            int free = FreeSlot(s);
            if (free < 0) return L.T("common.error.bag_full");
            Put(s, free, Stack(it));
            s.MarketSelling.Remove(it);
            return L.F("market.offline.taken_back", ("name", it.Name));
        }

        public string Extend(HudState s, HudState.MarketItem it)
        {
            if (it == null || !s.MarketSelling.Contains(it)) return null;
            long fee = Math.Max(0, s.MarketListFee);
            if (s.Xu < fee) return L.T("common.error.not_enough_xu");
            s.Xu -= fee;
            return MailMarketText.Extended;
        }

        /// <summary>Món trên chợ thành món trong túi (Bảng chi tiết, Mua, Thu hồi).</summary>
        public static ItemStack Stack(HudState.MarketItem it) => new ItemStack
        {
            ItemId = it.ItemId, Quantity = Math.Max(1, it.Quantity), Plus = it.Plus, Element = it.Element, Quality = it.Quality,
            Durability = it.Durability, MaxDurability = it.MaxDurability, Uid = it.Uuid ?? "",
            Stats = it.Stats != null ? new List<KeyValuePair<int, int>>(it.Stats) : new List<KeyValuePair<int, int>>(),
        };

        static int FreeSlot(HudState s)
        {
            for (int i = 0; i < s.BagOpen; i++)
                if (i >= s.BagItems.Count || s.BagItems[i] == null) return i;
            return -1;
        }

        static void Put(HudState s, int slot, ItemStack it)
        {
            while (s.BagItems.Count <= slot) s.BagItems.Add(null);
            s.BagItems[slot] = it;
        }
    }
}
