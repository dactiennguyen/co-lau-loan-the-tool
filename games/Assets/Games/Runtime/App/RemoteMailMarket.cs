using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Mail;
using Games.Core.Market;
using Games.UI;
using Games.UI.Screens;

namespace Games
{
    /// <summary>
    /// Hòm thư và Chợ trời của chế độ Online (bước 6 của docs/remake/client-server-plan.md): việc của cửa sổ thành gói 80–87,
    /// 90–95 (<see cref="RemoteMail"/>, <see cref="RemoteMarket"/>), trả "" khi đã gửi (kết quả về bằng gói server, lỗi bằng
    /// Notice); <see cref="Apply"/> đổ bản mới nhất của server vào <see cref="HudState"/> (thư, chấm Thư, Thư đã gửi, mục, trang,
    /// Đang bán). Túi và tiền vẫn do <see cref="RemoteWorldSource"/> đổ từ <see cref="RemoteCharacter"/>.
    /// </summary>
    public sealed class RemoteMailMarket : IHudMail, IHudMarket
    {
        readonly RemoteMail _mail;
        readonly RemoteMarket _market;

        public RemoteMailMarket(RemoteMail mail, RemoteMarket market, RemoteCharacter character = null)
        {
            _mail = mail ?? throw new ArgumentNullException(nameof(mail));
            _market = market ?? throw new ArgumentNullException(nameof(market));
            _mail.Changed += Fire;
            _market.Changed += Fire;
            // Túi, tiền đổi: tab Bán, Gửi thư và ô tiền của Chợ trời vẽ lại.
            if (character != null) character.Changed += Fire;
        }

        public RemoteMail Mail => _mail;
        public RemoteMarket Market => _market;

        /// <summary>Gói thư, chợ, túi hay tiền vừa tới (luồng gọi Pump).</summary>
        public event Action Changed;

        void Fire() => Changed?.Invoke();

        static string Sent(bool ok) => ok ? "" : RemoteWorldSource.Lost;

        /// <summary>Giờ máy (ms Unix) để tính "N phút trước", thời gian còn bán; test đặt được.</summary>
        public Func<long> Now = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // Hòm thư.
        public void ListOpened(HudState s) => _mail.RequestList();

        public string Open(HudState s, MailState.Mail m) => m == null || m.Id == 0 ? null : Sent(_mail.Open(m.Id));

        public string Claim(HudState s, MailState.Mail m) => m == null || m.Id == 0 ? null : Sent(_mail.Claim(m.Id));

        public string ClaimAll(HudState s) => Sent(_mail.ClaimAll());

        public string Delete(HudState s, MailState.Mail m) => m == null || m.Id == 0 ? null : Sent(_mail.Delete(m.Id));

        public string DeleteSpent(HudState s) => Sent(_mail.DeleteSpent());

        public void SentOpened(HudState s) => _mail.RequestSent();

        public string Send(HudState s, string to, string title, string body, IReadOnlyList<(int slot, int quantity)> items) =>
            Sent(_mail.Send(to, title, body, items));

        // Chợ trời.
        public void Opened(HudState s, int tab, bool first)
        {
            if (first) _market.Open();
            if (tab == 0) _market.Search(CategoryId(s, s.Market.CategoryIndex), Math.Max(1, s.Market.Page), s.Market.Sort, s.Market.Query,
                s.Market.CurrencyFilter);
            else if (tab == 2) _market.RequestPage(MarketMessages.Mine, Math.Max(1, s.Market.SellingPage));
        }

        /// <summary>Trang của tab Mua theo từ khoá, cách xếp, loại tiền đang chọn (<see cref="MarketState.Query"/>, <see cref="MarketState.Sort"/>,
        /// <see cref="MarketState.CurrencyFilter"/>):
        /// MarketSearch 96 khi có lọc hay xếp, không thì MarketPage 91 như cũ.</summary>
        public string Page(HudState s, int category, int page)
        {
            s.Market.CategoryIndex = category; // chip sáng ngay, trang tới sau
            return Sent(_market.Search(CategoryId(s, category), page, s.Market.Sort, s.Market.Query, s.Market.CurrencyFilter));
        }

        public string SellingPage(HudState s, int page) => Sent(_market.RequestPage(MarketMessages.Mine, page));

