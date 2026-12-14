using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Chế tạo ở Pháp sư trên game server thật (bước 6): cần <c>GAME_SERVER_URI</c> và cổng quản trị (<c>GAME_ADMIN_URI</c>,
    /// <c>GAME_ADMIN_USER</c>, <c>GAME_ADMIN_PASSWORD</c>) để đặt cấp, Xu, nguyên liệu. Thiếu biến thì bỏ qua.
    /// </summary>
    public class NetCraftTests
    {
        const int Ore = 598, Jade = 610, Leather = 592, Wood = 604, Ice = 21, RingTier1 = 10, RingTier2 = 11, ShoesTier1 = 17, IceSword = 25;
        const string Pass = "matkhau-12345";

        static ItemRow Find(RemoteCharacter ch, int id) => ch.Bag.FirstOrDefault(r => r.ItemId == id);

        static ItemStack Stack(ItemRow r) => r == null ? null : new ItemStack { ItemId = (int)r.ItemId, Quantity = r.Quantity, Locked = r.Locked };

        /// <summary>
        /// Bảng công thức CR1 (21 dòng, không còn Đổi Băng Tâm), Giày Bậc I trả bằng Xu khóa thì ra khoá, Nhẫn Bậc I trả bằng Xu thì chưa
        /// khoá, Bậc II thiếu cấp, Băng Kiếm thiếu Băng Tâm "Cần 50 Băng Tâm (đang có 2)".
        /// </summary>
        [Test]
        public void Craft_shoes_with_xu_khoa_and_a_ring_with_xu_on_the_server()
        {
            ServerUri uri = NetKit.LiveUri();
            HttpClient http = NetSmithTests.Admin();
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
                    name = "Che" + user.Substring(1, 6).ToUpperInvariant(), serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                Assert.IsNull(NetKit.Run(net, () => auth.CreateCharacter(reg.Session, c)));
            }

            // Cấp 31 như O1, đứng cạnh Pháp sư (M1, 712, 512): CraftList và Craft chỉ làm trong tầm nói chuyện.
            Match m = Regex.Match(NetSmithTests.Send(http, HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)");
            Assert.IsTrue(m.Success, "không thấy nhân vật vừa tạo");
            string id = m.Groups[1].Value;
            NetSmithTests.Send(http, new HttpMethod("PATCH"), $"players/{id}", "{\"level\":31,\"map\":1,\"x\":712,\"y\":512,\"xu\":10000,\"xuKhoa\":1890,\"kick\":true}");
            NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Ore},\"qty\":30,\"locked\":false,\"kick\":true}}");
            NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Jade},\"qty\":24,\"locked\":false,\"kick\":true}}");
            NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Leather},\"qty\":24,\"kick\":true}}");
            NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Wood},\"qty\":24,\"kick\":true}}");
            NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Ice},\"qty\":2,\"kick\":true}}");

            using (var net = new NetClient(uri))
            {
                var ch = new RemoteCharacter(net);
                var craft = new RemoteCraft(net);
                var world = new RemoteWorld(net);
                var notices = new List<string>();
                world.Noticed += notices.Add;
                var auth = new RemoteAuthService(net, "s1");
                AuthResult login = NetKit.Run(net, () => auth.Login(user, Pass));
                Assert.IsTrue(login.Ok, login.Error);
                Assert.AreEqual(1, NetKit.Run(net, () => auth.Characters(login.Session)).Count);
                NetKit.Until(net, () => ch.Info != null && ch.Capacity > 0 && Find(ch, Ice) != null, "CharacterInfo và Bag sau EnterGame");
                ulong xu0 = ch.Info.Xu;
                Assert.AreEqual(1890UL, ch.Info.XuLock);

                var crafted = new List<CraftResultRow>();
                var refused = new List<string>();
                craft.Crafted += crafted.Add;
                craft.Refused += refused.Add;
                Assert.IsTrue(craft.EnsureRecipes());
                NetKit.Until(net, () => craft.Recipes != null, "CraftList");
                Assert.AreEqual(27, craft.Recipes.Count, "6 loại × 3 bậc, 2 cánh, Băng Kiếm (CR1), Bậc IV của 6 loại (project đặt)");
                Assert.IsFalse(craft.Recipes.Any(r => r.Id == 16), "Đổi Băng Tâm không còn");
                CraftRecipe ring = craft.Recipes.First(r => r.Id == RingTier1);
                Assert.AreEqual("Nhẫn Bậc I", ring.Name);
                Assert.IsTrue(ring.XuKhoa);
                foreach (string type in CraftMenu.GearTypeRows.Select(r => r.Label))
                    CollectionAssert.AreEqual(new[] { "Bậc I (Lv 21)", "Bậc II (Lv 51)", "Bậc III (Lv 101)", "Bậc IV (Lv 151)" },
                        CraftMenu.TierRows(CraftMenu.Tiers(craft.Recipes, type), type).Select(r => r.Label), type + ": mọi loại có Bậc IV");
                // Lời CR1 gear-type-4 cộng dòng Bậc IV (project đặt) trước dòng cuối.
                Assert.AreEqual("Chế tạo Giày cần:\nBậc I: Da Bậc 1 x24, Gỗ Bậc 1 x24, 1.890 Xu khóa hoặc Xu\nBậc II: Da Bậc 2 x24, Gỗ Bậc 2 x24, 20.800 Xu\n"
                    + "Bậc III: Da Bậc 3 x24, Gỗ Bậc 3 x24, 70.700 Xu\nBậc IV: Da Bậc 4 x48, Gỗ Bậc 4 x48, 300.000 Xu\nDùng Xu khóa thì trang bị chế ra khoá giao dịch",
                    CraftMenu.TierText(CraftMenu.Tiers(craft.Recipes, "Giày"), "Giày"));

                ItemStack At(int slot) => Stack(ch.Bag.FirstOrDefault(r => r.Slot == slot));
                long Have(uint item) => ch.Bag.Where(r => r.ItemId == item).Sum(r => (long)r.Quantity);

                // Giày Bậc I: có đủ 1.890 Xu khóa thì trả Xu khóa (project đặt), giày ra khoá giao dịch (CR1).
                var shoes = new CraftBench(CraftKind.Gear, new[] { craft.Recipes.First(r => r.Id == ShoesTier1) });
                shoes.Open(Have);
                Assert.AreEqual("Giày Bậc I\nDa Bậc 1: 24/24\nGỗ Bậc 1: 24/24\nXu khóa hoặc Xu: 1.890", shoes.Text);
                ItemRow leather = Find(ch, Leather), wood = Find(ch, Wood);
                Assert.AreEqual(CraftError.None, shoes.Put(leather.Slot, At(leather.Slot), At, Have, (long)ch.Info.Xu, (long)ch.Info.XuLock).Error);
                Assert.AreEqual(CraftError.None, shoes.Put(wood.Slot, At(wood.Slot), At, Have, (long)ch.Info.Xu, (long)ch.Info.XuLock).Error);
                Assert.IsTrue(shoes.Ready);
                Assert.IsTrue(craft.Craft(shoes.Recipe.Id, 1));
                NetKit.Until(net, () => crafted.Count > 0, "CraftResult Giày Bậc I");
                Assert.AreEqual(1, crafted[0].Successes);
                uint madeShoes = crafted[0].Items[0];
                NetKit.Until(net, () => Find(ch, (int)madeShoes) != null && ch.Info.XuLock == 0, "túi có giày, trừ 1.890 Xu khóa");
                Assert.AreEqual(xu0, ch.Info.Xu, "Xu không đổi");
                Assert.IsTrue(Find(ch, (int)madeShoes).Locked, "dùng Xu khóa thì trang bị chế ra khoá giao dịch");

                // Nhẫn Bậc I khi hết Xu khóa: trả Xu, nhẫn chưa khoá.
                var bench = new CraftBench(CraftKind.Gear, new[] { ring });
                bench.Open(Have);
                TestContext.Out.WriteLine("Lời cửa sổ: " + bench.Text.Replace("\n", " | "));
                Assert.AreEqual("Nhẫn Bậc I\nQuặng Bậc 1: 30/24\nLinh Thạch Bậc 1: 24/24\nXu khóa hoặc Xu: 2.140", bench.Text);
                ItemRow ore = Find(ch, Ore), jade = Find(ch, Jade);
                Assert.AreEqual(CraftError.None, bench.Put(ore.Slot, At(ore.Slot), At, Have, (long)ch.Info.Xu, (long)ch.Info.XuLock).Error);
                Assert.AreEqual(CraftError.None, bench.Put(jade.Slot, At(jade.Slot), At, Have, (long)ch.Info.Xu, (long)ch.Info.XuLock).Error);
                Assert.IsTrue(bench.Ready);
                Assert.AreEqual(CraftError.None, bench.StartCheck());
                Assert.IsTrue(craft.Craft(bench.Recipe.Id, 1));
                NetKit.Until(net, () => crafted.Count > 1, "CraftResult Nhẫn Bậc I");
                Assert.AreEqual(1, crafted[1].Successes);
                Assert.AreEqual(1, crafted[1].Items.Count);
                bench.Result(crafted[1]);
                Assert.AreEqual(Games.Core.Craft.CraftSpec.Ok, bench.Text);
                uint made = crafted[1].Items[0];
                NetKit.Until(net, () => Find(ch, (int)made) != null && Find(ch, Jade) == null && ch.Info.Xu == xu0 - 2140, "túi có nhẫn mới, hết Linh Thạch, trừ 2.140 Xu");
                Assert.IsFalse(Find(ch, (int)made).Locked, "trả Xu: nhẫn chưa khoá");
                Assert.AreEqual(6, Find(ch, Ore).Quantity, "Quặng 30 − 24");
                bench.Sync(At, (long)ch.Info.Xu, (long)ch.Info.XuLock);
                Assert.AreEqual(1, bench.Grid.Count, "lưới giữ chồng Quặng còn lại");
                Assert.IsFalse(bench.Ready, "Quặng còn 6/24, hết Linh Thạch: hết sẵn sàng");
                NetKit.Until(net, () => notices.Any(n => n.StartsWith("Bạn vừa nhận được ")), "Notice món mới");
                TestContext.Out.WriteLine("Notice: " + string.Join(" | ", notices));

                // Bậc II cần cấp 51: server chỉ gửi Notice, sau hạn chờ mới là lời từ chối.
                var clock = Stopwatch.StartNew();
                double last = 0;
                bool Ticked(Func<bool> done)
                {
                    double now = clock.Elapsed.TotalSeconds;
                    craft.Tick((float)(now - last));
                    last = now;
                    return done();
                }
                Assert.IsTrue(craft.Craft(RingTier2, 1));
                NetKit.Until(net, () => Ticked(() => refused.Count > 0), "lời từ chối Bậc II");
                Assert.AreEqual("Cần đạt cấp 51 mới chế tạo được Nhẫn Bậc II", refused[0]);

                // Băng Kiếm với 2 Băng Tâm: lời CR1, số theo công thức của server (50 từ 12/12).
                Assert.IsTrue(craft.Craft(IceSword, 1));
                NetKit.Until(net, () => Ticked(() => refused.Count > 1), "lời từ chối Băng Kiếm");
                Assert.AreEqual("Cần 50 Băng Tâm (đang có 2)", refused[1]);
                Assert.AreEqual(2, crafted.Count);
                Assert.IsTrue(net.Connected);
            }
        }
    }
}
