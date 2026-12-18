using System.Collections.Generic;
using Games.Core.Mail;
using Games.Core.Market;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Hòm thư (80–87) và Chợ trời (90–95): cùng giá trị mẫu với <c>mail_market_vectors</c> trong vectors.rs.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] MailMarketCovered =
        {
            "c2s MailList", "c2s MailOpen", "c2s MailClaim", "c2s MailClaimAll", "c2s MailDelete", "c2s MailDeleteSpent", "c2s MailSend",
            "c2s MailSentList", "s2c MailList", "s2c MailContent", "s2c MailClaimed", "s2c MailNew", "s2c MailDeleted(no)", "s2c MailUnread",
            "s2c MailSendResult", "s2c MailSendResult(error)", "s2c MailSentList",
            "c2s MarketOpen", "c2s MarketPage", "c2s MarketSearch", "c2s MarketSearch(ken)", "c2s MarketSell", "c2s MarketBuy", "c2s MarketCancel", "c2s MarketExtend",
            "s2c MarketInfo", "s2c MarketPage", "s2c MarketPage(mine)", "s2c MarketListed", "s2c MarketBought", "s2c MarketCancelled",
        };

        const ulong SentAt = 1_764_000_000_000;

        static void SampleItems(List<MailItem> items)
        {
            Assert.AreEqual(2, items.Count);
            Assert.AreEqual((1u, "Bình máu nhỏ", 5, true, 0, 0, 0),
                (items[0].ItemId, items[0].Name, items[0].Quantity, items[0].Locked, items[0].Plus, items[0].Element, (int)items[0].Quality));
            Assert.AreEqual((3u, "Kiếm gỗ", 1, false, 2, 1, 1),
                (items[1].ItemId, items[1].Name, items[1].Quantity, items[1].Locked, items[1].Plus, items[1].Element, (int)items[1].Quality));
            Assert.IsEmpty(items[0].Stats);
            CollectionAssert.AreEqual(new[] { new KeyValuePair<int, int>(5, 4) }, items[1].Stats);
        }

        [Test]
        public void Mail_packets()
        {
            Assert.IsEmpty(V("c2s MailList", Opcodes.C2S.MailList).Bytes);
            Assert.IsEmpty(V("c2s MailClaimAll", Opcodes.C2S.MailClaimAll).Bytes);
            Assert.IsEmpty(V("c2s MailDeleteSpent", Opcodes.C2S.MailDeleteSpent).Bytes);
            Assert.IsEmpty(V("c2s MailSentList", Opcodes.C2S.MailSentList).Bytes);
            Same(V("c2s MailOpen", Opcodes.C2S.MailOpen).Bytes, MailMessages.MailId(6280), "MailOpen");
            Same(V("c2s MailClaim", Opcodes.C2S.MailClaim).Bytes, MailMessages.MailId(6280), "MailClaim");
            Same(V("c2s MailDelete", Opcodes.C2S.MailDelete).Bytes, MailMessages.MailId(6273), "MailDelete");
            Assert.AreEqual(6273ul, MailMessages.MailId(V("c2s MailDelete", Opcodes.C2S.MailDelete).Bytes));

            byte[] send = V("c2s MailSend", Opcodes.C2S.MailSend).Bytes;
            Same(send, MailMessages.MailSend(CharName, "Gửi đá", "Tặng bạn", new List<(int, int)> { (4, 5), (7, 1) }), "MailSend");
            (string to, string title, string body, List<(int slot, int quantity)> items) = MailMessages.MailSend(send);
            Assert.AreEqual((CharName, "Gửi đá", "Tặng bạn"), (to, title, body));
            CollectionAssert.AreEqual(new[] { (4, 5), (7, 1) }, items);

            byte[] listBytes = V("s2c MailList", Opcodes.S2C.MailList).Bytes;
            List<MailHeader> list = MailMessages.MailList(listBytes);
            Assert.AreEqual(2, list.Count);
            MailHeader a = list[0], b = list[1];
            Assert.AreEqual((6280ul, "Quà tham gia Bạch Hổ", "Hệ Thống", false, true, false, false, SentAt, 0ul),
                (a.Id, a.Title, a.Sender, a.Read, a.HasGift, a.Claimed, a.Expired, a.SentAt, a.ExpiresAt));
            Assert.IsTrue(a.Claimable);
            Assert.AreEqual((6273ul, "Bảo trì", true, false, true, true, 1000ul), (b.Id, b.Title, b.Read, b.HasGift, b.Claimed, b.Expired, b.ExpiresAt));
            Assert.IsFalse(b.Claimable);
            Same(listBytes, MailMessages.MailList(list), "MailList mã hoá lại");

            byte[] newBytes = V("s2c MailNew", Opcodes.S2C.MailNew).Bytes;
            MailHeader fresh = MailMessages.MailNew(newBytes);
            Assert.AreEqual((6280ul, "Quà tham gia Bạch Hổ"), (fresh.Id, fresh.Title));
            Same(newBytes, MailMessages.MailNew(fresh), "MailNew mã hoá lại");

            byte[] contentBytes = V("s2c MailContent", Opcodes.S2C.MailContent).Bytes;
            MailContent c = MailMessages.MailContent(contentBytes);
            Assert.AreEqual((6280ul, "Quà tham gia Bạch Hổ", "Cảm ơn bạn đã tham gia.", "Hệ Thống", false, false),
                (c.Id, c.Title, c.Body, c.Sender, c.Claimed, c.Expired));
            Assert.AreEqual((0ul, 5000ul, 0ul), (c.Xu, c.XuLock, c.Luong));
            SampleItems(c.Items);
            Same(contentBytes, MailMessages.MailContent(c), "MailContent mã hoá lại");

            Assert.AreEqual((6280ul, true), MailMessages.Result(V("s2c MailClaimed", Opcodes.S2C.MailClaimed).Bytes));
            Same(V("s2c MailClaimed", Opcodes.S2C.MailClaimed).Bytes, MailMessages.Result(6280, true), "MailClaimed");
            Assert.AreEqual((6280ul, false), MailMessages.Result(V("s2c MailDeleted(no)", Opcodes.S2C.MailDeleted).Bytes));
            Same(V("s2c MailDeleted(no)", Opcodes.S2C.MailDeleted).Bytes, MailMessages.Result(6280, false), "MailDeleted");
            Assert.IsTrue(MailMessages.Unread(V("s2c MailUnread", Opcodes.S2C.MailUnread).Bytes));
            Same(V("s2c MailUnread", Opcodes.S2C.MailUnread).Bytes, MailMessages.Unread(true), "MailUnread");

            byte[] ok = V("s2c MailSendResult", Opcodes.S2C.MailSendResult).Bytes;
            Assert.AreEqual((true, "Đã gửi thư cho Kiếm Khách"), MailMessages.SendResult(ok));
            Same(ok, MailMessages.SendResult(true, "Đã gửi thư cho Kiếm Khách"), "MailSendResult");
            byte[] bad = V("s2c MailSendResult(error)", Opcodes.S2C.MailSendResult).Bytes;
            Assert.AreEqual((false, "Không đủ Xu để thực hiện"), MailMessages.SendResult(bad));
            Same(bad, MailMessages.SendResult(false, "Không đủ Xu để thực hiện"), "MailSendResult lỗi");

            byte[] sentBytes = V("s2c MailSentList", Opcodes.S2C.MailSentList).Bytes;
            List<SentMail> sent = MailMessages.SentList(sentBytes);
            Assert.AreEqual(1, sent.Count);
            Assert.AreEqual((6290ul, CharName, "Gửi đá", "Tặng bạn", 1_764_000_050_000ul, SentMail.Received),
                (sent[0].Id, sent[0].To, sent[0].Title, sent[0].Body, sent[0].SentAt, sent[0].Status));
            SampleItems(sent[0].Items);
            Same(sentBytes, MailMessages.SentList(sent), "MailSentList mã hoá lại");
        }

        [Test]
        public void Market_packets()
        {
            Assert.IsEmpty(V("c2s MarketOpen", Opcodes.C2S.MarketOpen).Bytes);
            byte[] page = V("c2s MarketPage", Opcodes.C2S.MarketPage).Bytes;
            Same(page, MarketMessages.Page(0, 2), "MarketPage gửi");
            Assert.AreEqual((0, 2), MarketMessages.PageRequest(page));
            byte[] search = V("c2s MarketSearch", Opcodes.C2S.MarketSearch).Bytes;
            Same(search, MarketMessages.Search(0, 2, MarketMessages.SortPriceUp, "kiếm gỗ"), "MarketSearch gửi");
            Assert.AreEqual((0, 2, 1, "kiếm gỗ", MarketCurrency.Any), MarketMessages.SearchRequest(search));
            byte[] ken = V("c2s MarketSearch(ken)", Opcodes.C2S.MarketSearch).Bytes;
            Same(ken, MarketMessages.Search(0, 2, MarketMessages.SortPriceUp, "kiếm gỗ", MarketCurrency.Ken), "MarketSearch chỉ tin Ken");
            Assert.AreEqual((0, 2, 1, "kiếm gỗ", MarketCurrency.Ken), MarketMessages.SearchRequest(ken));
            byte[] sell = V("c2s MarketSell", Opcodes.C2S.MarketSell).Bytes;
            Same(sell, MarketMessages.Sell(4, 3, 240_000, MarketCurrency.Ken), "MarketSell bằng Ken (giao thức 17)");
            Assert.AreEqual((4, 3, 240_000ul, MarketCurrency.Ken), MarketMessages.Sell(sell));
            foreach ((string name, int op) in new[]
                     { ("c2s MarketBuy", Opcodes.C2S.MarketBuy), ("c2s MarketCancel", Opcodes.C2S.MarketCancel), ("c2s MarketExtend", Opcodes.C2S.MarketExtend) })
            {
                Same(V(name, op).Bytes, MarketMessages.ListingId(501), name);
                Assert.AreEqual(501ul, MarketMessages.ListingId(V(name, op).Bytes));
            }

            byte[] infoBytes = V("s2c MarketInfo", Opcodes.S2C.MarketInfo).Bytes;
            MarketInfo info = MarketMessages.Info(infoBytes);
            Assert.AreEqual(9, info.Categories.Count);
            Assert.AreEqual((0, "Vũ Khí", 169u), info.Categories[0]);
            Assert.AreEqual((8, "Vật Dụng", 23u), info.Categories[8]);
            Assert.AreEqual("Phí đăng bán 1.000 Xu, bán trong 24 giờ, phí chợ 5% khi bán được. Tiền bán được và vật phẩm hết hạn gửi về hộp thư.",
                info.Rules);
            Assert.AreEqual((1000ul, 24, 5, 1000ul, 100_000_000ul, 20),
                (info.Fee, info.Hours, info.FeePercent, info.MinPrice, info.MaxPrice, info.MaxListings));
            Assert.AreEqual((true, 1ul, 100_000ul, 5), (info.KenEnabled, info.KenMinPrice, info.KenMaxPrice, info.KenFeePercent), "Ken mặc định");
            Same(infoBytes, MarketMessages.Info(info), "MarketInfo mã hoá lại");

            byte[] pageBytes = V("s2c MarketPage", Opcodes.S2C.MarketPage).Bytes;
            MarketPageData p = MarketMessages.PageData(pageBytes);
            Assert.AreEqual((0, "Vũ Khí", 9, 2, 1), (p.Category, p.Name, p.Pages, p.Page, p.Rows.Count));
            MarketListing l = p.Rows[0];
            Assert.AreEqual((501ul, 3u, "Kiếm gỗ", CharName, 1, 2, 1, 1), (l.Id, l.ItemId, l.Name, l.Seller, l.Quantity, l.Plus, l.Element, (int)l.Quality));
            Assert.AreEqual((55u, 60u, 240_000ul, 1_764_086_400_000ul), (l.Durability, l.MaxDurability, l.Price, l.ExpiresAt));
            Assert.AreEqual(MarketCurrency.Xu, l.Currency);
            CollectionAssert.AreEqual(new[] { new KeyValuePair<int, int>(5, 4) }, l.Stats);
            Same(pageBytes, MarketMessages.PageData(p), "MarketPage mã hoá lại");

            byte[] mineBytes = V("s2c MarketPage(mine)", Opcodes.S2C.MarketPage).Bytes;
            MarketPageData mine = MarketMessages.PageData(mineBytes);
            Assert.AreEqual((MarketMessages.Mine, "Đang bán", 1, 1, 1), (mine.Category, mine.Name, mine.Pages, mine.Page, mine.Rows.Count));
            Assert.AreEqual((502ul, 200ul, MarketCurrency.Ken), (mine.Rows[0].Id, mine.Rows[0].Price, mine.Rows[0].Currency), "tin Ken");
            Same(mineBytes, MarketMessages.PageData(mine), "MarketPage Đang bán mã hoá lại");

            byte[] listed = V("s2c MarketListed", Opcodes.S2C.MarketListed).Bytes;
            Assert.AreEqual((501ul, 4, 3), MarketMessages.Listed(listed));
            Same(listed, MarketMessages.Listed(501, 4, 3), "MarketListed");
            Assert.AreEqual(501ul, MarketMessages.ListingId(V("s2c MarketBought", Opcodes.S2C.MarketBought).Bytes));
            Same(V("s2c MarketBought", Opcodes.S2C.MarketBought).Bytes, MarketMessages.ListingId(501), "MarketBought");
            Same(V("s2c MarketCancelled", Opcodes.S2C.MarketCancelled).Bytes, MarketMessages.ListingId(501), "MarketCancelled");
        }
    }
}
