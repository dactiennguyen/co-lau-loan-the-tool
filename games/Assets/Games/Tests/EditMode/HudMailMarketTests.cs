using System.Collections.Generic;
using System.Linq;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Hòm thư và Chợ trời (bước 6): <see cref="RemoteMailMarket"/> đổ gói server vào <see cref="HudState"/> và biến việc của cửa sổ
    /// thành gói; <see cref="OfflineMailMarket"/> giữ chế độ Offline chạy trên dữ liệu giả.
    /// </summary>
    public class HudMailMarketTests
    {
        const long Now = 1_764_000_100_000;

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
            s.Mails.Add(new HudState.Mail { Title = "Thư giả", Gift = true });
            s.MarketItems.Add(new HudState.MarketItem { ItemId = 286, Name = "Món giả", Price = 100 });
            s.MarketCategories.Add(new HudState.MarketCategory { Id = 0, Name = "Vũ Khí" });
            s.MailDot = true;
            return s;
        }

        [Test]
        public void Server_mail_and_market_replace_the_mock_data()
        {
            var rig = new Rig();
            HudState s = MockState();
            rig.Source.Apply(s);
            Assert.IsEmpty(s.Mails, "chưa có MailList: không hiện thư giả");
            Assert.IsFalse(s.MailDot);
            Assert.IsEmpty(s.MarketCategories, "chưa mở chợ: không hiện mục, món giả");
            Assert.IsEmpty(s.MarketItems);
            Assert.AreEqual(-1, s.MarketListFee);

            rig.Push(Opcodes.S2C.MailList, MailMessages.MailList(new[]
            {
                Header(7, "Quà Bạch Hổ", true, false, Now - 7 * 60_000), Header(5, "Bảo trì", false, false, Now - 30 * 3_600_000),
            }));
            var content = new MailContent { Id = 7, Title = "Quà Bạch Hổ", Body = "Cảm ơn", Sender = "Hệ Thống", Xu = 1000, XuLock = 70_000 };
            content.Items.Add(new MailItem { ItemId = 10002, Name = "Búa", Quantity = 3, Locked = true });
            rig.Push(Opcodes.S2C.MailContent, MailMessages.MailContent(content));
            rig.Push(Opcodes.S2C.MailUnread, MailMessages.Unread(true));
            var sent = new SentMail { Id = 9, To = "Bạn", Title = "Gửi đá", Body = "", SentAt = Now - 30_000, Status = SentMail.Received };
            sent.Items.Add(new MailItem { ItemId = 415, Name = "Đá cấp 5", Quantity = 2 });
            rig.Push(Opcodes.S2C.MailSentList, MailMessages.SentList(new[] { sent }));
            Assert.Greater(rig.Changes, 0);
            rig.Source.Apply(s);

            Assert.AreEqual(2, s.Mails.Count);
            HudState.Mail gift = s.Mails[0];
            Assert.AreEqual((7ul, "Quà Bạch Hổ", "7 phút trước", true, true, false), (gift.Id, gift.Title, gift.Time, gift.Read, gift.Gift, gift.Claimed));
            Assert.IsTrue(gift.Claimable);
            Assert.AreEqual("Hôm qua", s.Mails[1].Time);
            Assert.IsTrue(s.MailDot);
            Assert.IsFalse(s.MailExtras.ContainsKey(s.Mails[1]), "thư chưa mở: chưa có nội dung (cửa sổ hiện Đang tải)");
            HudState.MailExtra extra = s.MailExtras[gift];
            Assert.AreEqual("Cảm ơn", extra.Body);
            CollectionAssert.AreEqual(new[] { RemoteMailMarket.XuItem, RemoteMailMarket.XuLockItem, 2 }, extra.Items.Select(i => i.ItemId).ToArray(),
                "tiền thành vật phẩm #40, #41; mã 10002 của server là mã 2 của game");
            Assert.AreEqual((1000, 70_000, 3, true), (extra.Items[0].Quantity, extra.Items[1].Quantity, extra.Items[2].Quantity, extra.Items[2].Locked));
            Assert.AreEqual(1, s.SentMails.Count);
            Assert.AreEqual(("Bạn", "Gửi đá", true, "Vừa xong"), (s.SentMails[0].To, s.SentMails[0].Title, s.SentMails[0].Received, s.SentMails[0].Time));

            // Thư đang chọn giữ nguyên đối tượng khi gói mới về.
            s.MailSelected = gift;
            rig.Push(Opcodes.S2C.MailClaimed, MailMessages.Result(7, true));
            rig.Source.Apply(s);
            Assert.AreSame(gift, s.MailSelected);
            Assert.IsTrue(gift.Claimed);
            rig.Push(Opcodes.S2C.MailDeleted, MailMessages.Result(7, true));
            rig.Source.Apply(s);
            Assert.IsNull(s.MailSelected, "thư đã xoá thì bỏ chọn");

            var info = new MarketInfo { Rules = "Phí đăng bán 1.000 Xu", Fee = 1000, Hours = 24, FeePercent = 5, MinPrice = 1000, MaxPrice = 100_000_000, MaxListings = 20 };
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
            mine.Rows.Add(new MarketListing { Id = 502, ItemId = 1, Name = "Bình máu nhỏ", Seller = "Tôi", Price = 2000, ExpiresAt = (ulong)(Now - 1) });
            rig.Push(Opcodes.S2C.MarketPage, MarketMessages.PageData(mine));
            rig.Source.Apply(s);

            Assert.AreEqual(new[] { "Vũ Khí", "Vật Dụng" }, s.MarketCategories.Select(c => c.Name).ToArray());
            Assert.AreEqual((1, 2, 3), (s.MarketCategoryIndex, s.MarketPage, s.MarketPages), "mục 8 là chip thứ 2");
            Assert.AreEqual((1000L, 24, "Phí đăng bán 1.000 Xu"), (s.MarketListFee, s.MarketListHours, s.MarketSellNote));
            HudState.MarketItem it = s.MarketItems.Single();
            Assert.AreEqual((501ul, 1, 5000, 5, "NguoiA", "23 giờ 10 phút"), (it.Id, it.ItemId, it.Price, it.Quantity, it.Seller, it.TimeLeft));
            HudState.MarketItem own = s.MarketSelling.Single();
            Assert.AreEqual((502ul, ""), (own.Id, own.TimeLeft), "hết hạn: cửa sổ hiện \"Hết hạn, sẽ về hộp thư\"");
            Assert.AreEqual(RemoteWorldSource.ServerOnlyBase + 1, own.ItemId, "đồ mẫu 1 của server");
        }

        [Test]
        public void Window_actions_become_packets()
        {
            var rig = new Rig();
            HudState s = MockState();
            rig.Source.Apply(s);
            var mail = new HudState.Mail { Id = 7, Gift = true };
            Assert.IsNull(rig.Source.Open(s, new HudState.Mail()), "thư không có mã server: không gửi");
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
            s.MarketCategories.Clear();
            s.MarketCategories.Add(new HudState.MarketCategory { Id = 0, Name = "Vũ Khí" });
            s.MarketCategories.Add(new HudState.MarketCategory { Id = 8, Name = "Vật Dụng" });
            rig.Source.Opened(s, 0, true);
            rig.Source.Opened(s, 1, false);
            rig.Source.Opened(s, 2, false);
            Assert.AreEqual("", rig.Source.Page(s, 1, 2));
            Assert.AreEqual(1, s.MarketCategoryIndex, "chip sáng ngay");
            Assert.AreEqual("", rig.Source.SellingPage(s, 3));
            Assert.AreEqual("", rig.Source.Sell(s, 4, 2, 5000));
            var listing = new HudState.MarketItem { Id = 501 };
            Assert.AreEqual("", rig.Source.Buy(s, listing));
            Assert.AreEqual("", rig.Source.Cancel(s, listing));
            Assert.AreEqual("", rig.Source.Extend(s, listing));
            Assert.IsNull(rig.Source.Buy(s, new HudState.MarketItem()), "món giả: không gửi");
            CollectionAssert.AreEqual(new[]
            {
                Opcodes.C2S.MarketOpen, Opcodes.C2S.MarketPage, Opcodes.C2S.MarketPage, Opcodes.C2S.MarketPage, Opcodes.C2S.MarketPage,
                Opcodes.C2S.MarketSell, Opcodes.C2S.MarketBuy, Opcodes.C2S.MarketCancel, Opcodes.C2S.MarketExtend,
            }, rig.Sent.Select(x => x.op).ToArray(), "tab Bán không xin trang");
            Assert.AreEqual((0, 1), MarketMessages.PageRequest(rig.Sent[1].payload));
            Assert.AreEqual((MarketMessages.Mine, 1), MarketMessages.PageRequest(rig.Sent[2].payload));
            Assert.AreEqual((8, 2), MarketMessages.PageRequest(rig.Sent[3].payload), "chỉ số chip → mã mục của server");
            Assert.AreEqual((MarketMessages.Mine, 3), MarketMessages.PageRequest(rig.Sent[4].payload));
            Assert.AreEqual((4, 2, 5000ul), MarketMessages.Sell(rig.Sent[5].payload));
            Assert.AreEqual(501ul, MarketMessages.ListingId(rig.Sent[6].payload));
        }

        [Test]
        public void Buy_tab_search_and_sort_become_market_search()
        {
            var rig = new Rig();
            HudState s = MockState();
            rig.Source.Apply(s);
            s.MarketCategories.Clear();
            s.MarketCategories.Add(new HudState.MarketCategory { Id = 0, Name = "Vũ Khí" });
            s.MarketCategories.Add(new HudState.MarketCategory { Id = 8, Name = "Vật Dụng" });
            s.MarketQuery = " bình ";
            Assert.AreEqual("", rig.Source.Page(s, 1, 1));
            s.MarketQuery = "";
            s.MarketSort = MarketMessages.SortPriceDown;
            rig.Source.Opened(s, 0, false);
            s.MarketSort = MarketMessages.SortNewest;
            Assert.AreEqual("", rig.Source.Page(s, 1, 2));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.MarketSearch, Opcodes.C2S.MarketSearch, Opcodes.C2S.MarketPage },
                rig.Sent.Select(x => x.op).ToArray(), "không lọc, không xếp: gói cũ");
            Assert.AreEqual((8, 1, 0, "bình"), MarketMessages.SearchRequest(rig.Sent[0].payload));
            Assert.AreEqual((8, 1, 2, ""), MarketMessages.SearchRequest(rig.Sent[1].payload));
            Assert.AreEqual((8, 2), MarketMessages.PageRequest(rig.Sent[2].payload));
        }

        [Test]
        public void Offline_search_filters_and_sorts_the_mock_list()
        {
            var s = new HudState();
            HudState.MarketItem Sale(string name, int price, int qty) => new HudState.MarketItem { Name = name, Price = price, Quantity = qty };
            HudState.MarketItem go = Sale("Kiếm gỗ", 30_000, 1), sat = Sale("Kiếm sắt", 10_000, 1), binh = Sale("Bình máu nhỏ", 50_000, 10);
            s.MarketItems.AddRange(new[] { go, sat, binh });
            s.MarketPages = 3;
            OfflineMailMarket off = OfflineMailMarket.Instance;
            Assert.IsNull(off.Page(s, 0, 1));
            Assert.IsNull(s.MarketOfflineAll, "không lọc, không xếp: giữ nguyên danh sách giả");
            s.MarketQuery = "KIEM";
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { go, sat }, s.MarketItems);
            Assert.AreEqual(1, s.MarketPages, "có lọc: số trang theo số món khớp (như Page::bounds)");
            s.MarketSort = 1;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { sat, go }, s.MarketItems, "giá tăng");
            s.MarketQuery = "";
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { binh, sat, go }, s.MarketItems, "giá mỗi cái: bình 5.000");
            s.MarketSort = 2;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { go, sat, binh }, s.MarketItems, "giá giảm");
            s.MarketQuery = "không có";
            off.Page(s, 0, 1);
            Assert.IsEmpty(s.MarketItems);
            s.MarketQuery = "";
            s.MarketSort = 0;
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { go, sat, binh }, s.MarketItems, "bỏ lọc: món cũ hiện lại theo thứ tự giả");
            Assert.AreEqual(3, s.MarketPages, "bỏ lọc: trả lại số trang của danh sách giả");
            s.Xu = 100_000;
            s.BagOpen = 6;
            off.Buy(s, sat);
            s.MarketQuery = "kiếm";
            off.Page(s, 0, 1);
            CollectionAssert.AreEqual(new[] { go }, s.MarketItems, "món đã mua không hiện lại");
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
                s.MarketCategories.Add(new HudState.MarketCategory { Id = 0, Name = "Vũ Khí" });
                s.MarketItems.Add(new HudState.MarketItem { Name = "Kiếm gỗ", Price = 30_000, Quantity = 1 });
                s.MarketItems.Add(new HudState.MarketItem { Name = "Bình máu nhỏ", Price = 50_000, Quantity = 10 });
                Assert.IsTrue(hud.Open("market"));
                var field = Find(root.transform, "SearchField").GetComponent<UnityEngine.UI.InputField>();
                field.text = "kiem";
                Assert.AreEqual("kiem", s.MarketDraft);
                Assert.AreEqual("", s.MarketQuery, "chưa bấm Tìm: chưa lọc");
                Assert.IsNull(hud.Market.Page(s, 0, 1));
                Assert.AreEqual(2, s.MarketItems.Count, "đổi trang, mục không áp chữ đang gõ");
                Find(root.transform, "SearchFind").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                Assert.AreEqual("kiem", s.MarketQuery);
                Assert.AreEqual(new[] { "Kiếm gỗ" }, s.MarketItems.Select(i => i.Name).ToArray());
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
            Assert.LessOrEqual(find.xMax, sort.x);
            Assert.AreEqual(Games.UI.Specs.HudMarketSpec.List.X + Games.UI.Specs.HudMarketSpec.List.W, sort.xMax, "mép phải trùng danh sách");
            Assert.LessOrEqual(field.yMax, Games.UI.Specs.HudMarketSpec.Chips.Row.y, "trên hàng mục");
        }

        static HudState OfflineState()
        {
            var s = new HudState { BagOpen = 6, Xu = 10_000 };
            s.BagItems.AddRange(new[]
            {
                new ItemStack { ItemId = 415, Quantity = 5 }, new ItemStack { ItemId = 416, Quantity = 1, Locked = true }, null,
            });
            s.Mails.Add(new HudState.Mail { Title = "Còn quà", Gift = true });
            s.Mails.Add(new HudState.Mail { Title = "Đã nhận", Gift = true, Claimed = true, Read = true });
            s.Mails.Add(new HudState.Mail { Title = "Không quà", Read = true });
            s.Mails.Add(new HudState.Mail { Title = "Hết hạn", Gift = true, Expired = true, Read = true });
            return s;
        }

        [Test]
        public void Offline_delete_never_drops_gifts()
        {
            HudState s = OfflineState();
            OfflineMailMarket off = OfflineMailMarket.Instance;
            Assert.AreEqual(MailMarketText.DeleteGift, off.Delete(s, s.Mails[0]));
            Assert.AreEqual(4, s.Mails.Count);
            Assert.IsNull(off.Delete(s, s.Mails[1]));
            Assert.AreEqual(3, s.Mails.Count);
            Assert.AreEqual("Đã xoá 2 thư", off.DeleteSpent(s));
            Assert.AreEqual(new[] { "Còn quà" }, s.Mails.Select(m => m.Title).ToArray(), "Xóa hết chỉ xoá thư không còn gì để nhận");
            Assert.IsTrue(s.MailDot);
            Assert.AreEqual("Không có thư nào để xoá (thư còn quà không bị xoá)", off.DeleteSpent(s));
        }

        [Test]
        public void Offline_send_buy_cancel_extend()
        {
            HudState s = OfflineState();
            OfflineMailMarket off = OfflineMailMarket.Instance;
            Assert.AreEqual(MailMarketText.NoItem, off.Send(s, "Bạn", "Chủ đề", "", new List<(int, int)>()));
            Assert.AreEqual(MailMarketText.LockedItem, off.Send(s, "Bạn", "Chủ đề", "", new List<(int, int)> { (1, 1) }));
            s.MailTo = "Bạn";
            Assert.AreEqual("Đã gửi thư cho Bạn", off.Send(s, " Bạn ", "Chủ đề", "Nội dung", new List<(int, int)> { (0, 2) }));
            Assert.AreEqual((3, 9000L), (s.BagItems[0].Quantity, s.Xu), "trừ món và 1.000 Xu");
            Assert.AreEqual(("Bạn", 2), (s.SentMails[0].To, s.SentMails[0].Items[0].Quantity));
            Assert.AreEqual("", s.MailTo, "gửi được thì xoá ô");

            var sale = new HudState.MarketItem { ItemId = 286, Name = "Kiếm", Price = 4000, Plus = 3 };
            s.MarketItems.Add(sale);
            Assert.AreEqual(RemoteMarket.BoughtText, off.Buy(s, sale));
            Assert.AreEqual((5000L, 286, 3), (s.Xu, s.BagItems[2].ItemId, s.BagItems[2].Plus));
            Assert.IsEmpty(s.MarketItems);
            Assert.AreEqual("Vật phẩm không còn trên chợ", off.Buy(s, sale));

            var own = new HudState.MarketItem { ItemId = 417, Name = "Đá cấp 7", Price = 2000, Quantity = 4 };
            s.MarketSelling.Add(own);
            s.MarketListFee = 1000;
            Assert.AreEqual(MailMarketText.Extended, off.Extend(s, own));
            Assert.AreEqual(4000L, s.Xu);
            Assert.AreEqual("Đã nhận lại vật phẩm Đá cấp 7", off.Cancel(s, own));
            Assert.AreEqual((417, 4), (s.BagItems[3].ItemId, s.BagItems[3].Quantity));
            Assert.IsEmpty(s.MarketSelling);
        }

        [Test]
        public void Attachments_follow_the_bag()
        {
            HudState s = OfflineState();
            s.MailAttach.AddRange(new[] { (0, 9), (0, 1), (1, 1), (2, 1), (7, 1) });
            List<(int slot, int quantity)> keep = HudWindows.Attachments(s);
            CollectionAssert.AreEqual(new[] { (0, 5) }, keep, "số lượng tối đa cả chồng; bỏ ô trùng, món khoá, ô trống");
            CollectionAssert.AreEqual(keep, s.MailAttach);

            s.MailAttachItem[0] = s.BagItems[0].ItemId + 1; // ô 0 đã thành món khác (xếp túi, gói server)
            CollectionAssert.IsEmpty(HudWindows.Attachments(s), "ô đổi món thì bỏ, không gửi nhầm");
            CollectionAssert.IsEmpty(s.MailAttachItem);
        }
    }
}