        public string Sell(HudState s, int slot, int quantity, long price, int currency) =>
            price < 1 || quantity < 1 || !MarketCurrency.Valid(currency) ? null : Sent(_market.Sell(slot, quantity, (ulong)price, currency));

        public string Buy(HudState s, MarketState.MarketItem it) => it == null || it.Id == 0 ? null : Sent(_market.Buy(it.Id));

        public string Cancel(HudState s, MarketState.MarketItem it) => it == null || it.Id == 0 ? null : Sent(_market.Cancel(it.Id));

        public string Extend(HudState s, MarketState.MarketItem it) => it == null || it.Id == 0 ? null : Sent(_market.Extend(it.Id));

        static int CategoryId(HudState s, int index) =>
            index >= 0 && index < s.Market.Categories.Count ? s.Market.Categories[index].Id : Math.Max(0, index);

        static ItemCatalog Cat => ItemArt.Catalog;

        /// <summary>Một món trong thư thành món của client (mã server → mã client, món chỉ server có thì dựng định nghĩa như túi).</summary>
        static ItemStack Stack(MailItem it) => RemoteWorldSource.Stack(new ItemRow
        {
            ItemId = it.ItemId, Name = it.Name, Quantity = it.Quantity, Locked = it.Locked, Plus = it.Plus, Element = it.Element, Quality = it.Quality,
            Stats = it.Stats, Holes = it.Holes, Stars = it.Stars, Gems = it.Gems,
        }, null);

        static ItemStack Money(int itemId, ulong amount) =>
            new ItemStack { ItemId = itemId, Quantity = (int)Math.Min(amount, int.MaxValue) };

        /// <summary>Mã vật phẩm tiền của game (#40 Xu, #42 Kim): quà tiền vẽ như món trong thư.</summary>
        public const int XuItem = ItemSpec.Xu, KimItem = ItemSpec.Kim;

        /// <summary>Đổ thư, Thư đã gửi, chợ của server vào <paramref name="s"/>. Giữ đối tượng thư cũ theo mã để thư đang chọn còn
        /// nguyên khi cửa sổ vẽ lại.</summary>
        public void Apply(HudState s)
        {
            if (s == null) return;
            long now = Now();
            var old = new Dictionary<ulong, MailState.Mail>();
            foreach (MailState.Mail m in s.Mail.Inbox)
                if (m.Id != 0) old[m.Id] = m;
            s.Mail.Inbox.Clear();
            s.Mail.Extras.Clear();
            foreach (MailHeader h in _mail.Mails)
            {
                if (!old.TryGetValue(h.Id, out MailState.Mail m)) m = new MailState.Mail { Id = h.Id };
                m.Title = h.Title;
                m.Sender = h.Sender;
                m.Time = MailMarketText.Ago(h.SentAt, now);
                m.Read = h.Read;
                m.Gift = h.HasGift;
                m.Claimed = h.Claimed;
                m.Expired = h.Expired;
                s.Mail.Inbox.Add(m);
                if (_mail.Content(h.Id) is MailContent c)
                {
                    var extra = new MailState.MailExtra { Body = c.Body ?? "" };
                    if (c.Xu > 0) extra.Items.Add(Money(XuItem, c.Xu));
                    if (c.Kim > 0) extra.Items.Add(Money(KimItem, c.Kim));
                    foreach (MailItem it in c.Items) extra.Items.Add(Stack(it));
                    s.Mail.Extras[m] = extra;
                }
            }
            if (s.Mail.Selected != null && !s.Mail.Inbox.Contains(s.Mail.Selected)) s.Mail.Selected = null;
            s.Mail.Dot = _mail.Unread;

            int sentAt = s.Mail.SentSelected != null ? s.Mail.Sent.IndexOf(s.Mail.SentSelected) : -1;
            s.Mail.Sent.Clear();
            if (_mail.Sent != null)
                foreach (SentMail m in _mail.Sent)
                {
                    var row = new MailState.SentMail
                    {
                        To = m.To, Title = m.Title, Body = m.Body, Time = MailMarketText.Ago(m.SentAt, now), Received = m.Status == SentMail.Received,
                    };
                    foreach (MailItem it in m.Items) row.Items.Add(Stack(it));
                    s.Mail.Sent.Add(row);
                }
            s.Mail.SentSelected = sentAt >= 0 && sentAt < s.Mail.Sent.Count ? s.Mail.Sent[sentAt] : null;

            ApplyMarket(s, now);
        }

