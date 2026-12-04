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
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Smith;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Pháp sư trên game server thật (bước 6): cần <c>GAME_SERVER_URI</c>, <c>GAME_ADMIN_URI</c> (cổng quản trị, ví dụ
    /// http://127.0.0.1:7780) , <c>GAME_ADMIN_USER</c>, <c>GAME_ADMIN_PASSWORD</c> để đặt đồ, tiền vào túi bằng API quản trị
    /// (game-server/docs/rules/admin.md). Thiếu biến thì bỏ qua.
    /// </summary>
    public class NetSmithTests
    {
        const int Hat = 63, Stone1 = 411, Stone3 = 413;
        const string Pass = "matkhau-12345";

        internal static HttpClient Admin()
        {
            string uri = Environment.GetEnvironmentVariable("GAME_ADMIN_URI");
            string user = Environment.GetEnvironmentVariable("GAME_ADMIN_USER"), pass = Environment.GetEnvironmentVariable("GAME_ADMIN_PASSWORD");
            if (string.IsNullOrEmpty(uri) || string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
                Assert.Ignore("Chưa đặt GAME_ADMIN_URI, GAME_ADMIN_USER, GAME_ADMIN_PASSWORD: bỏ qua Pháp sư trên server thật");
            var http = new HttpClient { BaseAddress = new Uri(uri.TrimEnd('/') + "/api/v1/admin/") };
            http.DefaultRequestHeaders.Authorization = NetKit.AdminBearer(uri, user, pass);
            return http;
        }

        internal static string Send(HttpClient http, HttpMethod method, string path, string json = null)
        {
            var req = new HttpRequestMessage(method, path);
            if (json != null) req.Content = new StringContent(json, Encoding.UTF8, "application/json");
            HttpResponseMessage res = http.SendAsync(req).GetAwaiter().GetResult();
            string body = res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            Assert.IsTrue(res.IsSuccessStatusCode, $"{method} {path}: {(int)res.StatusCode} {body}");
            return body;
        }

        static (RemoteCharacter ch, RemoteSmith smith, List<string> notices) Enter(NetClient net, string user)
        {
            var ch = new RemoteCharacter(net);
            var smith = new RemoteSmith(net);
            var world = new RemoteWorld(net);
            var notices = new List<string>();
            world.Noticed += notices.Add;
            var auth = new RemoteAuthService(net, "s1");
            AuthResult login = NetKit.Run(net, () => auth.Login(user, Pass));
            Assert.IsTrue(login.Ok, login.Error);
            Assert.AreEqual(1, NetKit.Run(net, () => auth.Characters(login.Session)).Count);
            NetKit.Until(net, () => ch.Info != null && ch.Capacity > 0, "CharacterInfo và Bag sau EnterGame");
            return (ch, smith, notices);
        }

        static ItemRow Find(RemoteCharacter ch, int id) => ch.Bag.FirstOrDefault(r => r.ItemId == id);

        /// <summary>Tài khoản mới với một nhân vật, rồi đóng kết nối (nhân vật ra khỏi game).</summary>
        static void Register(ServerUri uri, string user)
        {
            using (var net = new NetClient(uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult reg = NetKit.Run(net, () => auth.Register(new RegisterForm
                {
                    Username = user, Password = Pass, Confirm = Pass, FullName = "Nguyễn Văn An", BirthDate = new DateTime(2000, 1, 31), Email = user + "@gmail.com",
                }));
                Assert.IsTrue(reg.Ok, reg.Error);
                Assert.IsEmpty(NetKit.Run(net, () => auth.Characters(reg.Session)));
                var c = new CharacterRecord
                {
                    name = "Thợ " + user.Substring(1, 6).ToUpperInvariant(), serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                Assert.IsNull(NetKit.Run(net, () => auth.CreateCharacter(reg.Session, c)));
            }
        }

        /// <summary>Mã chỉ số của bảng <c>it0</c> mà trang bị dùng (docs/app/events/13-drops-items.md#mã-chỉ-số-it0).</summary>
        static readonly int[] It0Codes = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 16 };

        static List<KeyValuePair<int, int>> Totals(SmithPreview p) =>
            p.Lines.Select(l => new KeyValuePair<int, int>(l.Stat, (int)(l.Base + l.Plus))).ToList();

        [Test]
        public void Bag_rows_carry_the_stats_of_item_detail()
        {
            ServerUri uri = NetKit.LiveUri();
            HttpClient http = Admin();
            string user = NetKit.NewUser();
            Register(uri, user);
            Match m = Regex.Match(Send(http, HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)");
            Assert.IsTrue(m.Success, "không thấy nhân vật vừa tạo");
            string id = m.Groups[1].Value;
            // Nón +2 phẩm Quý: món bốc chỉ số, nên admin cấp mã bốc riêng.
            Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Hat},\"qty\":1,\"plus\":2,\"quality\":2,\"kick\":true}}");
            Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Stone1},\"qty\":3,\"kick\":true}}");

            using (var net = new NetClient(uri))
            {
                (RemoteCharacter ch, _, _) = Enter(net, user);
                ItemRow hat = Find(ch, Hat), stone = Find(ch, Stone1);
                Assert.NotNull(hat, "nón trong túi");
                Assert.AreEqual((2, 2), (hat.Plus, (int)hat.Quality));
                Assert.IsNotEmpty(hat.Stats, "bản ghi Bag mang sẵn chỉ số như game gốc");
                Assert.IsTrue(hat.Stats.All(st => It0Codes.Contains(st.Key) && st.Value > 0), string.Join(", ", hat.Stats));
                Assert.IsTrue(hat.Stats.Any(st => st.Key == 6), "nón có phòng thủ (mã it0 6)");
                Assert.IsEmpty(stone.Stats, "đá: n = 0");

                var details = new List<SmithPreview>();
                using (net.Router.On(Opcodes.S2C.ItemDetail, f => details.Add(SmithMessages.Preview(f.Payload))))
                {
                    Assert.IsTrue(net.Send(Opcodes.C2S.ItemDetail, new byte[] { DurabilityRow.Bag, (byte)hat.Slot }));
                    NetKit.Until(net, () => details.Count > 0, "ItemDetail");
                }
                Assert.AreEqual((hat.Slot, (uint)Hat, 2), (details[0].Slot, details[0].ItemId, details[0].Plus));
                CollectionAssert.AreEqual(Totals(details[0]), hat.Stats, "Bag và ItemDetail cùng mã it0, cùng tổng");
                TestContext.Out.WriteLine("Nón +2: " + string.Join(", ", hat.Stats));
            }
        }

        [Test]
        public void Upgrade_and_fuse_on_the_server()
        {
            ServerUri uri = NetKit.LiveUri();
            HttpClient http = Admin();
            string user = NetKit.NewUser();
            Register(uri, user);

            // Nhân vật ra khỏi game khi đóng kết nối: sửa túi không cần đẩy ra (kick vẫn bật cho chắc). Đứng cạnh Pháp sư (M1, 712, 512):
            // server chỉ báo giá khi ở trong tầm nói chuyện ("Hãy lại gần Pháp sư").
            Match m = Regex.Match(Send(http, HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)");
            Assert.IsTrue(m.Success, "không thấy nhân vật vừa tạo");
            string id = m.Groups[1].Value;
            Send(http, new HttpMethod("PATCH"), $"players/{id}", "{\"level\":60,\"map\":1,\"x\":712,\"y\":512,\"xuKhoa\":100000,\"luong\":100,\"kick\":true}");
            Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Hat},\"qty\":1,\"kick\":true}}");
            Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Stone3},\"qty\":2,\"kick\":true}}");
            Send(http, HttpMethod.Post, $"players/{id}/items", $"{{\"item\":{Stone1},\"qty\":4,\"kick\":true}}");

            using (var net = new NetClient(uri))
            {
                (RemoteCharacter ch, RemoteSmith smith, List<string> notices) = Enter(net, user);
                ItemRow hat = Find(ch, Hat), stones = Find(ch, Stone3), small = Find(ch, Stone1);
                Assert.NotNull(hat, "nón trong túi");
                Assert.NotNull(stones, "Đá cấp 3 trong túi");
                Assert.NotNull(small, "Đá cấp 1 trong túi");

                // Nâng cấp [Cẩn thận] nón +0 với một Đá cấp 3: R = 16/6 vượt trần 80%, ×1,5 = 100%.
                // Cửa sổ dựng yêu cầu như khi người chơi bấm Chọn: nón vào ô trái, một Đá cấp 3 vào lưới.
                var bench = new SmithBench(SmithMode.Careful, i => new ItemDef { id = i, type = i == Hat ? 0 : 99 });
                var quotes = new List<SmithQuote>();
                var results = new List<SmithResult>();
                var previews = new List<SmithPreview>();
                smith.Quoted += quotes.Add;
                smith.Finished += results.Add;
                smith.Previewed += previews.Add;
                Assert.AreEqual(SmithError.None, bench.Put(hat.Slot, new ItemStack { ItemId = Hat, Plus = hat.Plus }, 1));
                Assert.AreEqual(SmithError.None, bench.Put(stones.Slot, new ItemStack { ItemId = Stone3, Quantity = stones.Quantity }, 1));
                SmithRequest ask = bench.Request(false);
                Assert.IsTrue(smith.Send(ask));
                NetKit.Until(net, () => quotes.Count > 0, "SmithQuote");
                TestContext.Out.WriteLine("Báo giá: " + quotes[0].Text.Replace("\n", " | "));
                Assert.IsTrue(quotes[0].Ready, quotes[0].Text);
                bench.Quote(quotes[0]);
                Assert.IsTrue(bench.StartLit, "nút Bắt đầu sáng sau báo giá");
                Assert.AreEqual(100, quotes[0].Rate);
                NetKit.Until(net, () => previews.Count > 0, "UpgradePreview");
                Assert.AreEqual(1, previews[0].Plus);

                Assert.AreEqual(SmithError.None, bench.StartCheck());
                Assert.IsTrue(smith.Send(bench.Request(true)));
                NetKit.Until(net, () => results.Count > 0, "SmithResult nâng cấp");
                TestContext.Out.WriteLine("Kết quả: " + results[0].Text);
                Assert.IsTrue(results[0].Success, results[0].Text);
                Assert.AreEqual(1, results[0].Items[0].Plus);
                // Bản ghi món sau khi nâng mang chỉ số +1, đúng như bản xem trước (cùng mã bốc, mã it0).
                CollectionAssert.AreEqual(Totals(previews[0]), results[0].Items[0].Stats, "SmithResult và UpgradePreview");
                NetKit.Until(net, () => Find(ch, Hat)?.Plus == 1, "túi có nón +1");

                // Luyện đá [Xu khóa]: 4 Đá cấp 1.
                var fuse = new SmithRequest { Job = SmithJob.Fuse, Stones = { (small.Slot, 4) } };
                int q0 = quotes.Count;
                Assert.IsTrue(smith.Send(fuse));
                NetKit.Until(net, () => quotes.Count > q0, "SmithQuote luyện đá");
                TestContext.Out.WriteLine("Báo giá luyện: " + quotes[q0].Text.Replace("\n", " | "));
                Assert.IsTrue(quotes[q0].Ready, quotes[q0].Text);
                fuse.Start = true;
                int r0 = results.Count;
                Assert.IsTrue(smith.Send(fuse));
                NetKit.Until(net, () => results.Count > r0, "SmithResult luyện đá");
                TestContext.Out.WriteLine("Kết quả luyện: " + results[r0].Text);
                Assert.AreEqual(SmithJob.Fuse, results[r0].Job);
                if (results[r0].Success) NetKit.Until(net, () => Find(ch, Stone1 + 1) != null, "Đá cấp 2 trong túi");
                Assert.IsTrue(net.Connected);
                Assert.IsEmpty(notices.Where(n => n.Contains("chưa mở")), "server mở Pháp sư");
            }
        }
    }
}
