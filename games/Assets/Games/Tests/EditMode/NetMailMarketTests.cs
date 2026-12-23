using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Mail;
using Games.Core.Map;
using Games.Core.Market;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Hòm thư và Chợ trời (bước 6): <see cref="RemoteMail"/>, <see cref="RemoteMarket"/> với gói như server gửi, chữ của
    /// <see cref="MailMarketText"/>; ca cuối chạy trên game server thật (cần <c>GAME_SERVER_URI</c> và trang quản trị
    /// <c>GAME_ADMIN_URI</c>, <c>GAME_ADMIN_USER</c>, <c>GAME_ADMIN_PASSWORD</c> để gửi tiền, món cho hai nhân vật mới).
    /// </summary>
    public class NetMailMarketTests
    {
        sealed class Rig
        {
            public readonly PacketRouter Router = new PacketRouter();
            public readonly List<(int op, byte[] payload)> Sent = new List<(int, byte[])>();
            public readonly RemoteMail Mail;
            public readonly RemoteMarket Market;
            public int Changes;

            public Rig()
            {
                Func<int, byte[], bool> send = (op, p) =>
                {
                    Sent.Add((op, p));
                    return true;
                };
                Mail = new RemoteMail(Router, send);
                Market = new RemoteMarket(Router, send);
                Mail.Changed += () => Changes++;
                Market.Changed += () => Changes++;
            }

            public void Push(int op, byte[] payload) => Router.Dispatch(new Frame(op, payload));
        }

        static MailHeader Header(ulong id, bool gift = true, bool claimed = false, bool read = false) => new MailHeader
        {
            Id = id, Title = "Thư " + id, Sender = "Hệ Thống", Read = read, HasGift = gift, Claimed = claimed, SentAt = 1_000,
        };

        [Test]
        public void Mail_keeps_the_server_list_contents_and_dot()
        {
            var rig = new Rig();
            RemoteMail mail = rig.Mail;
            Assert.IsTrue(mail.RequestList());
            Assert.IsTrue(mail.Open(7));
            Assert.IsTrue(mail.Claim(7));
            Assert.IsTrue(mail.ClaimAll());
            Assert.IsTrue(mail.Delete(8));
            Assert.IsTrue(mail.DeleteSpent());
            Assert.IsTrue(mail.RequestSent());
            Assert.IsTrue(mail.Send("Bạn", "Chủ đề", "", new List<(int, int)> { (3, 2) }));
            CollectionAssert.AreEqual(new[]
            {
                Opcodes.C2S.MailList, Opcodes.C2S.MailOpen, Opcodes.C2S.MailClaim, Opcodes.C2S.MailClaimAll, Opcodes.C2S.MailDelete,
                Opcodes.C2S.MailDeleteSpent, Opcodes.C2S.MailSentList, Opcodes.C2S.MailSend,
            }, rig.Sent.Select(x => x.op).ToArray());
            CollectionAssert.AreEqual(MailMessages.MailId(7), rig.Sent[1].payload);
            CollectionAssert.AreEqual(MailMessages.MailId(8), rig.Sent[4].payload);

            rig.Push(Opcodes.S2C.MailList, MailMessages.MailList(new[] { Header(7), Header(8, false, false, true) }));
            Assert.IsTrue(mail.Listed);
            Assert.AreEqual(2, mail.Mails.Count);
            Assert.IsNull(mail.Content(7));

            var content = new MailContent { Id = 7, Title = "Thư 7", Body = "Quà", Sender = "Hệ Thống", XuLock = 500 };
            content.Items.Add(new MailItem { ItemId = 415, Name = "Đá cấp 5", Quantity = 1, Locked = true });
            rig.Push(Opcodes.S2C.MailContent, MailMessages.MailContent(content));
            Assert.AreEqual("Quà", mail.Content(7).Body);
            Assert.IsTrue(mail.Find(7).Read, "mở thư thì đã đọc");

            rig.Push(Opcodes.S2C.MailClaimed, MailMessages.Result(7, false));
            Assert.IsFalse(mail.Find(7).Claimed, "không nhận được thì giữ nguyên");
            rig.Push(Opcodes.S2C.MailClaimed, MailMessages.Result(7, true));
            Assert.IsTrue(mail.Find(7).Claimed);
            Assert.IsTrue(mail.Content(7).Claimed);
            Assert.IsFalse(mail.Find(7).Claimable);

            rig.Push(Opcodes.S2C.MailUnread, MailMessages.Unread(true));
            Assert.IsTrue(mail.Unread);

            rig.Push(Opcodes.S2C.MailNew, MailMessages.MailNew(Header(9)));
            Assert.AreEqual(9ul, mail.Mails[0].Id, "thư mới lên đầu");
            Assert.AreEqual(9ul, mail.TakeArrived().Single().Id);
            Assert.IsEmpty(mail.TakeArrived());
            Assert.AreSame(mail.TakeArrived(), mail.TakeArrived(), "không có thư mới: danh sách rỗng dùng chung, không cấp mỗi khung");
            Assert.AreSame(mail.TakeSendResults(), mail.TakeSendResults());
            Assert.IsEmpty(mail.TakeSendResults());
            rig.Push(Opcodes.S2C.MailNew, MailMessages.MailNew(Header(9)));
            Assert.AreEqual(3, mail.Mails.Count, "cùng mã không thành hai thư");

            rig.Push(Opcodes.S2C.MailDeleted, MailMessages.Result(8, false));
            Assert.IsNotNull(mail.Find(8), "server không xoá thì còn");
            rig.Push(Opcodes.S2C.MailDeleted, MailMessages.Result(8, true));
            Assert.IsNull(mail.Find(8));

            // Xóa hết / Nhận hết trả cả danh sách: thư không còn thì bỏ nội dung đã giữ.
            rig.Push(Opcodes.S2C.MailList, MailMessages.MailList(new[] { Header(9) }));
            Assert.IsNull(mail.Content(7));

            rig.Push(Opcodes.S2C.MailSendResult, MailMessages.SendResult(false, "Không tìm thấy nhân vật X"));
            CollectionAssert.AreEqual(new[] { (false, "Không tìm thấy nhân vật X") }, mail.TakeSendResults());
            Assert.IsNull(mail.Sent);
            var sent = new SentMail { Id = 1, To = "Bạn", Title = "Chủ đề", SentAt = 5, Status = SentMail.Waiting };
            rig.Push(Opcodes.S2C.MailSentList, MailMessages.SentList(new[] { sent }));
            Assert.AreEqual("Bạn", mail.Sent.Single().To);

            mail.Reset();
            Assert.AreEqual((0, false, false), (mail.Mails.Count, mail.Unread, mail.Listed));
            Assert.IsNull(mail.Sent);
        }

        [Test]
        public void Market_keeps_info_pages_and_trades()
        {
            var rig = new Rig();
            RemoteMarket market = rig.Market;
            Assert.IsTrue(market.Open());
            Assert.IsTrue(market.RequestPage(3, 0));
            Assert.IsTrue(market.Sell(4, 2, 5000));
            Assert.IsTrue(market.Buy(11));
            Assert.IsTrue(market.Cancel(12));
            Assert.IsTrue(market.Extend(12));
            Assert.IsTrue(market.Sell(5, 1, 200, MarketCurrency.Kim));
            CollectionAssert.AreEqual(new[]
            {
                Opcodes.C2S.MarketOpen, Opcodes.C2S.MarketPage, Opcodes.C2S.MarketSell, Opcodes.C2S.MarketBuy, Opcodes.C2S.MarketCancel,
                Opcodes.C2S.MarketExtend, Opcodes.C2S.MarketSell,
            }, rig.Sent.Select(x => x.op).ToArray());
            Assert.AreEqual((3, 1), MarketMessages.PageRequest(rig.Sent[1].payload), "trang từ 1");
            Assert.AreEqual((4, 2, 5000ul, MarketCurrency.Xu), MarketMessages.Sell(rig.Sent[2].payload), "mặc định Xu");
            Assert.AreEqual((5, 1, 200ul, MarketCurrency.Kim), MarketMessages.Sell(rig.Sent[6].payload));

            var info = new MarketInfo
            {
                Rules = "Luật", Fee = 1000, Hours = 24, FeePercent = 5, MinPrice = 1000, MaxPrice = 100_000_000, MaxListings = 20,
                KimEnabled = true, KimMinPrice = 1, KimMaxPrice = 100_000, KimFeePercent = 7,
            };
            info.Categories.Add((0, "Vũ Khí", 3));
            rig.Push(Opcodes.S2C.MarketInfo, MarketMessages.Info(info));
            Assert.AreEqual("Luật", market.Info.Rules);
            Assert.AreEqual((true, 1ul, 100_000ul, 7), (market.Info.KimEnabled, market.Info.KimMinPrice, market.Info.KimMaxPrice, market.Info.KimFeePercent));

            var browse = new MarketPageData { Category = 0, Name = "Vũ Khí", Pages = 2, Page = 1 };
            browse.Rows.Add(new MarketListing { Id = 11, ItemId = 3, Name = "Kiếm gỗ", Seller = "A", Price = 2000, ExpiresAt = 99 });
            browse.Rows.Add(new MarketListing { Id = 13, ItemId = 3, Name = "Kiếm gỗ", Seller = "B", Price = 30, Currency = MarketCurrency.Kim, ExpiresAt = 99 });
            rig.Push(Opcodes.S2C.MarketPage, MarketMessages.PageData(browse));
            var mine = new MarketPageData { Category = MarketMessages.Mine, Name = "Đang bán" };
            mine.Rows.Add(new MarketListing { Id = 12, ItemId = 1, Name = "Bình máu nhỏ", Seller = "Tôi", Price = 1000 });
            rig.Push(Opcodes.S2C.MarketPage, MarketMessages.PageData(mine));
            Assert.AreEqual((2, 1), (market.Browse.Rows.Count, market.Mine.Rows.Count), "mục 255 vào Đang bán, mục khác vào Mua");
            Assert.AreEqual(MarketCurrency.Kim, market.Browse.Rows[1].Currency, "tin Kim");

            rig.Sent.Clear();
            rig.Push(Opcodes.S2C.MarketListed, MarketMessages.Listed(14, 4, 2));
            Assert.AreEqual(Opcodes.C2S.MarketPage, rig.Sent.Single().op, "đăng được thì xin lại Đang bán");
            Assert.AreEqual((MarketMessages.Mine, 1), MarketMessages.PageRequest(rig.Sent[0].payload));

            rig.Push(Opcodes.S2C.MarketBought, MarketMessages.ListingId(11));
            CollectionAssert.AreEqual(new[] { 13ul }, market.Browse.Rows.Select(l => l.Id).ToArray());
            CollectionAssert.AreEqual(new[] { RemoteMarket.BoughtText }, market.TakeSaid());
            Assert.IsEmpty(market.TakeSaid());
            Assert.AreSame(market.TakeSaid(), market.TakeSaid(), "không có câu chờ: danh sách rỗng dùng chung");
            rig.Push(Opcodes.S2C.MarketCancelled, MarketMessages.ListingId(12));
            Assert.IsEmpty(market.Mine.Rows);
            Assert.Greater(rig.Changes, 0);

            market.Reset();
            Assert.IsNull(market.Info);
            Assert.IsNull(market.Browse);
            Assert.IsNull(market.Mine);
        }

        [Test]
        public void Search_sends_96_only_when_filtering_or_sorting()
        {
            var rig = new Rig();
            RemoteMarket market = rig.Market;
            Assert.IsTrue(market.Search(2, 3, MarketMessages.SortNewest, "  "));
            Assert.IsTrue(market.Search(2, 1, MarketMessages.SortPriceUp, ""));
            Assert.IsTrue(market.Search(MarketMessages.Mine, 0, MarketMessages.SortNewest, "  Kiếm gỗ "));
            Assert.IsTrue(market.Search(0, 1, 7, new string('a', 40)));
            Assert.IsTrue(market.Search(2, 1, MarketMessages.SortNewest, "", MarketCurrency.Kim));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.MarketPage, Opcodes.C2S.MarketSearch, Opcodes.C2S.MarketSearch, Opcodes.C2S.MarketSearch, Opcodes.C2S.MarketSearch },
                rig.Sent.Select(x => x.op).ToArray());
            Assert.AreEqual((2, 3), MarketMessages.PageRequest(rig.Sent[0].payload), "không lọc, không xếp: gói cũ");
            Assert.AreEqual((2, 1, MarketMessages.SortPriceUp, "", MarketCurrency.Any), MarketMessages.SearchRequest(rig.Sent[1].payload));
            Assert.AreEqual((MarketMessages.Mine, 1, 0, "Kiếm gỗ", MarketCurrency.Any), MarketMessages.SearchRequest(rig.Sent[2].payload), "cắt dấu cách, trang từ 1");
            Assert.AreEqual((0, 1, MarketMessages.SortPriceDown, new string('a', MarketMessages.QueryMax), MarketCurrency.Any), MarketMessages.SearchRequest(rig.Sent[3].payload),
                "từ khoá tối đa 32 ký tự, xếp lạ về Giá giảm");
            Assert.AreEqual((2, 1, 0, "", MarketCurrency.Kim), MarketMessages.SearchRequest(rig.Sent[4].payload), "chỉ lọc tiền cũng dùng gói 96");
        }

        [Test]
        public void Search_folds_like_the_server()
        {
            Assert.AreEqual("kiem go dep", MailMarketText.Fold("Kiếm Gỗ ĐẸP"));
            Assert.AreEqual("da quy", MailMarketText.Fold("Đá Quý"));
            Assert.IsTrue(MailMarketText.NameMatches("Bình máu nhỏ", " BINH mau "));
            Assert.IsTrue(MailMarketText.NameMatches("Bình máu nhỏ", ""));
            Assert.IsFalse(MailMarketText.NameMatches("Bình máu nhỏ", "kiếm"));
            Assert.AreEqual(3333, MailMarketText.UnitPrice(10_000, 3));
            Assert.AreEqual(3000, MailMarketText.UnitPrice(3000, 0));
        }

        [Test]
        public void Texts_and_local_checks()
        {
            const long now = 10L * 24 * 3_600_000;
            Assert.AreEqual("Vừa xong", MailMarketText.Ago((ulong)(now - 30_000), now));
            Assert.AreEqual("7 phút trước", MailMarketText.Ago((ulong)(now - 7 * 60_000), now));
            Assert.AreEqual("3 giờ trước", MailMarketText.Ago((ulong)(now - 3 * 3_600_000), now));
            Assert.AreEqual("Hôm qua", MailMarketText.Ago((ulong)(now - 30 * 3_600_000), now));
            Assert.AreEqual("4 ngày trước", MailMarketText.Ago((ulong)(now - 4 * 24 * 3_600_000), now));
            Assert.AreEqual("23 giờ 10 phút", MailMarketText.TimeLeft((ulong)(now + 23 * 3_600_000 + 10 * 60_000 + 5_000), now));
            Assert.AreEqual("5 phút", MailMarketText.TimeLeft((ulong)(now + 5 * 60_000), now));
            Assert.AreEqual("", MailMarketText.TimeLeft((ulong)(now - 1), now), "hết hạn");

            Assert.AreEqual("Gửi thư cho mania4 kèm 1 món, phí 1.000 Xu?", MailMarketText.SendAsk("mania4", 1), "câu đo ML1");
            Assert.AreEqual("Mua Thú cưng Slime với giá 1.000 Xu?", MailMarketText.BuyAsk("Thú cưng Slime", 1000), "câu đo CT1");
            Assert.AreEqual("Thu hồi Thú cưng Slime về hành trang?", MailMarketText.CancelAsk("Thú cưng Slime"), "câu đo CT1");

            var one = new List<(int, int)> { (0, 1) };
            Assert.AreEqual(MailError.NoRecipient, MailMarketText.CheckSend(" ", "a", one));
            Assert.AreEqual(MailError.NoTitle, MailMarketText.CheckSend("b", "", one));
            Assert.AreEqual(MailError.NoItem, MailMarketText.CheckSend("b", "a", new List<(int, int)>()));
            Assert.AreEqual(MailError.TooMany, MailMarketText.CheckSend("b", "a", Enumerable.Range(0, 7).Select(i => (i, 1)).ToList()));
            Assert.AreEqual(MailError.None, MailMarketText.CheckSend("b", "a", one));
            Assert.AreEqual(MailMarketText.TooMany, MailErrorText.Of(MailError.TooMany));
        }

        // ---- Server thật ----

        sealed class Player : IDisposable
        {
            public readonly NetClient Net;
            public readonly RemoteMail Mail;
            public readonly RemoteMarket Market;
            public readonly RemoteCharacter Character;
            public readonly List<string> Notices = new List<string>();
            public CharacterRecord Record;

            public Player(ServerUri uri)
            {
                Net = new NetClient(uri);
                Mail = new RemoteMail(Net);
                Market = new RemoteMarket(Net);
                Character = new RemoteCharacter(Net);
                Net.Router.On(Opcodes.S2C.Notice, f => Notices.Add(WorldMessages.Notice(f.Payload)));
                Record = NetKit.NewCharacterInGame(Net, new RemoteAuthService(Net, "s1"));
            }

            public ulong Xu => Character.Info?.Xu ?? 0;

            public int Count(uint item) => Character.Bag.Where(b => b.ItemId == item).Sum(b => b.Quantity);

            public void Until(Func<bool> done, string what) => NetKit.Until(Net, done, what);

            public void Dispose() => Net.Dispose();
        }

        sealed class AdminApi : IDisposable
        {
            readonly HttpClient _http = new HttpClient();
            readonly string _base;

            public AdminApi(string baseUri, string user, string password)
            {
                _base = baseUri.TrimEnd('/') + "/api/v1/admin";
                _http.DefaultRequestHeaders.Authorization = NetKit.AdminBearer(baseUri, user, password);
                _http.Timeout = TimeSpan.FromSeconds(10);
            }

            public long PlayerId(string name)
            {
                string body = _http.GetStringAsync(_base + "/players?q=" + Uri.EscapeDataString(name)).GetAwaiter().GetResult();
                // Giữa "id" và "name" có thể có trường khác (gameId), miễn cùng một dòng người chơi.
                Match m = Regex.Match(body, "\"id\"\\s*:\\s*(\\d+)\\s*,[^{}]*?\"name\"\\s*:\\s*\"" + Regex.Escape(name) + "\"");
                Assert.IsTrue(m.Success, $"Không thấy nhân vật {name}: {body}");
                return long.Parse(m.Groups[1].Value);
            }

            /// <summary>Thư quản trị: tiền và món không khoá (bán, gửi được).</summary>
            public void SendMail(long id, string title, ulong xu, uint item, int qty)
            {
                string json = "{\"to\":[" + id + "],\"title\":\"" + title + "\",\"body\":\"Quà thử\",\"xu\":" + xu
                              + ",\"items\":[{\"item\":" + item + ",\"qty\":" + qty + ",\"locked\":false}],\"dedupKey\":\"t-" + Guid.NewGuid().ToString("N") + "\"}";
                HttpResponseMessage r = _http.PostAsync(_base + "/mails", new StringContent(json, Encoding.UTF8, "application/json")).GetAwaiter().GetResult();
                string text = r.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                Assert.IsTrue(r.IsSuccessStatusCode, $"POST /mails {(int)r.StatusCode}: {text}");
            }

            public void Dispose() => _http.Dispose();
        }

        static AdminApi LiveAdmin()
        {
            string uri = Environment.GetEnvironmentVariable("GAME_ADMIN_URI"), user = Environment.GetEnvironmentVariable("GAME_ADMIN_USER"),
                pass = Environment.GetEnvironmentVariable("GAME_ADMIN_PASSWORD");
            if (string.IsNullOrEmpty(uri) || string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
                Assert.Ignore("Chưa đặt GAME_ADMIN_URI, GAME_ADMIN_USER, GAME_ADMIN_PASSWORD: bỏ qua thư, chợ trên server thật");
            return new AdminApi(uri, user, pass);
        }

        /// <summary>Mã vật phẩm mẫu 1 (Bình máu nhỏ, xếp chồng) của data/world.toml.</summary>
        const uint Potion = 1;

        /// <summary>
        /// Hai nhân vật mới: nhận quà quản trị (mở, nhận, nhận hết), gửi thư kèm món cho nhau, Thư đã gửi, Xóa hết chỉ xoá thư không còn
        /// quà; rao bán, người kia mua, người bán nhận thư tiền; gia hạn, thu hồi.
        /// </summary>
        [Test]
        public void Two_players_trade_by_mail_and_market()
        {
            ServerUri uri = NetKit.LiveUri();
            using (AdminApi admin = LiveAdmin())
            using (var a = new Player(uri))
            using (var b = new Player(uri))
            {
                // Quà quản trị: người online nhận MailNew ngay.
                admin.SendMail(admin.PlayerId(a.Record.name), "Vốn thử A", 200_000, Potion, 10);
                admin.SendMail(admin.PlayerId(b.Record.name), "Vốn thử B", 200_000, Potion, 10);
                a.Until(() => a.Mail.TakeArrived().Count > 0, "MailNew của A");
                b.Until(() => b.Mail.TakeArrived().Count > 0, "MailNew của B");
                a.Until(() => a.Mail.Unread, "MailUnread của A");

                Assert.IsTrue(a.Mail.RequestList());
                a.Until(() => a.Mail.Listed, "MailList");
                MailHeader gift = a.Mail.Mails.First(m => m.Title == "Vốn thử A");
                Assert.IsTrue(gift.Claimable);
                Assert.IsTrue(a.Mail.Open(gift.Id));
                a.Until(() => a.Mail.Content(gift.Id) != null, "MailContent");
                MailContent content = a.Mail.Content(gift.Id);
                Assert.AreEqual(200_000ul, content.Xu);
                Assert.AreEqual((Potion, 10, false), (content.Items[0].ItemId, content.Items[0].Quantity, content.Items[0].Locked));
                Assert.IsTrue(a.Mail.Find(gift.Id).Read);

                // Xoá thư còn quà: server từ chối, thư còn nguyên.
                Assert.IsTrue(a.Mail.Delete(gift.Id));
                a.Until(() => a.Notices.Any(n => n.Contains("còn quà")), "Notice thư còn quà");
                Assert.IsNotNull(a.Mail.Find(gift.Id));

                Assert.IsTrue(a.Mail.Claim(gift.Id));
                a.Until(() => a.Mail.Find(gift.Id).Claimed && a.Xu >= 200_000 && a.Count(Potion) == 10, "MailClaimed, tiền, túi của A");
                Assert.IsTrue(b.Mail.ClaimAll());
                b.Until(() => b.Xu >= 200_000 && b.Count(Potion) == 10, "Nhận hết của B");

                // A gửi thư kèm 3 bình cho B (phí 1.000 Xu).
                ulong xuA = a.Xu;
                ItemRow potionA = a.Character.Bag.First(r => r.ItemId == Potion);
                Assert.IsTrue(a.Mail.Send(b.Record.name.ToUpperInvariant(), "Gửi bình", "Tặng bạn", new List<(int, int)> { (potionA.Slot, 3) }));
                List<(bool sent, string text)> results = null;
                a.Until(() => (results = a.Mail.TakeSendResults()).Count > 0, "MailSendResult");
                Assert.AreEqual((true, "Đã gửi thư cho " + b.Record.name), results[0]);
                a.Until(() => a.Xu == xuA - 1000 && a.Count(Potion) == 7, "phí và túi của A");
                MailHeader fromA = null;
                b.Until(() => (fromA = b.Mail.TakeArrived().FirstOrDefault()) != null, "MailNew của B");
                Assert.AreEqual((a.Record.name, "Gửi bình"), (fromA.Sender, fromA.Title));
                Assert.IsTrue(a.Mail.RequestSent());
                a.Until(() => a.Mail.Sent != null && a.Mail.Sent.Count == 1, "MailSentList");
                Assert.AreEqual((b.Record.name, SentMail.Waiting, 3), (a.Mail.Sent[0].To, a.Mail.Sent[0].Status, a.Mail.Sent[0].Items[0].Quantity));
                Assert.IsTrue(b.Mail.Claim(fromA.Id));
                b.Until(() => b.Count(Potion) == 13, "B nhận 3 bình");
                Assert.IsTrue(a.Mail.RequestSent());
                a.Until(() => a.Mail.Sent[0].Status == SentMail.Received, "ĐÃ NHẬN");

                // Xóa hết của B: thư đã nhận đi, thư còn quà ở lại.
                admin.SendMail(admin.PlayerId(b.Record.name), "Chưa nhận", 1, Potion, 1);
                b.Until(() => b.Mail.Mails.Any(m => m.Title == "Chưa nhận"), "thư còn quà");
                Assert.IsTrue(b.Mail.DeleteSpent());
                b.Until(() => b.Mail.Mails.All(m => m.Claimable) && b.Mail.Mails.Count == 1, "Xóa hết chỉ xoá thư đã nhận");
                Assert.AreEqual("Chưa nhận", b.Mail.Mails[0].Title);

                // Chợ: A rao 2 bình giá 5.000, B mua.
                Assert.IsTrue(a.Market.Open());
                a.Until(() => a.Market.Info != null, "MarketInfo");
                Assert.AreEqual(9, a.Market.Info.Categories.Count);
                potionA = a.Character.Bag.First(r => r.ItemId == Potion);
                xuA = a.Xu;
                Assert.IsTrue(a.Market.Sell(potionA.Slot, 2, 5000));
                a.Until(() => a.Market.Mine != null && a.Market.Mine.Rows.Count == 1, "Đang bán của A");
                MarketListing listing = a.Market.Mine.Rows[0];
                Assert.AreEqual((Potion, 2, 5000ul), (listing.ItemId, listing.Quantity, listing.Price));
                a.Until(() => a.Xu == xuA - 1000 && a.Count(Potion) == 5, "phí đăng bán");
                Assert.IsTrue(a.Notices.Contains("Rao bán vật phẩm thành công"));

                MarketListing seen = null;
                int seenCategory = -1;
                for (int cat = 0; cat < 9 && seen == null; cat++)
                {
                    Assert.IsTrue(b.Market.RequestPage(cat, 1));
                    int want = cat;
                    b.Until(() => b.Market.Browse != null && b.Market.Browse.Category == want, "MarketPage mục " + cat);
                    seen = b.Market.Browse.Rows.FirstOrDefault(l => l.Id == listing.Id);
                    if (seen != null) seenCategory = cat;
                }
                Assert.IsNotNull(seen, "B thấy món A rao");
                ulong xuB = b.Xu;
                Assert.IsTrue(b.Market.Buy(listing.Id));
                b.Until(() => b.Market.TakeSaid().Contains(RemoteMarket.BoughtText), "MarketBought");
                b.Until(() => b.Xu == xuB - 5000 && b.Count(Potion) == 15, "tiền và túi của B");
                MailHeader proceeds = null;
                a.Until(() => (proceeds = a.Mail.TakeArrived().FirstOrDefault()) != null, "thư tiền bán được của A");
                Assert.IsTrue(a.Mail.Open(proceeds.Id));
                a.Until(() => a.Mail.Content(proceeds.Id) != null, "nội dung thư tiền");
                Assert.AreEqual(4750ul, a.Mail.Content(proceeds.Id).Xu, "5.000 trừ phí chợ 5%");

                // Gia hạn, thu hồi.
                potionA = a.Character.Bag.First(r => r.ItemId == Potion);
                Assert.IsTrue(a.Market.Sell(potionA.Slot, 1, 3000));
                // Đang bán của A còn dòng đã bán tới khi xin lại; MarketListed tự xin lại trang 1.
                a.Until(() => a.Market.Mine.Rows.Count == 1 && a.Market.Mine.Rows[0].Price == 3000, "món thứ hai");
                MarketListing second = a.Market.Mine.Rows[0];
                Assert.IsTrue(a.Market.Extend(second.Id));
                a.Until(() => a.Notices.Contains("Gia hạn vật phẩm thành công"), "Gia hạn");
                a.Until(() => a.Market.Mine.Rows.Count == 1 && a.Market.Mine.Rows[0].ExpiresAt > second.ExpiresAt, "hạn mới");
                int before = a.Count(Potion);
                Assert.IsTrue(a.Market.Cancel(second.Id));
                a.Until(() => a.Market.Mine.Rows.Count == 0 && a.Count(Potion) == before + 1, "Thu hồi");

                // Tìm theo tên, xếp theo giá mỗi cái (MarketSearch 96; game gốc không có, yêu cầu người dùng 03/12).
                // Giá mỗi cái: 1 bình 9.000; 2 bình 6.000 → 3.000; 1 bình 4.000.
                var lots = new List<(int qty, ulong price)> { (1, 9000), (2, 6000), (1, 4000) };
                foreach ((int qty, ulong price) in lots)
                {
                    int had = a.Market.Mine.Rows.Count;
                    potionA = a.Character.Bag.First(r => r.ItemId == Potion);
                    Assert.IsTrue(a.Market.Sell(potionA.Slot, qty, price));
                    a.Until(() => a.Market.Mine.Rows.Count == had + 1, "rao bán lô " + price);
                }
                ulong[] newest = a.Market.Mine.Rows.Select(l => l.Id).ToArray();
                ulong IdOf(ulong price) => a.Market.Mine.Rows.First(l => l.Price == price).Id;
                ulong p9 = IdOf(9000), p6 = IdOf(6000), p4 = IdOf(4000);
                CollectionAssert.AreEqual(new[] { p4, p6, p9 }, newest, "Đang bán: mới đăng trước");

                Assert.IsTrue(a.Market.Search(MarketMessages.Mine, 1, MarketMessages.SortPriceUp, " BINH mau "));
                a.Until(() => a.Market.Mine.Rows.Select(l => l.Id).SequenceEqual(new[] { p6, p4, p9 }), "Giá tăng theo giá mỗi cái");
                Assert.IsTrue(a.Market.Search(MarketMessages.Mine, 1, MarketMessages.SortPriceDown, ""));
                a.Until(() => a.Market.Mine.Rows.Select(l => l.Id).SequenceEqual(new[] { p9, p4, p6 }), "Giá giảm");
                Assert.IsTrue(a.Market.Search(MarketMessages.Mine, 1, MarketMessages.SortNewest, "kiếm"));
                a.Until(() => a.Market.Mine.Rows.Count == 0, "không món nào khớp \"kiếm\"");

                // B tìm trong mục của bình: chỉ món có tên khớp, ba lô của A theo giá mỗi cái giảm dần.
                Assert.IsTrue(b.Market.Search(seenCategory, 1, MarketMessages.SortPriceDown, "bình máu"));
                b.Until(() => b.Market.Browse != null && b.Market.Browse.Rows.Any(l => l.Id == p9), "MarketSearch của B");
                Assert.IsTrue(b.Market.Browse.Rows.All(l => MailMarketText.NameMatches(l.Name, "binh mau")), "chỉ món khớp tên");
                CollectionAssert.AreEqual(new[] { p9, p4, p6 }, b.Market.Browse.Rows.Select(l => l.Id).Where(id => id == p9 || id == p4 || id == p6).ToArray());
                Assert.IsTrue(a.Net.Connected && b.Net.Connected);
            }
        }
    }
}