        void ApplyMarket(HudState s, long now)
        {
            MarketInfo info = _market.Info;
            if (info == null)
            {
                // Chưa mở chợ trong phiên: không để món giả của nguồn Offline hiện ở chế độ Online.
                s.Market.Categories.Clear();
                s.Market.Items.Clear();
                s.Market.Selling.Clear();
                s.Market.ListFee = -1;
                s.Market.SellNote = "";
                s.Market.KimEnabled = false;
                return;
            }
            s.Market.Categories.Clear();
            foreach ((int id, string name, uint count) in info.Categories)
                s.Market.Categories.Add(new MarketState.MarketCategory { Id = id, Name = name, Count = (int)Math.Min(count, int.MaxValue) });
            s.Market.ListFee = (long)Math.Min(info.Fee, long.MaxValue);
            s.Market.ListHours = info.Hours;
            s.Market.MinPrice = (long)Math.Min(info.MinPrice, long.MaxValue);
            s.Market.MaxPrice = (long)Math.Min(info.MaxPrice, long.MaxValue);
            s.Market.FeePercent = info.FeePercent;
            s.Market.KimEnabled = info.KimEnabled;
            s.Market.KimMinPrice = (long)Math.Min(info.KimMinPrice, long.MaxValue);
            s.Market.KimMaxPrice = (long)Math.Min(info.KimMaxPrice, long.MaxValue);
            s.Market.KimFeePercent = info.KimFeePercent;
            if (!s.Market.KimEnabled) s.Market.SellCurrency = MarketCurrency.Xu;
            s.Market.SellNote = info.Rules ?? "";
            MarketPageData browse = _market.Browse;
            s.Market.Items.Clear();
            if (browse != null)
            {
                int index = s.Market.Categories.FindIndex(c => c.Id == browse.Category);
                if (index >= 0) s.Market.CategoryIndex = index;
                s.Market.Page = Math.Max(1, browse.Page);
                s.Market.Pages = Math.Max(1, browse.Pages);
                foreach (MarketListing l in browse.Rows) s.Market.Items.Add(Item(l, now));
            }
            MarketPageData mine = _market.Mine;
            s.Market.Selling.Clear();
            if (mine != null)
            {
                s.Market.SellingPage = Math.Max(1, mine.Page);
                s.Market.SellingPages = Math.Max(1, mine.Pages);
                foreach (MarketListing l in mine.Rows) s.Market.Selling.Add(Item(l, now));
            }
        }

        /// <summary>Một món trên chợ của server thành dòng của cửa sổ (tên, hình theo bảng của game; món lạ theo tên server gửi).</summary>
        public static MarketState.MarketItem Item(MarketListing l, long now)
        {
            ItemStack st = RemoteWorldSource.Stack(new ItemRow
            {
                ItemId = l.ItemId, Name = l.Name, Quantity = l.Quantity, Plus = l.Plus, Element = l.Element, Quality = l.Quality, Stats = l.Stats,
                Holes = l.Holes, Stars = l.Stars, Gems = l.Gems,
            }, null);
            ItemDef d = Cat?.Get(st.ItemId);
            return new MarketState.MarketItem
            {
                Id = l.Id,
                ItemId = st.ItemId,
                Icon = d?.icon ?? -1,
                Name = st.Named.Length > 0 ? st.Named : !string.IsNullOrEmpty(d?.name) ? d.name : l.Name,
                Seller = l.Seller,
                Price = (long)Math.Min(l.Price, long.MaxValue),
                Currency = l.Currency,
                Quantity = Math.Max(1, l.Quantity),
                Quality = st.Quality,
                Plus = l.Plus,
                Element = l.Element,
                Durability = l.MaxDurability > 0 ? (int)l.Durability : -1,
                MaxDurability = (int)l.MaxDurability,
                Uuid = "market-" + l.Id,
                TimeLeft = MailMarketText.TimeLeft(l.ExpiresAt, now),
                Stats = st.Stats,
                Holes = st.Holes,
                Stars = st.Stars,
                Gems = new List<GemSocket>(st.Gems),
            };
        }

        /// <summary>Đăng xuất, mất kết nối: quên thư, chợ của phiên cũ.</summary>
        public void Reset()
        {
            _mail.Reset();
            _market.Reset();
        }
    }
}
