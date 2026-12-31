using System.Collections.Generic;
using System.Linq;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Mail;
using Games.Core.Map;
using Games.Core.Market;
using Games.Core.Net;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Hòm thư và Chợ trời (bước 6): <see cref="RemoteMailMarket"/> đổ gói server vào <see cref="HudState"/> và biến việc của cửa sổ
    /// thành gói; <see cref="OfflineMailMarket"/> giữ chế độ Offline chạy trên dữ liệu giả.
    /// </summary>
    public class HudMailMarketTests
    {
        const long Now = 1_764_000_100_000;

        /// <summary>
        /// Nút của Ngọc Nga trong menu server gửi (world.toml: "Bán\nvật phẩm" hai dòng): mở Chợ trời ở đúng tab, không gửi NpcChoose, không treo
        /// hộp chờ; nút khác (Kho đồ) vẫn gửi server.
        /// </summary>
        [Test]
        public void Npc_market_rows_open_the_window_at_their_tab()
        {
            TextAsset offline = Resources.Load<TextAsset>(Games.UI.Specs.WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * Games.UI.Specs.HudStageSpec.Scale;
                MapEntityLayer e = new MapView(rt, MapPacket.Read(offline.bytes), null, null, null).Entities;
                var tabs = new List<int>();
                var sent = new List<byte>();
                e.ChooseOverride = (npc, row) =>
                {
                    sent.Add(row);
                    return false;
                };
                WorldMailMarket.AttachMenu(e, tabs.Add);
                string[] labels = { "Chợ trời", "Bán\nvật phẩm", "Đang bán", "Kho đồ" };
                var rows = labels.Select((l, i) => new NpcRow((byte)i, l)).ToArray();
                for (byte i = 0; i < rows.Length; i++)
                {
                    e.ShowSay(104, "Chủ Chợ Ngọc Nga", "Xin chào.", rows);
                    e.Dialog.Pick(i);
                    Assert.IsFalse(e.Dialog.Open, labels[i]);
                    Assert.IsNull(UiWait.Current, labels[i]);
                }
                CollectionAssert.AreEqual(new[] { 0, 1, 2 }, tabs, "Mua, Bán, Đang bán");
                CollectionAssert.AreEqual(new byte[] { 3 }, sent, "chỉ Kho đồ là việc của server");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        sealed class Rig
        {
            public readonly PacketRouter Router = new PacketRouter();
            public readonly List<(int op, byte[] payload)> Sent = new List<(int, byte[])>();
            public readonly RemoteMailMarket Source;
            public int Changes;

            public Rig()
            {
                System.Func<int, byte[], bool> send = (op, p) =>
                {
                    Sent.Add((op, p));
                    return true;
                };
                Source = new RemoteMailMarket(new RemoteMail(Router, send), new RemoteMarket(Router, send), new RemoteCharacter(Router, send))
                {
                    Now = () => Now,
                };
                Source.Changed += () => Changes++;
            }

            public void Push(int op, byte[] payload) => Router.Dispatch(new Frame(op, payload));
        }

        static MailHeader Header(ulong id, string title, bool gift, bool claimed, ulong sentAt) => new MailHeader
        {
            Id = id, Title = title, Sender = "Hệ Thống", HasGift = gift, Claimed = claimed, SentAt = sentAt,
        };

        static HudState MockState()
        {
            var s = new HudState();
            s.Mail.Inbox.Add(new MailState.Mail { Title = "Thư giả", Gift = true });
            s.Market.Items.Add(new MarketState.MarketItem { ItemId = 286, Name = "Món giả", Price = 100 });
            s.Market.Categories.Add(new MarketState.MarketCategory { Id = 0, Name = "Vũ Khí" });
            s.Mail.Dot = true;
            return s;
        }

        [Test]
        public void Server_mail_and_market_replace_the_mock_data()
        {
            var rig = new Rig();
            HudState s = MockState();
            rig.Source.Apply(s);
            Assert.IsEmpty(s.Mail.Inbox, "chưa có MailList: không hiện thư giả");
            Assert.IsFalse(s.Mail.Dot);
            Assert.IsEmpty(s.Market.Categories, "chưa mở chợ: không hiện mục, món giả");
            Assert.IsEmpty(s.Market.Items);
            Assert.AreEqual(-1, s.Market.ListFee);

            rig.Push(Opcodes.S2C.MailList, MailMessages.MailList(new[]
            {
                Header(7, "Quà Bạch Hổ", true, false, Now - 7 * 60_000), Header(5, "Bảo trì", false, false, Now - 30 * 3_600_000),
            }));
            var content = new MailContent { Id = 7, Title = "Quà Bạch Hổ", Body = "Cảm ơn", Sender = "Hệ Thống", Xu = 1000, Kim = 70 };
            content.Items.Add(new MailItem { ItemId = 10002, Name = "Búa", Quantity = 3, Locked = true });
            rig.Push(Opcodes.S2C.MailContent, MailMessages.MailContent(content));
            rig.Push(Opcodes.S2C.MailUnread, MailMessages.Unread(true));
            var sent = new SentMail { Id = 9, To = "Bạn", Title = "Gửi đá", Body = "", SentAt = Now - 30_000, Status = SentMail.Received };
            sent.Items.Add(new MailItem { ItemId = 415, Name = "Đá cấp 5", Quantity = 2 });
            rig.Push(Opcodes.S2C.MailSentList, MailMessages.SentList(new[] { sent }));
            Assert.Greater(rig.Changes, 0);
            rig.Source.Apply(s);

            Assert.AreEqual(2, s.Mail.Inbox.Count);
            MailState.Mail gift = s.Mail.Inbox[0];
            Assert.AreEqual((7ul, "Quà Bạch Hổ", "7 phút trước", true, true, false), (gift.Id, gift.Title, gift.Time, gift.Read, gift.Gift, gift.Claimed));
            Assert.IsTrue(gift.Claimable);
            Assert.AreEqual("Hôm qua", s.Mail.Inbox[1].Time);
            Assert.IsTrue(s.Mail.Dot);
            Assert.IsFalse(s.Mail.Extras.ContainsKey(s.Mail.Inbox[1]), "thư chưa mở: chưa có nội dung (cửa sổ hiện Đang tải)");
            MailState.MailExtra extra = s.Mail.Extras[gift];
            Assert.AreEqual("Cảm ơn", extra.Body);
            CollectionAssert.AreEqual(new[] { RemoteMailMarket.XuItem, RemoteMailMarket.KimItem, 2 }, extra.Items.Select(i => i.ItemId).ToArray(),
                "tiền thành vật phẩm #40 (Xu), #42 (Kim); mã 10002 của server là mã 2 của game");
            Assert.AreEqual((1000, 70, 3, true), (extra.Items[0].Quantity, extra.Items[1].Quantity, extra.Items[2].Quantity, extra.Items[2].Locked));
            Assert.AreEqual(1, s.Mail.Sent.Count);
            Assert.AreEqual(("Bạn", "Gửi đá", true, "Vừa xong"), (s.Mail.Sent[0].To, s.Mail.Sent[0].Title, s.Mail.Sent[0].Received, s.Mail.Sent[0].Time));

            // Thư đang chọn giữ nguyên đối tượng khi gói mới về.
            s.Mail.Selected = gift;
            rig.Push(Opcodes.S2C.MailClaimed, MailMessages.Result(7, true));
            rig.Source.Apply(s);
            Assert.AreSame(gift, s.Mail.Selected);
            Assert.IsTrue(gift.Claimed);
            rig.Push(Opcodes.S2C.MailDeleted, MailMessages.Result(7, true));
            rig.Source.Apply(s);
            Assert.IsNull(s.Mail.Selected, "thư đã xoá thì bỏ chọn");

            var info = new MarketInfo
            {
                Rules = "Phí đăng bán 1.000 Xu", Fee = 1000, Hours = 24, FeePercent = 5, MinPrice = 1000, MaxPrice = 100_000_000, MaxListings = 20,
                KimEnabled = true, KimMinPrice = 1, KimMaxPrice = 100_000, KimFeePercent = 7,
            };
            info.Categories.Add((0, "Vũ Khí", 4));
            info.Categories.Add((8, "Vật Dụng", 2));
            rig.Push(Opcodes.S2C.MarketInfo, MarketMessages.Info(info));
            var page = new MarketPageData { Category = 8, Name = "Vật Dụng", Pages = 3, Page = 2 };
            page.Rows.Add(new MarketListing
            {
                Id = 501, ItemId = 10001, Name = "Trứng", Seller = "NguoiA", Quantity = 5, Price = 5000, ExpiresAt = (ulong)(Now + 23 * 3_600_000 + 10 * 60_000),
            });
            rig.Push(Opcodes.S2C.MarketPage, MarketMessages.PageData(page));
            var mine = new MarketPageData { Category = MarketMessages.Mine, Name = "Đang bán", Pages = 1, Page = 1 };
            mine.Rows.Add(new MarketListing { Id = 502, ItemId = 1, Name = "Bình máu nhỏ", Seller = "Tôi", Price = 200, Currency = MarketCurrency.Kim, ExpiresAt = (ulong)(Now - 1) });
            rig.Push(Opcodes.S2C.MarketPage, MarketMessages.PageData(mine));
            rig.Source.Apply(s);

            Assert.AreEqual(new[] { "Vũ Khí", "Vật Dụng" }, s.Market.Categories.Select(c => c.Name).ToArray());
            Assert.AreEqual((1, 2, 3), (s.Market.CategoryIndex, s.Market.Page, s.Market.Pages), "mục 8 là chip thứ 2");
            Assert.AreEqual((1000L, 24, "Phí đăng bán 1.000 Xu"), (s.Market.ListFee, s.Market.ListHours, s.Market.SellNote));
            MarketState.MarketItem it = s.Market.Items.Single();
            Assert.AreEqual((501ul, 1, 5000L, 5, "NguoiA", "23 giờ 10 phút"), (it.Id, it.ItemId, it.Price, it.Quantity, it.Seller, it.TimeLeft));
            MarketState.MarketItem own = s.Market.Selling.Single();
            Assert.AreEqual((502ul, ""), (own.Id, own.TimeLeft), "hết hạn: cửa sổ hiện \"Hết hạn, sẽ về hộp thư\"");
            Assert.AreEqual((MarketCurrency.Xu, MarketCurrency.Kim, 200L), (it.Currency, own.Currency, own.Price), "tiền của từng tin");
            Assert.AreEqual((1000L, 100_000_000L, 5), (s.Market.MinPrice, s.Market.MaxPrice, s.Market.FeePercent));
            Assert.AreEqual((true, 1L, 100_000L, 7), (s.Market.KimEnabled, s.Market.KimMinPrice, s.Market.KimMaxPrice, s.Market.KimFeePercent));
            s.Market.SellCurrency = MarketCurrency.Kim;
            info.KimEnabled = false;
            rig.Push(Opcodes.S2C.MarketInfo, MarketMessages.Info(info));
            rig.Source.Apply(s);
            Assert.AreEqual((false, MarketCurrency.Xu), (s.Market.KimEnabled, s.Market.SellCurrency), "server tắt Kim: hộp Đăng bán về Xu");
            Assert.AreEqual(ServerItemIds.ServerOnlyBase + 1, own.ItemId, "đồ mẫu 1 của server");
        }

        /// <summary>Giá của server là u64 (admin <c>price_max</c> tới 1e12): dòng chợ giữ nguyên, không kẹp ở int.MaxValue.</summary>
        [Test]
        public void Market_price_above_int_range_is_kept()
        {
            const ulong big = 1_000_000_000_000ul;
            MarketState.MarketItem it = RemoteMailMarket.Item(new MarketListing { Id = 9, ItemId = 1, Name = "Bình máu nhỏ", Seller = "A", Quantity = 3, Price = big }, Now);
            Assert.AreEqual((long)big, it.Price);
            Assert.AreEqual(333_333_333_333L, MailMarketText.UnitPrice(it.Price, it.Quantity));
            StringAssert.Contains(MailMarketText.Money((long)big), MailMarketText.BuyAsk(it.Name, it.Price));
            Assert.AreEqual(long.MaxValue, RemoteMailMarket.Item(new MarketListing { Id = 10, ItemId = 1, Name = "x", Price = ulong.MaxValue }, Now).Price,
                "quá long: kẹp ở long.MaxValue");
        }

        /// <summary>
        /// Rao bán so ô túi lúc bấm với món đã chọn lúc mở hộp (chợ không vẽ lại khi hộp mở): Online gói túi dựng lại ItemStack nên món y hệt
        /// vẫn bán được; ô thành món khác, cấp cộng khác, chỉ số khác hay còn ít hơn số muốn bán thì không gửi MarketSell.
        /// </summary>
        [Test]
        public void Sell_checks_the_slot_still_holds_the_chosen_item()
        {
            ItemStack Sword(int plus = 3) => new ItemStack { ItemId = 286, Plus = plus, Quality = Games.Core.Common.Quality.Rare, Element = 2 }.Stat(5, 120).Stat(8, 4);
            ItemStack chosen = Sword().Clone();
            Assert.IsTrue(MarketWindow.SameSellItem(chosen, Sword(), 1), "gói túi mới, cùng món: được");
            Assert.IsFalse(MarketWindow.SameSellItem(chosen, null, 1), "ô trống");
            Assert.IsFalse(MarketWindow.SameSellItem(chosen, new ItemStack { ItemId = 1, Quantity = 50 }, 1), "ô thành món khác");
            Assert.IsFalse(MarketWindow.SameSellItem(chosen, Sword(12), 1), "cùng mã, khác cấp cộng");
            Assert.IsFalse(MarketWindow.SameSellItem(chosen, Sword().Stat(9, 30), 1), "khác chỉ số");
            ItemStack other = Sword();
            other.Stats[0] = new KeyValuePair<int, int>(5, 999);
            Assert.IsFalse(MarketWindow.SameSellItem(chosen, other, 1));
            ItemStack gemmed = Sword().Clone();
            gemmed.Holes = 3;
            gemmed.Gems.Add(new GemSocket(GemKind.Power, 2));
            ItemStack same = gemmed.Clone();
            same.Gems.Add(GemSocket.Empty);
            Assert.IsTrue(MarketWindow.SameSellItem(gemmed, same, 1), "cùng đá, thêm lỗ trống ở cuối danh sách");
            Assert.IsFalse(MarketWindow.SameSellItem(gemmed, Sword(), 1), "khác lỗ và đá");

            var potions = new ItemStack { ItemId = 1, Quantity = 10 };
            ItemStack pick = potions.Clone();
            Assert.IsTrue(MarketWindow.SameSellItem(pick, new ItemStack { ItemId = 1, Quantity = 4 }, 4), "chồng vơi nhưng còn đủ");
            Assert.IsFalse(MarketWindow.SameSellItem(pick, new ItemStack { ItemId = 1, Quantity = 3 }, 4), "còn ít hơn số muốn bán");
        }

        [Test]
        public void Window_actions_become_packets()
        {
            var rig = new Rig();
            HudState s = MockState();
            rig.Source.Apply(s);
            var mail = new MailState.Mail { Id = 7, Gift = true };
            Assert.IsNull(rig.Source.Open(s, new MailState.Mail()), "thư không có mã server: không gửi");
            Assert.IsEmpty(rig.Sent);

            rig.Source.ListOpened(s);
            Assert.AreEqual("", rig.Source.Open(s, mail));
            Assert.AreEqual("", rig.Source.Claim(s, mail));
            Assert.AreEqual("", rig.Source.ClaimAll(s));
            Assert.AreEqual("", rig.Source.Delete(s, mail));
            Assert.AreEqual("", rig.Source.DeleteSpent(s));
            rig.Source.SentOpened(s);
            Assert.AreEqual("", rig.Source.Send(s, "Bạn", "Chủ đề", "", new List<(int, int)> { (3, 2) }));
            CollectionAssert.AreEqual(new[]
            {
                Opcodes.C2S.MailList, Opcodes.C2S.MailOpen, Opcodes.C2S.MailClaim, Opcodes.C2S.MailClaimAll, Opcodes.C2S.MailDelete,
                Opcodes.C2S.MailDeleteSpent, Opcodes.C2S.MailSentList, Opcodes.C2S.MailSend,
            }, rig.Sent.Select(x => x.op).ToArray());
            Assert.IsFalse(rig.Sent.Any(x => x.op == Opcodes.C2S.MailDeleteSpent && x.payload.Length > 0));
            CollectionAssert.AreEqual(MailMessages.MailSend("Bạn", "Chủ đề", "", new List<(int, int)> { (3, 2) }), rig.Sent[7].payload);

            rig.Sent.Clear();
            s.Market.Categories.Clear();
            s.Market.Categories.Add(new MarketState.MarketCategory { Id = 0, Name = "Vũ Khí" });
            s.Market.Categories.Add(new MarketState.MarketCategory { Id = 8, Name = "Vật Dụng" });
            rig.Source.Opened(s, 0, true);
            rig.Source.Opened(s, 1, false);
            rig.Source.Opened(s, 2, false);
            Assert.AreEqual("", rig.Source.Page(s, 1, 2));
            Assert.AreEqual(1, s.Market.CategoryIndex, "chip sáng ngay");
            Assert.AreEqual("", rig.Source.SellingPage(s, 3));
            Assert.AreEqual("", rig.Source.Sell(s, 4, 2, 5000, MarketCurrency.Xu));
            Assert.IsNull(rig.Source.Sell(s, 4, 2, 5000, 1), "mã tiền không phải Xu hay Kim: không gửi");
            var listing = new MarketState.MarketItem { Id = 501 };
            Assert.AreEqual("", rig.Source.Buy(s, listing));
            Assert.AreEqual("", rig.Source.Cancel(s, listing));
            Assert.AreEqual("", rig.Source.Extend(s, listing));
            Assert.IsNull(rig.Source.Buy(s, new MarketState.MarketItem()), "món giả: không gửi");
            CollectionAssert.AreEqual(new[]
            {
                Opcodes.C2S.MarketOpen, Opcodes.C2S.MarketPage, Opcodes.C2S.MarketPage, Opcodes.C2S.MarketPage, Opcodes.C2S.MarketPage,
                Opcodes.C2S.MarketSell, Opcodes.C2S.MarketBuy, Opcodes.C2S.MarketCancel, Opcodes.C2S.MarketExtend,
            }, rig.Sent.Select(x => x.op).ToArray(), "tab Bán không xin trang");
            Assert.AreEqual((0, 1), MarketMessages.PageRequest(rig.Sent[1].payload));
            Assert.AreEqual((MarketMessages.Mine, 1), MarketMessages.PageRequest(rig.Sent[2].payload));
            Assert.AreEqual((8, 2), MarketMessages.PageRequest(rig.Sent[3].payload), "chỉ số chip → mã mục của server");
            Assert.AreEqual((MarketMessages.Mine, 3), MarketMessages.PageRequest(rig.Sent[4].payload));
            Assert.AreEqual((4, 2, 5000ul, MarketCurrency.Xu), MarketMessages.Sell(rig.Sent[5].payload));
            Assert.AreEqual(501ul, MarketMessages.ListingId(rig.Sent[6].payload));
        }

        [Test]
        public void Buy_tab_search_and_sort_become_market_search()
        {
            var rig = new Rig();
            HudState s = MockState();
            rig.Source.Apply(s);
            s.Market.Categories.Clear();
            s.Market.Categories.Add(new MarketState.MarketCategory { Id = 0, Name = "Vũ Khí" });
            s.Market.Categories.Add(new MarketState.MarketCategory { Id = 8, Name = "Vật Dụng" });
            s.Market.Query = " bình ";
            Assert.AreEqual("", rig.Source.Page(s, 1, 1));
            s.Market.Query = "";
            s.Market.Sort = MarketMessages.SortPriceDown;
            rig.Source.Opened(s, 0, false);
            s.Market.Sort = MarketMessages.SortNewest;
            Assert.AreEqual("", rig.Source.Page(s, 1, 2));
            s.Market.CurrencyFilter = MarketCurrency.Xu;
            Assert.AreEqual("", rig.Source.Page(s, 1, 2));
            rig.Source.Opened(s, 0, false);
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.MarketSearch, Opcodes.C2S.MarketSearch, Opcodes.C2S.MarketPage, Opcodes.C2S.MarketSearch, Opcodes.C2S.MarketSearch },
                rig.Sent.Select(x => x.op).ToArray(), "không lọc, không xếp: gói cũ");
            Assert.AreEqual((8, 1, 0, "bình", MarketCurrency.Any), MarketMessages.SearchRequest(rig.Sent[0].payload));
            Assert.AreEqual((8, 1, 2, "", MarketCurrency.Any), MarketMessages.SearchRequest(rig.Sent[1].payload));
            Assert.AreEqual((8, 2), MarketMessages.PageRequest(rig.Sent[2].payload));
            Assert.AreEqual((8, 2, 0, "", MarketCurrency.Xu), MarketMessages.SearchRequest(rig.Sent[3].payload));
            Assert.AreEqual(MarketCurrency.Xu, MarketMessages.SearchRequest(rig.Sent[4].payload).currency, "mở lại tab Mua giữ lọc tiền");
        }

        /// <summary>Lọc tiền trên danh sách giả như server, đi cùng tên và cách xếp; bỏ lọc thì món cũ hiện lại.</summary>
        [Test]
        public void Offline_currency_filter_keeps_only_that_money()
        {
            var s = new HudState();
            MarketState.MarketItem Sale(string name, int price, int currency) =>
                new MarketState.MarketItem { Name = name, Price = price, Quantity = 1, Currency = currency };
            MarketState.MarketItem kim900 = Sale("Kiếm gỗ", 900, MarketCurrency.Kim), xu = Sale("Kiếm sắt", 30_000, MarketCurrency.Xu),
                kim5 = Sale("Bình máu", 5, MarketCurrency.Kim);
            s.Market.Items.AddRange(new[] { kim900, xu, kim5 });
            s.Market.Pages = 3;
            var off = new OfflineMailMarket();
            s.Market.CurrencyFilter = MarketCurrency.Kim;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { kim900, kim5 }, s.Market.Items);
            Assert.AreEqual(1, s.Market.Pages, "số trang theo số món khớp");
            s.Market.Sort = MarketMessages.SortPriceUp;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { kim5, kim900 }, s.Market.Items);
            s.Market.Query = "kiem";
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { kim900 }, s.Market.Items);
            s.Market.CurrencyFilter = MarketCurrency.Xu;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { xu }, s.Market.Items);
            s.Market.Query = "";
            s.Market.Sort = MarketMessages.SortNewest;
            s.Market.CurrencyFilter = MarketCurrency.Any;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { kim900, xu, kim5 }, s.Market.Items);
            Assert.AreEqual(3, s.Market.Pages);
        }

        [Test]
        public void Offline_search_filters_and_sorts_the_mock_list()
        {
            var s = new HudState();
            MarketState.MarketItem Sale(string name, int price, int qty) => new MarketState.MarketItem { Name = name, Price = price, Quantity = qty };
            MarketState.MarketItem go = Sale("Kiếm gỗ", 30_000, 1), sat = Sale("Kiếm sắt", 10_000, 1), binh = Sale("Bình máu nhỏ", 50_000, 10);
            s.Market.Items.AddRange(new[] { go, sat, binh });
            s.Market.Pages = 3;
            var off = new OfflineMailMarket();
            Assert.IsNull(off.Page(s, 0, 1));
            Assert.IsNull(s.Market.OfflineAll, "không lọc, không xếp: giữ nguyên danh sách giả");
            s.Market.Query = "KIEM";
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { go, sat }, s.Market.Items);
            Assert.AreEqual(1, s.Market.Pages, "có lọc: số trang theo số món khớp (như Page::bounds)");
            s.Market.Sort = 1;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { sat, go }, s.Market.Items, "giá tăng");
            s.Market.Query = "";
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { binh, sat, go }, s.Market.Items, "giá mỗi cái: bình 5.000");
            s.Market.Sort = 2;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { go, sat, binh }, s.Market.Items, "giá giảm");
            s.Market.Query = "không có";
            off.Page(s, 0, 1);
            Assert.IsEmpty(s.Market.Items);
            s.Market.Query = "";
            s.Market.Sort = 0;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { go, sat, binh }, s.Market.Items, "bỏ lọc: món cũ hiện lại theo thứ tự giả");
            Assert.AreEqual(3, s.Market.Pages, "bỏ lọc: trả lại số trang của danh sách giả");
            s.Money.Xu = 100_000;
            s.Items.BagOpen = 6;
            off.Buy(s, sat);
            s.Market.Query = "kiếm";
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { go }, s.Market.Items, "món đã mua không hiện lại");
        }

        /// <summary>Xếp theo giá trên danh sách giả như server: tin Xu trước rồi tin Kim, mỗi nhóm theo giá mỗi cái (Kim rẻ hơn vẫn sau Xu).</summary>
        [Test]
        public void Offline_price_sort_puts_xu_before_kim()
        {
            var s = new HudState();
            MarketState.MarketItem Sale(string name, int price, int currency) =>
                new MarketState.MarketItem { Name = name, Price = price, Quantity = 1, Currency = currency };
            MarketState.MarketItem kim5 = Sale("Kiếm Kim", 5, MarketCurrency.Kim), xu30 = Sale("Kiếm gỗ", 30_000, MarketCurrency.Xu),
                kim900 = Sale("Kiếm Kim đắt", 900, MarketCurrency.Kim), xu10 = Sale("Kiếm sắt", 10_000, MarketCurrency.Xu);
            s.Market.Items.AddRange(new[] { kim5, xu30, kim900, xu10 });
            var off = new OfflineMailMarket();
            s.Market.Sort = MarketMessages.SortPriceUp;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { xu10, xu30, kim5, kim900 }, s.Market.Items, "giá tăng: Xu rồi Kim");
            s.Market.Sort = MarketMessages.SortPriceDown;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { xu30, xu10, kim900, kim5 }, s.Market.Items, "giá giảm: vẫn Xu trước");
            s.Market.Sort = MarketMessages.SortNewest;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { kim5, xu30, kim900, xu10 }, s.Market.Items, "mới nhất: thứ tự giả");
        }

        /// <summary>Mua tin Kim trừ Kim (không đụng Xu); thiếu Kim thì câu báo nói Kim.</summary>
        [Test]
        public void Offline_buy_of_a_kim_listing_takes_kim()
        {
            HudState s = OfflineState();
            s.Money.Kim = 150;
            var off = new OfflineMailMarket();
            var dear = new MarketState.MarketItem { ItemId = 286, Name = "Kiếm", Price = 200, Currency = MarketCurrency.Kim };
            s.Market.Items.Add(dear);
            Assert.AreEqual("Không đủ Kim để thực hiện", off.Buy(s, dear));
            Assert.AreEqual((10_000L, 150L), (s.Money.Xu, s.Money.Kim), "không trừ gì");
            var cheap = new MarketState.MarketItem { ItemId = 286, Name = "Kiếm", Price = 120, Currency = MarketCurrency.Kim };
            s.Market.Items.Add(cheap);
            Assert.AreEqual(RemoteMarket.BoughtText, off.Buy(s, cheap));
            Assert.AreEqual((10_000L, 30L), (s.Money.Xu, s.Money.Kim), "trừ Kim, Xu giữ nguyên");
            Assert.AreEqual(286, s.Items.Bag[2].ItemId);
            s.Money.Xu = 10;
            var xu = new MarketState.MarketItem { ItemId = 286, Name = "Kiếm", Price = 20 };
            s.Market.Items.Add(xu);
            Assert.AreEqual("Không đủ Xu để thực hiện", off.Buy(s, xu));
        }

        /// <summary>Hộp Đăng bán: Kim chỉ khi server bật; khoảng giá, số chữ số ô giá, câu báo theo tiền đang chọn.</summary>
        [Test]
        public void Sell_dialog_rules_follow_the_chosen_currency()
        {
            var m = new MarketState { MinPrice = 1000, MaxPrice = 100_000_000, KimMinPrice = 1, KimMaxPrice = 100_000, SellCurrency = MarketCurrency.Kim };
            Assert.AreEqual(MarketCurrency.Xu, MarketWindow.SellCurrencyOf(m), "server tắt Kim: luôn Xu");
            m.KimEnabled = true;
            Assert.AreEqual(MarketCurrency.Kim, MarketWindow.SellCurrencyOf(m));
            Assert.AreEqual((1L, 100_000L), MarketWindow.SellRange(m, MarketCurrency.Kim));
            Assert.AreEqual((1000L, 100_000_000L), MarketWindow.SellRange(m, MarketCurrency.Xu));
            Assert.AreEqual("", MarketWindow.CheckSellPrice(m, MarketCurrency.Kim, 5));
            Assert.AreEqual("Giá bán phải từ 1 tới 100.000 Kim", MarketWindow.CheckSellPrice(m, MarketCurrency.Kim, 100_001));
            Assert.AreEqual("Giá bán phải từ 1.000 tới 100.000.000 Xu", MarketWindow.CheckSellPrice(m, MarketCurrency.Xu, 5));
            Assert.AreEqual("", MarketWindow.CheckSellPrice(new MarketState(), MarketCurrency.Xu, 5), "chưa có luật server: không chặn trên máy");
            Assert.AreEqual((6, 9, 13), (MarketCurrency.Digits(100_000), MarketCurrency.Digits(100_000_000), MarketCurrency.Digits(0)));
            Assert.AreEqual((10L, 9L, 0L), (MarketCurrency.Fee(200, 5), MarketCurrency.Fee(199, 5), MarketCurrency.Fee(19, 5)), "phí làm tròn xuống");
            Assert.AreEqual((Games.UI.Specs.HudCommonSpec.Gold, Games.UI.Specs.HudCommonSpec.Xu), (MarketWindow.CoinOf(MarketCurrency.Kim), MarketWindow.CoinOf(MarketCurrency.Xu)));
            Assert.AreEqual("Mua Kiếm với giá 200 Kim?", MailMarketText.BuyAsk("Kiếm", 200, MarketCurrency.Kim));
            Assert.AreEqual("Đăng bán Kiếm với giá 200 Kim? Phí đăng bán 1.000 Xu.", MailMarketText.SellAsk("Kiếm", 200, 1000, MarketCurrency.Kim));
            Assert.AreEqual("Bán bằng Kim: phí chợ 5%, giá 1 – 100.000 Kim", MailMarketText.KimFeeLine(5, 1, 100_000));
            Assert.AreEqual("Giá bán (Kim)", Games.UI.Specs.HudMarketSpec.SellDialog.Price(MailMarketText.CurrencyName(MarketCurrency.Kim)));
        }

        /// <summary>Chữ đang gõ chỉ áp khi bấm Tìm (hay nút xếp): mũi tên trang, chip mục, Làm mới giữ từ khoá đã áp.</summary>
        [Test]
        public void Typed_text_is_applied_only_by_the_find_button()
        {
            var canvas = new UnityEngine.GameObject("Canvas", typeof(UnityEngine.Canvas), typeof(UnityEngine.RectTransform));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // vẽ lại bằng Object.Destroy báo lỗi trong EditMode
            try
            {
                var root = new UnityEngine.GameObject("Hud", typeof(UnityEngine.RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((UnityEngine.RectTransform)root.transform, null);
                HudState s = hud.State;
                s.Market.Categories.Add(new MarketState.MarketCategory { Id = 0, Name = "Vũ Khí" });
                s.Market.Items.Add(new MarketState.MarketItem { Name = "Kiếm gỗ", Price = 30_000, Quantity = 1 });
                s.Market.Items.Add(new MarketState.MarketItem { Name = "Bình máu nhỏ", Price = 50_000, Quantity = 10 });
                Assert.IsTrue(hud.Open("market"));
                var field = Find(root.transform, "SearchField").GetComponent<UnityEngine.UI.InputField>();
                field.text = "kiem";
                Assert.AreEqual("kiem", s.Market.Draft);
                Assert.AreEqual("", s.Market.Query, "chưa bấm Tìm: chưa lọc");
                Assert.IsNull(hud.Market.Page(s, 0, 1));
                Assert.AreEqual(2, s.Market.Items.Count, "đổi trang, mục không áp chữ đang gõ");
                Find(root.transform, "SearchFind").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                Assert.AreEqual("kiem", s.Market.Query);
                Assert.AreEqual(new[] { "Kiếm gỗ" }, s.Market.Items.Select(i => i.Name).ToArray());
            }
            finally
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        /// <summary>Nút lọc tiền xoay vòng Xu + Kim → Chỉ Xu → Chỉ Kim và lọc ngay danh sách.</summary>
        [Test]
        public void Currency_button_cycles_and_filters()
        {
            var canvas = new UnityEngine.GameObject("Canvas", typeof(UnityEngine.Canvas), typeof(UnityEngine.RectTransform));
            try
            {
                var root = new UnityEngine.GameObject("Hud", typeof(UnityEngine.RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((UnityEngine.RectTransform)root.transform, null);
                HudState s = hud.State;
                s.Market.Categories.Add(new MarketState.MarketCategory { Id = 0, Name = "Vũ Khí" });
                s.Market.Items.Add(new MarketState.MarketItem { Name = "Kiếm gỗ", Price = 30_000, Quantity = 1, Currency = MarketCurrency.Xu });
                s.Market.Items.Add(new MarketState.MarketItem { Name = "Kiếm sắt", Price = 5, Quantity = 1, Currency = MarketCurrency.Kim });
                foreach ((string label, int filter, string[] shown) in new[]
                         {
                             ("Xu + Kim", MarketCurrency.Any, new[] { "Kiếm gỗ", "Kiếm sắt" }), ("Chỉ Xu", MarketCurrency.Xu, new[] { "Kiếm gỗ" }),
                             ("Chỉ Kim", MarketCurrency.Kim, new[] { "Kiếm sắt" }), ("Xu + Kim", MarketCurrency.Any, new[] { "Kiếm gỗ", "Kiếm sắt" }),
                         })
                {
                    UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // vẽ lại bằng Object.Destroy báo lỗi trong EditMode
                    foreach (UnityEngine.Transform old in root.GetComponentsInChildren<UnityEngine.Transform>(true).Where(t => t != null && t.name == "Market").ToArray())
                        UnityEngine.Object.DestroyImmediate(old.gameObject);
                    Assert.IsTrue(hud.Open("market"));
                    UnityEngine.Transform button = Find(root.transform, "SearchCurrency");
                    Assert.AreEqual(filter, s.Market.CurrencyFilter);
                    Assert.AreEqual(label, button.GetComponentInChildren<UnityEngine.UI.Text>().text);
                    CollectionAssert.AreEqual(shown, s.Market.Items.Select(i => i.Name).ToArray());
                    button.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                }
            }
            finally
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        static UnityEngine.Transform Find(UnityEngine.Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (UnityEngine.Transform c in t)
                if (Find(c, name) is UnityEngine.Transform f)
                    return f;
            return null;
        }

        [Test]
        public void Search_row_sits_right_of_the_tabs_inside_the_list_width()
        {
            float tabsEnd = Games.UI.Specs.HudMarketSpec.TabX + Games.UI.Specs.HudMarketSpec.TabStep * 2 + Games.UI.Specs.HudMarketSpec.TabW[2];
            var field = Games.UI.Specs.HudMarketSpec.Search.Field;
            var find = Games.UI.Specs.HudMarketSpec.Search.Find;
            var sort = Games.UI.Specs.HudMarketSpec.Search.Sort;
            Assert.Less(tabsEnd, field.x, "không chồng tab Đang bán");
            Assert.LessOrEqual(field.xMax, find.x);
            var currency = Games.UI.Specs.HudMarketSpec.Search.Currency;
            Assert.LessOrEqual(find.xMax, currency.x);
            Assert.LessOrEqual(currency.xMax, sort.x);
            Assert.AreEqual(Games.UI.Specs.HudMarketSpec.List.X + Games.UI.Specs.HudMarketSpec.List.W, sort.xMax, "mép phải trùng danh sách");
            Assert.LessOrEqual(field.yMax, Games.UI.Specs.HudMarketSpec.Chips.Row.y, "trên hàng mục");
            Assert.LessOrEqual(Games.UI.Specs.HudMarketSpec.Portrait.SearchField.xMax, Games.UI.Specs.HudMarketSpec.Portrait.SearchFind.x);
            Assert.LessOrEqual(Games.UI.Specs.HudMarketSpec.Portrait.SearchFind.xMax, Games.UI.Specs.HudMarketSpec.Portrait.SearchCurrency.x);
            Assert.LessOrEqual(Games.UI.Specs.HudMarketSpec.Portrait.SearchCurrency.xMax, Games.UI.Specs.HudMarketSpec.Portrait.SearchSort.x);
            Assert.AreEqual(20 + Games.UI.Specs.HudMarketSpec.Portrait.ContentW, Games.UI.Specs.HudMarketSpec.Portrait.SearchSort.xMax, "dọc: mép phải trùng nội dung");
        }

        static HudState OfflineState()
        {
            var s = new HudState { Items = { BagOpen = 6 }, Money = { Xu = 10_000 } };
            s.Items.Bag.AddRange(new[]
            {
                new ItemStack { ItemId = 415, Quantity = 5 }, new ItemStack { ItemId = 416, Quantity = 1, Locked = true }, null,
            });
            s.Mail.Inbox.Add(new MailState.Mail { Title = "Còn quà", Gift = true });
            s.Mail.Inbox.Add(new MailState.Mail { Title = "Đã nhận", Gift = true, Claimed = true, Read = true });
            s.Mail.Inbox.Add(new MailState.Mail { Title = "Không quà", Read = true });
            s.Mail.Inbox.Add(new MailState.Mail { Title = "Hết hạn", Gift = true, Expired = true, Read = true });
            return s;
        }

        [Test]
        public void Offline_delete_never_drops_gifts()
        {
            HudState s = OfflineState();
            var off = new OfflineMailMarket();
            Assert.AreEqual(MailMarketText.DeleteGift, off.Delete(s, s.Mail.Inbox[0]));
            Assert.AreEqual(4, s.Mail.Inbox.Count);
            Assert.IsNull(off.Delete(s, s.Mail.Inbox[1]));
            Assert.AreEqual(3, s.Mail.Inbox.Count);
            Assert.AreEqual("Đã xoá 2 thư", off.DeleteSpent(s));
            Assert.AreEqual(new[] { "Còn quà" }, s.Mail.Inbox.Select(m => m.Title).ToArray(), "Xóa hết chỉ xoá thư không còn gì để nhận");
            Assert.IsTrue(s.Mail.Dot);
            Assert.AreEqual("Không có thư nào để xoá (thư còn quà không bị xoá)", off.DeleteSpent(s));
        }

        [Test]
        public void Offline_send_buy_cancel_extend()
        {
            HudState s = OfflineState();
            var off = new OfflineMailMarket();
            Assert.AreEqual(MailMarketText.NoItem, off.Send(s, "Bạn", "Chủ đề", "", new List<(int, int)>()));
            Assert.AreEqual(MailMarketText.LockedItem, off.Send(s, "Bạn", "Chủ đề", "", new List<(int, int)> { (1, 1) }));
            s.Mail.To = "Bạn";
            Assert.AreEqual("Đã gửi thư cho Bạn", off.Send(s, " Bạn ", "Chủ đề", "Nội dung", new List<(int, int)> { (0, 2) }));
            Assert.AreEqual((3, 9000L), (s.Items.Bag[0].Quantity, s.Money.Xu), "trừ món và 1.000 Xu");
            Assert.AreEqual(("Bạn", 2), (s.Mail.Sent[0].To, s.Mail.Sent[0].Items[0].Quantity));
            Assert.AreEqual("", s.Mail.To, "gửi được thì xoá ô");

            var sale = new MarketState.MarketItem { ItemId = 286, Name = "Kiếm", Price = 4000, Plus = 3 };
            s.Market.Items.Add(sale);
            Assert.AreEqual(RemoteMarket.BoughtText, off.Buy(s, sale));
            Assert.AreEqual((5000L, 286, 3), (s.Money.Xu, s.Items.Bag[2].ItemId, s.Items.Bag[2].Plus));
            Assert.IsEmpty(s.Market.Items);
            Assert.AreEqual("Vật phẩm không còn trên chợ", off.Buy(s, sale));

            var own = new MarketState.MarketItem { ItemId = 417, Name = "Đá cấp 7", Price = 2000, Quantity = 4 };
            s.Market.Selling.Add(own);
            s.Market.ListFee = 1000;
            Assert.AreEqual(MailMarketText.Extended, off.Extend(s, own));
            Assert.AreEqual(4000L, s.Money.Xu);
            Assert.AreEqual("Đã nhận lại vật phẩm Đá cấp 7", off.Cancel(s, own));
            Assert.AreEqual((417, 4), (s.Items.Bag[3].ItemId, s.Items.Bag[3].Quantity));
            Assert.IsEmpty(s.Market.Selling);
        }

        [Test]
        public void Send_bag_lists_only_unlocked_items_with_their_bag_slot()
        {
            HudState s = OfflineState();
            List<int> slots = MailSendWindow.SendableSlots(s);
            CollectionAssert.IsNotEmpty(slots);
            for (int i = 0; i < s.Items.Bag.Count; i++)
                Assert.AreEqual(s.Items.Bag[i] != null && !s.Items.Bag[i].Locked, slots.Contains(i), "ô " + i);
            foreach (ItemStack it in s.Items.Bag)
                if (it != null) it.Locked = true;
            CollectionAssert.IsEmpty(MailSendWindow.SendableSlots(s));
        }

        /// <summary>Tab Bán của Chợ trời chỉ hiện món không khoá (chủ game chọn 18/12), số ô vẫn là ô túi thật.</summary>
        [Test]
        public void Sell_tab_lists_only_unlocked_items_with_their_bag_slot()
        {
            HudState s = OfflineState();
            s.Items.Bag.Clear();
            s.Items.Bag.AddRange(new[] { new ItemStack { ItemId = 1, Locked = true }, null, new ItemStack { ItemId = 2 }, new ItemStack { ItemId = 3 } });
            CollectionAssert.AreEqual(new[] { 2, 3 }, MarketWindow.SellableSlots(s));
            s.Items.Bag[2].Locked = s.Items.Bag[3].Locked = true;
            CollectionAssert.IsEmpty(MarketWindow.SellableSlots(s));
        }

        [Test]
        public void Attachments_follow_the_bag()
        {
            HudState s = OfflineState();
            s.Mail.Attach.AddRange(new[] { (0, 9), (0, 1), (1, 1), (2, 1), (7, 1) });
            List<(int slot, int quantity)> keep = MailSendWindow.Attachments(s);
            CollectionAssert.AreEqual(new[] { (0, 5) }, keep, "số lượng tối đa cả chồng; bỏ ô trùng, món khoá, ô trống");
            CollectionAssert.AreEqual(keep, s.Mail.Attach);

            s.Mail.AttachItem[0] = s.Items.Bag[0].ItemId + 1; // ô 0 đã thành món khác (xếp túi, gói server)
            CollectionAssert.IsEmpty(MailSendWindow.Attachments(s), "ô đổi món thì bỏ, không gửi nhầm");
            CollectionAssert.IsEmpty(s.Mail.AttachItem);
        }
    }
}
