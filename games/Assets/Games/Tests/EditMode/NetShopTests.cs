using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.RegularExpressions;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Shop;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Cửa hàng NPC (bước 3): luật <see cref="ShopRules"/> theo <c>com.g.e.sqhr</c>/<c>sqhy</c> của game gốc
    /// (captures/evidence-shop-0212/README.md), <see cref="RemoteShop"/> với gói như server gửi; ca cuối trên game server thật.
    /// </summary>
    public class NetShopTests
    {
        [Test]
        public void Menu_labels_pick_the_server_shops()
        {
            Assert.AreEqual("Vũ khí [Xu khóa]", ShopRules.Normalize("Vũ khí\n[Xu khóa]"));
            Assert.AreEqual(0, ShopRules.ShopId("Vũ khí\n[Xu]"));
            Assert.AreEqual(7, ShopRules.ShopId("Vũ khí\n[Xu khóa]"));
            Assert.AreEqual(6, ShopRules.ShopId("Dược phẩm"));
            Assert.AreEqual(8, ShopRules.ShopId("Cửa hàng [Lượng]"));
            Assert.AreEqual(2, ShopRules.ShopId("Nón Nữ\r\n[Xu]"));
            Assert.AreEqual(13, ShopRules.ShopId("Nhẫn\n[Xu khóa]"));
            Assert.AreEqual(5, ShopRules.ShopId("Trang sức\n[Xu]"), "open beta: Nhẫn đổi tên Trang sức");
            Assert.AreEqual(13, ShopRules.ShopId("Trang sức\n[Xu khóa]"));
            Assert.AreEqual(-1, ShopRules.ShopId("Vũ khí"), "menu cha không phải cửa hàng");
            Assert.AreEqual(-1, ShopRules.ShopId("Nâng cấp [Thường]"));
            Assert.AreEqual(-1, ShopRules.ShopId(""));

            var sample = new ShopList { Npc = 4 };
            sample.Shops.Add(new ShopTab { Id = 65535, Name = "Cửa hàng" });
            Assert.AreEqual(65535, ShopRules.ShopId("Cửa hàng", sample), "tên lấy từ gói Shop đã nhận");
            Assert.AreEqual(-1, ShopRules.ShopId("Cửa", sample));
            var offline = new ShopList { Npc = 106 };
            offline.Shops.Add(new ShopTab { Id = 0, Name = "Vũ khí [Xu]" });
            Assert.AreEqual(0, ShopRules.ShopId("Vũ khí", offline, true), "menu Offline một tầng");
            Assert.AreEqual(-1, ShopRules.ShopId("Vũ khí", offline));
        }

        [Test]
        public void Titles_are_the_original_table_names()
        {
            Assert.AreEqual("Vật Phẩm", ShopRules.Title(new ShopTab { Id = 6, Name = "Dược phẩm" }));
            Assert.AreEqual("Nón Nam", ShopRules.Title(new ShopTab { Id = 9, Name = "Nón Nam [Xu khóa]" }));
            Assert.AreEqual("Vũ Khí", ShopRules.Title(new ShopTab { Id = 7 }));
            Assert.AreEqual("Trang sức", ShopRules.Title(new ShopTab { Id = 5, Name = "Trang sức [Xu]" }));
            Assert.AreEqual("Cửa hàng", ShopRules.Title(new ShopTab { Id = 65535, Name = "Cửa hàng" }));
            Assert.AreEqual(ShopSpec.DefaultTitle, ShopRules.Title(null));
        }

        /// <summary>Số lượng tối đa như <c>sqhy.a(IIIIJ)</c> giả lập (Xu khóa 2000, giá 120, chồng 99 → 16).</summary>
        [Test]
        public void Quantity_follows_sqhy()
        {
            Assert.IsFalse(ShopRules.AsksQuantity(1), "trang bị mua 1 cái luôn");
            Assert.IsTrue(ShopRules.AsksQuantity(999));
            Assert.AreEqual(16, ShopRules.MaxQuantity(99, 120, 2000));
            Assert.AreEqual(1, ShopRules.MaxQuantity(99, 120, 0), "không đủ tiền vẫn là 1");
            Assert.AreEqual(99, ShopRules.MaxQuantity(99, 120, 300000), "chặn ở chồng");
            Assert.AreEqual(2000L, ShopRules.Money(ShopCurrency.XuLock, 5, 2000, 7));
            Assert.AreEqual(7L, ShopRules.Money(ShopCurrency.Luong, 5, 2000, 7));
            Assert.AreEqual(12L, ShopRules.Money(ShopCurrency.Item, 5, 2000, 7, 12), "trả vật phẩm: số trong túi");
            Assert.AreEqual(3, ShopRules.ParseQuantity(" 3 ", 16));
            Assert.IsNull(ShopRules.ParseQuantity("0", 16));
            Assert.IsNull(ShopRules.ParseQuantity("17", 16));
            Assert.IsNull(ShopRules.ParseQuantity("abc", 16));
            Assert.AreEqual(2700ul, ShopRules.Total(900, 3));
            Assert.AreEqual("9.550.206", ShopRules.Dots(9550206));
            Assert.AreEqual("900", ShopRules.Dots(900));
        }

        [Test]
        public void Info_lines_follow_the_phone_order()
        {
            var potion = new ItemDef { id = 0, type = 20, name = "Hoàn Linh Dược", description = "Bơm 30% sinh lực", level = 1, stack = 999 };
            var lines = ShopRules.Info(potion, new ShopRow { ItemId = 0, Price = 900 }, 121);
            CollectionAssert.AreEqual(new[] { "Hoàn Linh Dược", "Yêu cầu cấp: 1", "Bơm 30% sinh lực", "Giá mua: 900" }, Texts(lines));

            var hat = new ItemDef { id = 48, type = 0, name = "Nón Lá", level = 1, gender = 0, durability = 60, hammers = 1 };
            lines = ShopRules.Info(hat, new ShopRow { ItemId = 48, Price = 220 }, 121);
            CollectionAssert.AreEqual(new[] { "Nón Lá", "Hệ: ", "Yêu cầu cấp: 1", "Độ bền: 60/60", "Giá mua: 220", "Đồ giành cho NAM", "Cần 1 búa để sửa chữa" },
                Texts(lines));
            Assert.IsTrue(lines[5].Red && lines[6].Red && !lines[2].Red);

            var high = new ItemDef { id = 60, type = 0, name = "Nón", level = 51, gender = 1, durability = 60, hammers = 1 };
            lines = ShopRules.Info(high, new ShopRow { ItemId = 60, Price = 1 }, 20);
            Assert.IsTrue(lines[2].Red, "cấp thấp hơn yêu cầu: đỏ");
            Assert.AreEqual("Đồ giành cho NỮ", lines[5].Text);
        }

        static string[] Texts(List<ShopInfoLine> lines) => lines.ConvertAll(l => l.Text).ToArray();

        /// <summary>
        /// Giới hạn tuần và vật phẩm trả như <c>com.mh.t.sqaa</c> 1.2.0 (giả lập: c "z/A" / "Hết" / null, d "Còn mua tuần này: max(0,
        /// z)/A", a(I, sqt) = min(n, max(1, z)), a(Array, I) cộng max(1, số lượng)); <c>com.g.e.sqid.a(IIIIJ)</c> bỏ qua tiền khi dòng
        /// trả vật phẩm.
        /// </summary>
        [Test]
        public void Weekly_limit_follows_sqaa()
        {
            var two = new ShopRow { Currency = ShopCurrency.Item, Price = 3, Left = 2, Limit = 3 };
            var none = new ShopRow { Currency = ShopCurrency.Item, Price = 36, Left = 0, Limit = 1 };
            var free = new ShopRow { Currency = ShopCurrency.Xu, Price = 120 };
            Assert.AreEqual(("2/3", "Hết", (string)null), (ShopRules.CellText(two), ShopRules.CellText(none), ShopRules.CellText(free)));
            Assert.AreEqual((false, true, false), (ShopRules.SoldOut(two), ShopRules.SoldOut(none), ShopRules.SoldOut(free)));
            Assert.AreEqual("Còn mua tuần này: 0/1", ShopRules.WeeklyLine(new ShopRow { Left = -2, Limit = 1 }), "z âm thành 0");
            Assert.AreEqual((2, 1, 99), (ShopRules.CapWeekly(99, two), ShopRules.CapWeekly(99, none), ShopRules.CapWeekly(99, free)));
            Assert.AreEqual(2, ShopRules.MaxQuantity(two, 999, 0), "trả vật phẩm: không xét số trong túi, chỉ cắt theo lượt");
            Assert.AreEqual(16, ShopRules.MaxQuantity(free, 99, 2000));
            Assert.AreEqual((true, true, false), (ShopRules.BuysLocked(two), ShopRules.BuysLocked(new ShopRow { Currency = ShopCurrency.XuLock }),
                ShopRules.BuysLocked(free)));

            var bag = new List<ItemStack>
            {
                new ItemStack { ItemId = 716, Quantity = 10 }, new ItemStack { ItemId = 415, Quantity = 3 }, new ItemStack { ItemId = 716, Quantity = 0 }, null,
            };
            Assert.AreEqual(11L, ShopRules.PayCount(bag, 716), "max(1, số lượng) mỗi ô");
            Assert.AreEqual(0L, ShopRules.PayCount(bag, 0));

            var potion = new ItemDef { id = 415, type = 20, name = "Bùa", level = 1, stack = 999 };
            CollectionAssert.AreEqual(new[] { "Bùa", "Yêu cầu cấp: 1", "Giá mua: 3", "Còn mua tuần này: 2/3", "Làm mới lượt mua: sáng thứ Hai" },
                Texts(ShopRules.Info(potion, two, 121)));
            Assert.AreEqual(14, ShopRules.ShopId("Cửa hàng\nLôi Đài"), "dòng menu xuống dòng");
        }

        [Test]
        public void Remote_shop_sends_and_keeps_a_list_nobody_heard()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] payload)>();
            var shop = new RemoteShop(router, (op, payload) => { sent.Add((op, payload)); return true; });
            Assert.IsTrue(shop.Open(106));
            Assert.IsTrue(shop.Buy(106, 6, 4, 3));
            Assert.IsTrue(shop.Sell(106, 2, 1));
            Assert.AreEqual(new[] { Opcodes.C2S.OpenShop, Opcodes.C2S.Buy, Opcodes.C2S.Sell }, sent.ConvertAll(s => s.op).ToArray());
            CollectionAssert.AreEqual(ShopMessages.Buy(106, 6, 4, 3), sent[1].payload);

            var list = new ShopList { Npc = 106, NpcName = "Lái Buôn" };
            list.Shops.Add(new ShopTab { Id = 6, Name = "Dược phẩm" });
            list.Shops[0].Rows.Add(new ShopRow { Slot = 4, ItemId = 0, Name = "Hoàn Linh Dược", Currency = ShopCurrency.XuLock, Price = 1000 });
            router.Dispatch(new Frame(Opcodes.S2C.Shop, ShopMessages.Shop(list)));
            ShopList kept = shop.TakeShop();
            Assert.AreEqual(("Lái Buôn", 6, 1000ul), (kept.NpcName, kept.Shops[0].Id, kept.Shops[0].Rows[0].Price));
            Assert.IsNull(shop.TakeShop());
            Assert.AreSame(kept, shop.Last);

            var heard = new List<ShopList>();
            shop.Received += heard.Add;
            router.Dispatch(new Frame(Opcodes.S2C.Shop, ShopMessages.Shop(list)));
            Assert.AreEqual(1, heard.Count);
            Assert.IsNull(shop.TakeShop());
            shop.Reset();
            Assert.IsNull(shop.Last);
        }

        /// <summary>
        /// Trên game server thật: mở cửa hàng Lái Buôn, bán, mua. Cần cổng quản trị (<c>GAME_ADMIN_URI</c>, <c>GAME_ADMIN_USER</c>,
        /// <c>GAME_ADMIN_PASSWORD</c>) để đặt nhân vật mới cạnh Lái Buôn (M1, 576, 416) và bỏ 99 Bình máu nhỏ vào túi; thiếu thì bỏ qua.
        /// </summary>
        [Test]
        public void Open_sell_buy_on_a_live_server()
        {
            ServerUri uri = NetKit.LiveUri();
            HttpClient http = NetSmithTests.Admin();
            const string Pass = "matkhau-12345";
            string user = NetKit.NewUser();
            using (var net = new NetClient(uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult reg = NetKit.Run(net, () => auth.Register(new RegisterForm
                {
                    Username = user, Password = Pass, Confirm = Pass, FullName = "Nguyễn Văn An", BirthDate = new DateTime(2000, 1, 31), Email = user + "@gmail.com",
                }));
                Assert.IsTrue(reg.Ok, reg.Error);
                var c = new CharacterRecord
                {
                    name = "Mua" + user.Substring(1, 6).ToUpperInvariant(), serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                Assert.IsNull(NetKit.Run(net, () => auth.CreateCharacter(reg.Session, c)));
            }
            Match m = Regex.Match(NetSmithTests.Send(http, HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)");
            Assert.IsTrue(m.Success, "không thấy nhân vật vừa tạo");
            string id = m.Groups[1].Value;
            NetSmithTests.Send(http, new HttpMethod("PATCH"), $"players/{id}", "{\"map\":1,\"x\":576,\"y\":416,\"xu\":100000,\"kick\":true}");
            NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", "{\"item\":1,\"qty\":99,\"kick\":true}");

            using (var net = new NetClient(uri))
            {
                var world = new RemoteWorld(net);
                var shop = new RemoteShop(net);
                var notices = new List<string>();
                world.Noticed += notices.Add;
                var auth = new RemoteAuthService(net, "s1");
                AuthResult login = NetKit.Run(net, () => auth.Login(user, Pass));
                Assert.IsTrue(login.Ok, login.Error);
                Assert.AreEqual(1, NetKit.Run(net, () => auth.Characters(login.Session)).Count);
                notices.Clear();
                ShopList got = null;
                shop.Received += l => got = l;
                Assert.IsTrue(shop.Open(106));
                NetKit.Until(net, () => got != null || notices.Count > 0, "Shop");
                Assert.IsNotNull(got, "Shop: " + (notices.Count > 0 ? notices[0] : ""));
                CollectionAssert.AreEqual(new[] { 0, 7, 6, 8 }, got.Shops.ConvertAll(t => t.Id));
                Assert.AreEqual(6, ShopRules.ShopId("Dược phẩm", got));
                ShopRow potion = got.Find(6).Rows.Find(r => r.ItemId == 0 && r.Currency == ShopCurrency.Xu);
                Assert.IsNotNull(potion, "Dược phẩm có Hoàn Linh Dược bán bằng Xu");

                Assert.IsTrue(shop.Sell(106, 0, 99));
                NetKit.Until(net, () => notices.Count > 0, "Notice bán");
                StringAssert.StartsWith("Đã bán 99 Bình máu nhỏ được", notices[0]);
                Assert.IsTrue(shop.Buy(106, 6, potion.Slot, 2));
                NetKit.Until(net, () => notices.Count > 1, "Notice mua");
                Assert.AreEqual("Bạn vừa mua thành công! 2 Hoàn Linh Dược", notices[1]);
                Assert.IsTrue(net.Connected);
            }
        }
    }
}
