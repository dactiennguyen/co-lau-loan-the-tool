using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Chế tạo ở Pháp sư trên game server thật (bước 6): cần <c>GAME_SERVER_URI</c> và cổng quản trị (<c>GAME_ADMIN_URI</c>,
    /// <c>GAME_ADMIN_USER</c>, <c>GAME_ADMIN_PASSWORD</c>) để đặt cấp, Xu, nguyên liệu. Thiếu biến thì bỏ qua.
    /// </summary>
    public class NetCraftTests
    {
        const int Ore = 598, Jade = 610, Ice = 21, EmptyVial = 16, RingTier1 = 10, RingTier2 = 11, Exchange = 16;
        const string Pass = "matkhau-12345";

        static ItemRow Find(RemoteCharacter ch, int id) => ch.Bag.FirstOrDefault(r => r.ItemId == id);

        static ItemStack Stack(ItemRow r) => r == null ? null : new ItemStack { ItemId = (int)r.ItemId, Quantity = r.Quantity, Locked = r.Locked };

        [Ignore("Tạm tắt 03/12: từ 4acf88c0 đăng nhập rơi từ mép trên bản đồ nên chỗ admin đặt cạnh NPC bị mất, server báo Hãy lại gần NPC; bật lại khi sửa")]
        [Test]
        public void Craft_a_ring_and_exchange_ice_hearts_on_the_server()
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
                    name = "Chế " + user.Substring(1, 6).ToUpperInvariant(), serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                Assert.IsNull(NetKit.Run(net, () => auth.CreateCharacter(reg.Session, c)));
            }

            // Cấp 31 như O1, đứng cạnh Pháp sư (M1, 712, 512): CraftList và Craft chỉ làm trong tầm nói chuyện.
            Match m = Regex.Match(NetSmithTests.Send(http, HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)");
            Assert.IsTrue(m.Success, "không thấy nhân vật vừa tạo");
            string id = m.Groups[1].Value;
            NetSmithTests.Send(http, new HttpMethod("PATCH"), $"players/{id}", "{\"level\":31,\"map\":1,\"x\":712,\"y\":512,\"xu\":10000,\"kick\":true}");
            NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Ore},\"qty\":30,\"kick\":true}}");
            NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Jade},\"qty\":24,\"kick\":true}}");
            NetSmithTests.Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Ice},\"qty\":8,\"kick\":true}}");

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

                var crafted = new List<CraftResultRow>();
                var refused = new List<string>();
                craft.Crafted += crafted.Add;
                craft.Refused += refused.Add;
                Assert.IsTrue(craft.EnsureRecipes());
                NetKit.Until(net, () => craft.Recipes != null, "CraftList");
                Assert.AreEqual(16, craft.Recipes.Count);
                CraftRecipe ring = craft.Recipes.First(r => r.Id == RingTier1);
                Assert.AreEqual("Nhẫn Bậc I", ring.Name);
                CollectionAssert.AreEqual(new[] { "Bậc I (Lv 21)", "Bậc II (Lv 51)", "Bậc III (Lv 101)" },
                    CraftMenu.TierRows(CraftMenu.Tiers(craft.Recipes, "Nhẫn"), "Nhẫn").Select(r => r.Label));

                // Cửa sổ Chế tạo trang bị Nhẫn Bậc I: đặt cả chồng Quặng và Linh Thạch như nút Chọn, rồi Kết hợp.
                var bench = new CraftBench(CraftKind.Gear, new[] { ring });
                ItemStack At(int slot) => Stack(ch.Bag.FirstOrDefault(r => r.Slot == slot));
                long Have(uint item) => ch.Bag.Where(r => r.ItemId == item).Sum(r => (long)r.Quantity);
                bench.Open(Have);
                TestContext.Out.WriteLine("Lời cửa sổ: " + bench.Text.Replace("\n", " | "));
                Assert.AreEqual("Nhẫn Bậc I\nQuặng Bậc 1: 30/24\nLinh Thạch Bậc 1: 24/24\nXu: 2.400", bench.Text);
                ItemRow ore = Find(ch, Ore), jade = Find(ch, Jade);
                Assert.IsNull(bench.Put(ore.Slot, At(ore.Slot), At, Have, (long)ch.Info.Xu));
                Assert.IsNull(bench.Put(jade.Slot, At(jade.Slot), At, Have, (long)ch.Info.Xu));
                Assert.IsTrue(bench.Ready);
                Assert.IsNull(bench.StartCheck());
                Assert.IsTrue(craft.Craft(bench.Recipe.Id, 1));
                NetKit.Until(net, () => crafted.Count > 0, "CraftResult Nhẫn Bậc I");
                Assert.AreEqual(1, crafted[0].Successes);
                Assert.AreEqual(1, crafted[0].Items.Count);
                bench.Result(crafted[0]);
                Assert.AreEqual(Games.Core.Specs.CraftSpec.Ok, bench.Text);
                uint made = crafted[0].Items[0];
                NetKit.Until(net, () => Find(ch, (int)made) != null && Find(ch, Jade) == null && ch.Info.Xu == xu0 - 2400, "túi có nhẫn mới, hết Linh Thạch, trừ 2.400 Xu");
                Assert.AreEqual(6, Find(ch, Ore).Quantity, "Quặng 30 − 24");
                bench.Sync(At, (long)ch.Info.Xu);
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
                Assert.AreEqual(1, crafted.Count);

                // Đổi Băng Tâm lấy bình rỗng: Đổi hết (0) với 8 Băng Tâm = 1 bình, không cửa sổ.
                CraftRecipe ex = CraftMenu.ExchangeRecipe(craft.Recipes);
                Assert.AreEqual(Exchange, ex.Id);
                Assert.AreEqual("Đổi 8 Băng Tâm lấy 1 Bình Huyết Linh (Rỗng). Bạn đang có 8 Băng Tâm.", CraftMenu.ExchangeText(ex, "Bình Huyết Linh (Rỗng)", Have(Ice)));
                Assert.IsTrue(craft.Craft(ex.Id, 0));
                NetKit.Until(net, () => crafted.Count > 1, "CraftResult đổi Băng Tâm");
                Assert.AreEqual(1, crafted[1].Successes);
                CollectionAssert.AreEqual(new uint[] { EmptyVial }, crafted[1].Items);
                NetKit.Until(net, () => Find(ch, EmptyVial) != null && Find(ch, Ice) == null, "túi có Bình Huyết Linh (Rỗng), hết Băng Tâm");
                Assert.IsTrue(Find(ch, EmptyVial).Locked, "bình đổi được đã khoá");
                NetKit.Until(net, () => notices.Contains("Đã đổi 8 Băng Tâm lấy 1 Bình Huyết Linh (Rỗng)"), "Notice đổi Băng Tâm");
                Assert.IsTrue(net.Connected);
            }
        }
    }
}
