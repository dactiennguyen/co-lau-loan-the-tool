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

        public string Open(HudState s, HudState.Mail m) => m == null || m.Id == 0 ? null : Sent(_mail.Open(m.Id));

        public string Claim(HudState s, HudState.Mail m) => m == null || m.Id == 0 ? null : Sent(_mail.Claim(m.Id));

        public string ClaimAll(HudState s) => Sent(_mail.ClaimAll());

        public string Delete(HudState s, HudState.Mail m) => m == null || m.Id == 0 ? null : Sent(_mail.Delete(m.Id));

        public string DeleteSpent(HudState s) => Sent(_mail.DeleteSpent());

        public void SentOpened(HudState s) => _mail.RequestSent();

        public string Send(HudState s, string to, string title, string body, IReadOnlyList<(int slot, int quantity)> items) =>
            Sent(_mail.Send(to, title, body, items));

        // Chợ trời.
        public void Opened(HudState s, int tab, bool first)
        {
            if (first) _market.Open();
            if (tab == 0) _market.Search(CategoryId(s, s.MarketCategoryIndex), Math.Max(1, s.MarketPage), s.MarketSort, s.MarketQuery);
            else if (tab == 2) _market.RequestPage(MarketMessages.Mine, Math.Max(1, s.MarketSellingPage));
        }

        /// <summary>Trang của tab Mua theo từ khoá, cách xếp đang chọn (<see cref="HudState.MarketQuery"/>, <see cref="HudState.MarketSort"/>):
        /// MarketSearch 96 khi có lọc hay xếp, không thì MarketPage 91 như cũ.</summary>
        public string Page(HudState s, int category, int page)
        {
            s.MarketCategoryIndex = category; // chip sáng ngay, trang tới sau
            return Sent(_market.Search(CategoryId(s, category), page, s.MarketSort, s.MarketQuery));
        }

        public string SellingPage(HudState s, int page) => Sent(_market.RequestPage(MarketMessages.Mine, page));

        public string Sell(HudState s, int slot, int quantity, long price) =>
            price < 1 || quantity < 1 ? null : Sent(_market.Sell(slot, quantity, (ulong)price));

        public string Buy(HudState s, HudState.MarketItem it) => it == null || it.Id == 0 ? null : Sent(_market.Buy(it.Id));

        public string Cancel(HudState s, HudState.MarketItem it) => it == null || it.Id == 0 ? null : Sent(_market.Cancel(it.Id));

        public string Extend(HudState s, HudState.MarketItem it) => it == null || it.Id == 0 ? null : Sent(_market.Extend(it.Id));

        static int CategoryId(HudState s, int index) =>
            index >= 0 && index < s.MarketCategories.Count ? s.MarketCategories[index].Id : Math.Max(0, index);

        static ItemCatalog Cat => ItemArt.Catalog;

        /// <summary>Một món trong thư thành món của client (mã server → mã client, món chỉ server có thì dựng định nghĩa như túi).</summary>
        static ItemStack Stack(MailItem it) => RemoteWorldSource.Stack(new ItemRow
        {
            ItemId = it.ItemId, Name = it.Name, Quantity = it.Quantity, Locked = it.Locked, Plus = it.Plus, Element = it.Element, Quality = it.Quality,
            Stats = it.Stats,
        }, null);

        static ItemStack Money(int itemId, ulong amount) =>
            new ItemStack { ItemId = itemId, Quantity = (int)Math.Min(amount, int.MaxValue) };

        /// <summary>Mã vật phẩm tiền của game (14-npc.md: #40 Xu, #41 Xu khóa, #42 Lượng): quà tiền vẽ như món trong thư.</summary>
        public const int XuItem = 40, XuLockItem = 41, LuongItem = 42;

        /// <summary>Đổ thư, Thư đã gửi, chợ của server vào <paramref name="s"/>. Giữ đối tượng thư cũ theo mã để thư đang chọn còn
        /// nguyên khi cửa sổ vẽ lại.</summary>
        public void Apply(HudState s)
        {
            if (s == null) return;
            long now = Now();
            var old = new Dictionary<ulong, HudState.Mail>();
            foreach (HudState.Mail m in s.Mails)
                if (m.Id != 0) old[m.Id] = m;
            s.Mails.Clear();
            s.MailExtras.Clear();
            foreach (MailHeader h in _mail.Mails)
            {
                if (!old.TryGetValue(h.Id, out HudState.Mail m)) m = new HudState.Mail { Id = h.Id };
                m.Title = h.Title;
                m.Sender = h.Sender;
                m.Time = MailMarketText.Ago(h.SentAt, now);
                m.Read = h.Read;
                m.Gift = h.HasGift;
                m.Claimed = h.Claimed;
                m.Expired = h.Expired;
                s.Mails.Add(m);
                if (_mail.Content(h.Id) is MailContent c)
                {
                    var extra = new HudState.MailExtra { Body = c.Body ?? "" };
                    if (c.Xu > 0) extra.Items.Add(Money(XuItem, c.Xu));
                    if (c.XuLock > 0) extra.Items.Add(Money(XuLockItem, c.XuLock));
                    if (c.Luong > 0) extra.Items.Add(Money(LuongItem, c.Luong));
                    foreach (MailItem it in c.Items) extra.Items.Add(Stack(it));
                    s.MailExtras[m] = extra;
                }
            }
            if (s.MailSelected != null && !s.Mails.Contains(s.MailSelected)) s.MailSelected = null;
            s.MailDot = _mail.Unread;

            int sentAt = s.SentSelected != null ? s.SentMails.IndexOf(s.SentSelected) : -1;
            s.SentMails.Clear();
            if (_mail.Sent != null)
                foreach (SentMail m in _mail.Sent)
                {
                    var row = new HudState.SentMail
                    {
                        To = m.To, Title = m.Title, Body = m.Body, Time = MailMarketText.Ago(m.SentAt, now), Received = m.Status == SentMail.Received,
                    };
                    foreach (MailItem it in m.Items) row.Items.Add(Stack(it));
                    s.SentMails.Add(row);
                }
            s.SentSelected = sentAt >= 0 && sentAt < s.SentMails.Count ? s.SentMails[sentAt] : null;

            ApplyMarket(s, now);
        }

        void ApplyMarket(HudState s, long now)
        {
            MarketInfo info = _market.Info;
            if (info == null)
            {
                // Chưa mở chợ trong phiên: không để món giả của nguồn Offline hiện ở chế độ Online.
                s.MarketCategories.Clear();
                s.MarketItems.Clear();
                s.MarketSelling.Clear();
                s.MarketListFee = -1;
                s.MarketSellNote = "";
                return;
            }
            s.MarketCategories.Clear();
            foreach ((int id, string name, uint count) in info.Categories)
                s.MarketCategories.Add(new HudState.MarketCategory { Id = id, Name = name, Count = (int)Math.Min(count, int.MaxValue) });
            s.MarketListFee = (long)Math.Min(info.Fee, long.MaxValue);
            s.MarketListHours = info.Hours;
            s.MarketSellNote = info.Rules ?? "";
            MarketPageData browse = _market.Browse;
            s.MarketItems.Clear();
            if (browse != null)
            {
                int index = s.MarketCategories.FindIndex(c => c.Id == browse.Category);
                if (index >= 0) s.MarketCategoryIndex = index;
                s.MarketPage = Math.Max(1, browse.Page);
                s.MarketPages = Math.Max(1, browse.Pages);
                foreach (MarketListing l in browse.Rows) s.MarketItems.Add(Item(l, now));
            }
            MarketPageData mine = _market.Mine;
            s.MarketSelling.Clear();
            if (mine != null)
            {
                s.MarketSellingPage = Math.Max(1, mine.Page);
                s.MarketSellingPages = Math.Max(1, mine.Pages);
                foreach (MarketListing l in mine.Rows) s.MarketSelling.Add(Item(l, now));
            }
        }

        /// <summary>Một món trên chợ của server thành dòng của cửa sổ (tên, hình theo bảng của game; món lạ theo tên server gửi).</summary>
        public static HudState.MarketItem Item(MarketListing l, long now)
        {
            ItemStack st = RemoteWorldSource.Stack(new ItemRow
            {
                ItemId = l.ItemId, Name = l.Name, Quantity = l.Quantity, Plus = l.Plus, Element = l.Element, Quality = l.Quality, Stats = l.Stats,
            }, null);
            ItemDef d = Cat?.Get(st.ItemId);
            return new HudState.MarketItem
            {
                Id = l.Id,
                ItemId = st.ItemId,
                Icon = d?.icon ?? -1,
                Name = !string.IsNullOrEmpty(d?.name) ? d.name : l.Name,
                Seller = l.Seller,
                Price = (int)Math.Min(l.Price, int.MaxValue),
                Quantity = Math.Max(1, l.Quantity),
                Quality = st.Quality,
                Plus = l.Plus,
                Element = l.Element,
                Durability = l.MaxDurability > 0 ? (int)l.Durability : -1,
                MaxDurability = (int)l.MaxDurability,
                Uuid = "market-" + l.Id,
                TimeLeft = MailMarketText.TimeLeft(l.ExpiresAt, now),
                Stats = st.Stats,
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
