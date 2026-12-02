using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Lật hình may mắn (bước 6; game-server/docs/rules/lucky.md): <see cref="LuckyBoard"/> theo <c>com.g.e.sqcp</c> của game gốc,
    /// <see cref="RemoteLuckyFlip"/> với gói như server gửi; ca cuối trên game server thật khi có <c>GAME_SERVER_URI</c> và API quản
    /// trị (<c>GAME_ADMIN_URI</c>, <c>GAME_ADMIN_USER</c>, <c>GAME_ADMIN_PASSWORD</c>) để tặng vé.
    /// </summary>
    public class NetLuckyTests
    {
        static LuckyBoard.Card C(int item, string name, int qty) => new LuckyBoard.Card(item, name, qty, true);

        [Test]
        public void Board_follows_the_original_window()
        {
            var board = new LuckyBoard();
            var sent = new List<(int mode, int cell)>();
            string Send(int mode, int cell) { sent.Add((mode, cell)); return ""; }

            Assert.AreEqual((false, -1, LuckyBoard.Choose), (board.Shown, board.Selected, board.ChooseLabel));
            Assert.IsTrue(board.Cards.All(c => c.Empty), "mở cửa sổ: 9 ô trống");
            Assert.AreEqual(LuckyBoard.Pick, board.Press(LuckyMessages.Single, Send), "chưa chọn ô: nhắc, không gửi");
            Assert.AreEqual(LuckyBoard.Pick, board.Press(LuckyMessages.Batch, Send));
            Assert.IsEmpty(sent);

            board.Select(9);
            Assert.AreEqual(-1, board.Selected, "ô ngoài lưới");
            board.Select(4);
            Assert.AreEqual("", board.Press(LuckyMessages.Batch, Send));
            CollectionAssert.AreEqual(new[] { (LuckyMessages.Batch, 4) }, sent, "gửi (chế độ, ô), không kiểm vé");
            Assert.IsTrue(board.Waiting);
            Assert.AreEqual("", board.Press(LuckyMessages.Single, Send), "đang chờ thì bỏ qua");
            Assert.AreEqual(1, sent.Count);

            board.Result(false, 4, null, null, "Cần ít nhất 10 Vé may mắn để lật x10");
            Assert.AreEqual((false, false, 4, ""), (board.Waiting, board.Shown, board.Selected, board.Text), "không được: chỉ hết chờ");

            Assert.AreEqual("", board.Press(LuckyMessages.Single, Send));
            var grid = Enumerable.Range(0, 9).Select(i => C(415, "Đá cấp 5", i + 1)).ToList();
            var won = new List<LuckyBoard.Card> { C(41, "Xu khóa", 1500) };
            int version = board.Version;
            board.Result(true, 2, grid, won, "Bạn nhận được: Xu khóa x1.500");
            Assert.Greater(board.Version, version);
            Assert.AreEqual((false, true, 2, LuckyBoard.Continue), (board.Waiting, board.Shown, board.Selected, board.ChooseLabel));
            Assert.AreEqual(3, board.Cards[2].Quantity);
            Assert.AreEqual(1, board.Rewards.Count);
            Assert.AreEqual("Bạn nhận được: Xu khóa x1.500", board.Text);

            board.Select(7);
            Assert.AreEqual(7, board.Selected, "đang hiện kết quả vẫn chạm ô xem chi tiết");
            Assert.AreEqual("", board.Press(LuckyMessages.Batch, Send), "Tiếp tục hay Lật x10 lúc này: chỉ đặt lại");
            Assert.AreEqual(2, sent.Count);
            Assert.AreEqual((false, -1, "", 0), (board.Shown, board.Selected, board.Text, board.Rewards.Count));
            Assert.IsTrue(board.Cards.All(c => c.Empty));

            board.Select(1);
            Assert.AreEqual("Mất kết nối máy chủ", board.Press(LuckyMessages.Single, (m, c) => "Mất kết nối máy chủ"));
            Assert.IsFalse(board.Waiting);
            Assert.AreEqual(LuckyBoard.NotConnected, board.Press(LuckyMessages.Single, null), "Offline không có nguồn giả");
            Assert.AreEqual("", board.Press(LuckyMessages.Single, Send));
            board.Drop();
            Assert.AreEqual((false, -1), (board.Waiting, board.Selected), "mất kết nối: hết chờ, đặt lại");
        }

        [Test]
        public void Tickets_are_the_bag_count_of_item_39()
        {
            var bag = new List<ItemStack>
            {
                new ItemStack { ItemId = 39, Quantity = 7 }, null, new ItemStack { ItemId = 41, Quantity = 9 },
                new ItemStack { ItemId = 39, Quantity = 3, Locked = true },
            };
            Assert.AreEqual(10, LuckyBoard.Tickets(bag));
            Assert.AreEqual(0, LuckyBoard.Tickets(null));
        }

        [Test]
        public void Received_text_merges_names_like_the_original()
        {
            Assert.AreEqual("", LuckyBoard.ReceivedText(new LuckyBoard.Card[0]));
            Assert.AreEqual("Bạn nhận được: Đá cấp 5 x3, Xu khóa x1.234.567, Vé may mắn x1",
                LuckyBoard.ReceivedText(new[] { C(415, "Đá cấp 5", 1), C(41, "Xu khóa", 1234000), C(415, "Đá cấp 5", 2), C(41, "Xu khóa", 567), C(39, "Vé may mắn", 1) }));
            Assert.AreEqual(("5", "1.500", "0"), (LuckyBoard.Amount(5), LuckyBoard.Amount(1500), LuckyBoard.Amount(0)));
        }

        [Test]
        public void Remote_keeps_a_result_nobody_heard()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] payload)>();
            var lucky = new RemoteLuckyFlip(router, (op, payload) => { sent.Add((op, payload)); return true; });
            Assert.IsTrue(lucky.Send(LuckyMessages.Batch, 3));
            Assert.AreEqual(Opcodes.C2S.LuckyFlip, sent[0].op);
            CollectionAssert.AreEqual(new byte[] { 1, 3 }, sent[0].payload);

            var r = new LuckyResult { Ok = true, Mode = 0, Cell = 3, Text = "Bạn nhận được: Xu khóa x100" };
            for (int i = 0; i < 9; i++) r.Board.Add(new LuckyCard(41, "Xu khóa", 100, true));
            r.Rewards.Add(r.Board[3]);
            router.Dispatch(new Frame(Opcodes.S2C.LuckyResult, LuckyMessages.Result(r)));
            LuckyResult kept = lucky.TakeResult();
            Assert.IsNotNull(kept);
            Assert.AreEqual((true, 3, 9, 1, r.Text), (kept.Ok, kept.Cell, kept.Board.Count, kept.Rewards.Count, kept.Text));
            Assert.IsNull(lucky.TakeResult());

            var heard = new List<LuckyResult>();
            lucky.Result += heard.Add;
            router.Dispatch(new Frame(Opcodes.S2C.LuckyResult, LuckyMessages.Result(new LuckyResult { Mode = 1, Cell = 0, Text = "Bạn không có Vé may mắn" })));
            Assert.AreEqual(1, heard.Count);
            Assert.AreEqual((false, "Bạn không có Vé may mắn"), (heard[0].Ok, heard[0].Text));
            Assert.IsNull(lucky.TakeResult());

            int generation = lucky.Generation;
            lucky.Reset();
            Assert.AreEqual(generation + 1, lucky.Generation);
        }

        /// <summary>
        /// Nhân vật mới được tặng 11 Vé may mắn qua API quản trị (đẩy ra rồi vào lại), Chọn ô 4 nhận một quà, Lật x10 nhận mười quà,
        /// rồi hết vé (trừ khi trúng vé).
        /// </summary>
        [Test]
        public void Tickets_flip_on_the_server()
        {
            ServerUri uri = NetKit.LiveUri();
            string admin = Environment.GetEnvironmentVariable("GAME_ADMIN_URI");
            string adminUser = Environment.GetEnvironmentVariable("GAME_ADMIN_USER");
            string adminPass = Environment.GetEnvironmentVariable("GAME_ADMIN_PASSWORD");
            if (string.IsNullOrEmpty(admin) || string.IsNullOrEmpty(adminUser) || string.IsNullOrEmpty(adminPass))
                Assert.Ignore("Chưa đặt GAME_ADMIN_URI, GAME_ADMIN_USER, GAME_ADMIN_PASSWORD: bỏ qua tặng vé");
            string user = NetKit.NewUser();
            const string pass = "matkhau-12345";
            string name = "Lật " + user.Substring(1, 6).ToUpperInvariant();
            using (var net = new NetClient(uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult reg = NetKit.Run(net, () => auth.Register(new RegisterForm
                {
                    Username = user, Password = pass, Confirm = pass, FullName = "Nguyễn Văn An", BirthDate = new DateTime(2000, 1, 31), Email = user + "@gmail.com",
                }));
                Assert.IsTrue(reg.Ok, reg.Error);
                Assert.IsEmpty(NetKit.Run(net, () => auth.Characters(reg.Session)));
                var c = new CharacterRecord
                {
                    name = name, serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                Assert.IsNull(NetKit.Run(net, () => auth.CreateCharacter(reg.Session, c)));
            }

            using (var http = new HttpClient { BaseAddress = new Uri(admin.TrimEnd('/') + "/api/v1/admin/"), Timeout = TimeSpan.FromSeconds(30) })
            {
                http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic",
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(adminUser + ":" + adminPass)));
                string found = http.GetStringAsync("players?q=" + user).GetAwaiter().GetResult();
                Match id = Regex.Match(found, "\"id\":(\\d+)");
                Assert.IsTrue(id.Success, found);
                HttpResponseMessage give = http.PostAsync($"players/{id.Groups[1].Value}/items",
                    new StringContent("{\"item\":39,\"qty\":11,\"locked\":true,\"kick\":true}", Encoding.UTF8, "application/json")).GetAwaiter().GetResult();
                Assert.IsTrue(give.IsSuccessStatusCode, give.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            }

            using (var net = new NetClient(uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                var character = new RemoteCharacter(net);
                var lucky = new RemoteLuckyFlip(net);
                var heard = new List<LuckyResult>();
                lucky.Result += heard.Add;
                AuthResult login = NetKit.Run(net, () => auth.Login(user, pass));
                Assert.IsTrue(login.Ok, login.Error);
                Assert.AreEqual(1, NetKit.Run(net, () => auth.Characters(login.Session)).Count);
                NetKit.Until(net, () => character.Capacity > 0, "Bag sau EnterGame");
                Assert.AreEqual(11, Tickets(character), "11 vé vừa tặng");

                var board = new LuckyBoard();
                board.Select(4);
                Assert.AreEqual("", board.Press(LuckyMessages.Single, (m, cell) => lucky.Send(m, cell) ? "" : "Mất kết nối"));
                NetKit.Until(net, () => heard.Count == 1, "LuckyResult Chọn");
                LuckyResult one = heard[0];
                Assert.IsTrue(one.Ok, one.Text);
                board.Result(one.Ok, one.Cell, Cards(one.Board), Cards(one.Rewards), one.Text);
                Assert.AreEqual((4, 9, 1), (one.Cell, one.Board.Count, one.Rewards.Count));
                Assert.AreEqual(one.Board[4].ItemId, one.Rewards[0].ItemId, "quà là thẻ của ô đã chọn");
                StringAssert.StartsWith("Bạn nhận được: ", one.Text);
                Assert.AreEqual(LuckyBoard.ReceivedText(Cards(one.Rewards)), one.Text, "chữ của server như client ghép");
                Assert.AreEqual((true, LuckyBoard.Continue), (board.Shown, board.ChooseLabel));
                int bonus = one.Rewards.Count(r => r.ItemId == LuckyBoard.Ticket) > 0 ? (int)one.Rewards[0].Quantity : 0;
                NetKit.Until(net, () => Tickets(character) == 10 + bonus, "BagSlots sau khi lật");

                board.Press(LuckyMessages.Batch, null); // Lật x10 lúc đang hiện kết quả: chỉ đặt lại
                board.Select(0);
                Assert.AreEqual("", board.Press(LuckyMessages.Batch, (m, cell) => lucky.Send(m, cell) ? "" : "Mất kết nối"));
                NetKit.Until(net, () => heard.Count == 2, "LuckyResult Lật x10");
                LuckyResult ten = heard[1];
                Assert.IsTrue(ten.Ok, ten.Text);
                Assert.AreEqual((LuckyMessages.Batch, 0, 9, 10), (ten.Mode, ten.Cell, ten.Board.Count, ten.Rewards.Count));
                Assert.AreEqual(ten.Board[0].ItemId, ten.Rewards[9].ItemId, "lưới trả về là của lượt cuối");
                bonus += ten.Rewards.Where(r => r.ItemId == LuckyBoard.Ticket).Sum(r => (int)r.Quantity);
                NetKit.Until(net, () => Tickets(character) == bonus, "BagSlots sau Lật x10");

                Assert.IsTrue(lucky.Send(LuckyMessages.Single, 8));
                NetKit.Until(net, () => heard.Count == 3, "LuckyResult lần ba");
                if (bonus == 0) Assert.AreEqual((false, "Bạn không có Vé may mắn"), (heard[2].Ok, heard[2].Text), "hết vé");
                else Assert.IsTrue(heard[2].Ok, "còn vé trúng được");
                Assert.IsTrue(net.Connected);
                TestContext.Out.WriteLine(one.Text);
                TestContext.Out.WriteLine(ten.Text);
            }
        }

        static int Tickets(RemoteCharacter c) => c.Bag.Where(it => it.ItemId == LuckyBoard.Ticket).Sum(it => it.Quantity);

        static List<LuckyBoard.Card> Cards(List<LuckyCard> list) =>
            list.Select(c => new LuckyBoard.Card((int)c.ItemId, c.Name, (int)c.Quantity, c.Locked)).ToList();
    }
}
