using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Net;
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

        static LuckyBoard.MilestoneEvent Event(LuckyEventState state, int flips, params (int need, bool sent)[] rows)
        {
            var list = rows.Select((r, i) => new LuckyBoard.Milestone(i + 1, r.need, r.sent, new[] { C(415, "Đá cấp 5", 2) })).ToList();
            return new LuckyBoard.MilestoneEvent(state, 1_796_176_800_000, 1_796_781_600_000, flips, list);
        }

        [Test]
        public void Board_keeps_the_milestone_event_and_the_chosen_chest()
        {
            var board = new LuckyBoard();
            Assert.IsFalse(board.Event.Shown, "chưa có gói: không hiện gì");
            Assert.IsNull(board.ChosenMilestone);

            int version = board.Version;
            board.SetEvent(Event(LuckyEventState.Running, 23, (20, true), (50, false), (100, false)));
            Assert.Greater(board.Version, version);
            Assert.IsTrue(board.Event.Shown);
            Assert.AreEqual("23/50", board.FlipCount, "đã lật / mốc kế");
            Assert.AreEqual("Đã lật 23/50 lượt · Kết thúc: 09:00 09/12", board.StatusLine(false));
            Assert.AreEqual("Đã lật 23/50 lượt\nKết thúc: 09:00 09/12", board.StatusLine(true));
            Assert.AreEqual(50, board.ShownMilestone.Need, "chưa chọn ô, chưa chạm rương: khung hiện quà mốc kế chưa đạt");
            Assert.AreEqual("Kết thúc: 09:00 09/12", board.TimeLine, "giờ Việt Nam");
            Assert.AreEqual((true, false), (board.Event.Reached(board.Event.Milestones[0]), board.Event.Reached(board.Event.Milestones[1])));

            board.Select(4);
            Assert.AreEqual(50, board.ShownMilestone?.Need, "ô úp đang chọn (chưa có món): vẫn quà mốc kế");
            board.SelectChest(1);
            Assert.AreEqual((1, 50), (board.Chest, board.ChosenMilestone.Need));
            board.SelectChest(2);
            Assert.AreEqual(100, board.ShownMilestone.Need, "chạm rương: quà của rương đó");
            board.SelectChest(2);
            board.Result(true, 4, Enumerable.Range(0, LuckyBoard.Cells).Select(i => new LuckyBoard.Card(415, "Đá cấp 5", 1, true)).ToArray(), null, "");
            Assert.IsNull(board.ShownMilestone, "ô đang chọn có món: khung hiện thẻ của ô");
            board.SelectChest(1);
            Assert.AreEqual(50, board.ShownMilestone.Need, "chạm rương thắng thẻ của ô");
            board.Reset();
            board.SetEvent(Event(LuckyEventState.Running, 120, (20, true), (50, true), (100, true)));
            Assert.AreEqual((100, "120/100"), (board.ShownMilestone.Need, board.FlipCount), "đạt hết: mốc cuối");
            board.SetEvent(Event(LuckyEventState.Running, 23, (20, true), (50, false), (100, false)));
            board.Select(4);
            board.SelectChest(1);
            Assert.AreEqual((1, 50), (board.Chest, board.ChosenMilestone.Need));
            Assert.AreEqual("Quà mốc 50 lượt", LuckyBoard.GiftTitle(board.ChosenMilestone));
            Assert.AreEqual("Quà mốc 20 lượt: đã gửi vào Hòm thư", LuckyBoard.GiftTitle(board.Event.Milestones[0]));
            board.Select(4);
            Assert.AreEqual((-1, 4), (board.Chest, board.Selected), "chạm lại ô đang chọn: khung về thẻ của ô");
            board.SelectChest(0);
            board.SelectChest(0);
            Assert.AreEqual(-1, board.Chest, "chạm lại rương đang chọn: bỏ chọn");
            board.SelectChest(7);
            Assert.AreEqual(-1, board.Chest, "rương không có");

            board.SelectChest(2);
            board.SetEvent(Event(LuckyEventState.Running, 23, (20, true)));
            Assert.AreEqual(-1, board.Chest, "mốc bị bỏ: thôi chọn");
            board.SelectChest(0);
            board.Reset();
            Assert.AreEqual(-1, board.Chest, "đặt lại cửa sổ: thôi chọn rương, giữ đợt");
            Assert.IsTrue(board.Event.Shown);

            board.SetEvent(Event(LuckyEventState.Upcoming, 0, (20, false)));
            Assert.AreEqual("Chưa bắt đầu, mở lúc 09:00 02/12", board.TimeLine);
            board.SetEvent(Event(LuckyEventState.Ended, 5, (20, false)));
            Assert.AreEqual("Đợt sự kiện đã kết thúc", board.TimeLine);
            Assert.IsFalse(Event(LuckyEventState.Off, 0, (20, false)).Shown, "trạng thái tắt: không hiện");
            Assert.IsFalse(Event(LuckyEventState.Running, 0).Shown, "không có mốc: không hiện");

            board.Drop();
            Assert.IsFalse(board.Event.Shown, "mất kết nối: quên đợt của phiên cũ");
            board.SetEvent(null);
            Assert.AreSame(LuckyBoard.MilestoneEvent.None, board.Event);
        }

        [Test]
        public void Progress_fills_piecewise_between_evenly_spaced_chests()
        {
            Assert.AreEqual(0f, Event(LuckyEventState.Running, 0, (20, false), (50, false)).Progress());
            Assert.AreEqual(0.25f, Event(LuckyEventState.Running, 10, (20, false), (50, false)).Progress(), 1e-5, "nửa đoạn đầu");
            Assert.AreEqual(0.5f, Event(LuckyEventState.Running, 20, (20, true), (50, false)).Progress(), 1e-5, "đúng rương đầu");
            Assert.AreEqual(0.75f, Event(LuckyEventState.Running, 35, (20, true), (50, false)).Progress(), 1e-5);
            Assert.AreEqual(1f, Event(LuckyEventState.Running, 80, (20, true), (50, true)).Progress());
            Assert.AreEqual(0f, Event(LuckyEventState.Running, 5).Progress(), "không có mốc");
            Assert.IsTrue(Event(LuckyEventState.Running, 3, (20, true)).Reached(Event(LuckyEventState.Running, 3, (20, true)).Milestones[0]),
                "server đã gửi (mốc bị hạ số lượt) thì coi như đạt");
            LuckyBoard.MilestoneEvent ended = Event(LuckyEventState.Ended, 30, (20, true), (25, false));
            Assert.AreEqual((true, false), (ended.Reached(ended.Milestones[0]), ended.Reached(ended.Milestones[1])),
                "đợt đã kết thúc: đủ lượt mà server chưa gửi (mốc sửa sau khi hết đợt) thì rương đóng");
            Assert.AreEqual(1f, ended.Progress(), 1e-5, "thanh dừng ở rương đóng (rương cuối), không lố");
            LuckyBoard.MilestoneEvent endedMid = Event(LuckyEventState.Ended, 30, (10, true), (20, false), (25, true));
            Assert.AreEqual(2f / 3, endedMid.Progress(), 1e-5, "thanh dừng ở rương 20 chưa gửi");
            Assert.AreEqual(20, endedMid.Next().Need);
        }

        [Test]
        public void Vn_time_is_utc_plus_seven()
        {
            Assert.AreEqual("09:00 02/12", LuckyBoard.VnTime(1_796_176_800_000));
            Assert.AreEqual("00:00 01/01", LuckyBoard.VnTime(1_798_736_400_000), "17:00 UTC 31/12 là 0 giờ hôm sau ở Việt Nam");
        }

        [Test]
        public void Remote_keeps_the_latest_milestones_and_asks_for_them()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] payload)>();
            var lucky = new RemoteLuckyFlip(router, (op, payload) => { sent.Add((op, payload)); return true; });
            Assert.AreSame(LuckyEventInfo.Off, lucky.Event);
            Assert.IsTrue(lucky.RequestMilestones());
            Assert.AreEqual(Opcodes.C2S.LuckyMilestones, sent[0].op);
            Assert.IsEmpty(sent[0].payload);

            var info = new LuckyEventInfo(LuckyEventState.Running, 1000, 9000, 12,
                new[] { new LuckyMilestone(3, 10, true, new[] { new LuckyCard(41, "Xu khóa", 500, false) }) });
            router.Dispatch(new Frame(Opcodes.S2C.LuckyMilestones, LuckyMessages.Milestones(info)));
            Assert.AreEqual((LuckyEventState.Running, 12u, 1), (lucky.Event.State, lucky.Event.Flips, lucky.Event.Milestones.Count), "giữ cả khi chưa ai nghe (gói lúc vào game)");

            var heard = new List<LuckyEventInfo>();
            lucky.MilestonesChanged += heard.Add;
            router.Dispatch(new Frame(Opcodes.S2C.LuckyMilestones, LuckyMessages.Milestones(LuckyEventInfo.Off)));
            Assert.AreEqual(1, heard.Count);
            Assert.AreEqual(LuckyEventState.Off, lucky.Event.State);

            router.Dispatch(new Frame(Opcodes.S2C.LuckyMilestones, LuckyMessages.Milestones(info)));
            lucky.Reset();
            Assert.AreSame(LuckyEventInfo.Off, lucky.Event, "phiên mới: quên đợt cũ");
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
            string name = "Lat" + user.Substring(1, 6).ToUpperInvariant();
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
                http.DefaultRequestHeaders.Authorization = NetKit.AdminBearer(admin, adminUser, adminPass);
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
