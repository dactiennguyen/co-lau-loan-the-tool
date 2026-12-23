using System.Collections.Generic;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Net;
using Games.Core.Welfare;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Phúc lợi chế độ Online (bước 6; game-server/docs/rules/welfare.md): <see cref="RemoteWelfare"/> với gói như server gửi,
    /// <see cref="WelfareBox"/> theo nút của game gốc 1.1.2 (<c>sql.a(FF)Z</c>, <c>sqy.f()</c>), <see cref="WelfareView"/> đổ bảng vào HUD,
    /// cửa sổ Phúc lợi trên một HUD thật; ca cuối trên game server thật khi có <c>GAME_SERVER_URI</c>.
    /// </summary>
    public class NetWelfareTests
    {
        static WelfareGift G(ulong xu, params (uint id, string name, int qty)[] items)
        {
            var g = new WelfareGift { XuLock = xu };
            foreach ((uint id, string name, int qty) in items) g.Items.Add(new WelfareGiftItem(id, name, qty));
            return g;
        }

        static WelfareRow Row(uint id, uint need, int status, WelfareGift g) => new WelfareRow { Id = id, Need = need, Status = status, Gift = g };

        /// <summary>Bảng như server gửi cho nhân vật cấp 80 ngày 20/11/2026, đã online 70 phút.</summary>
        internal static WelfareInfo Sample(bool checkedIn)
        {
            var info = new WelfareInfo { Month = "2026-11", CheckedToday = checkedIn, Day = 20, MonthDays = 30, Days = checkedIn ? 0x000c0000u : 0x00040000u };
            info.Gifts.Add(G(1500));
            info.Gifts.Add(G(0, (416, "Đá cấp 6", 1)));
            var level = new WelfarePart { Part = WelfareMessages.Level, Name = "Quà thăng cấp", Period = "-", Progress = 80 };
            level.Rows.Add(Row(303, 10, WelfareMessages.Claimed, G(25000)));
            level.Rows.Add(Row(307, 51, WelfareMessages.Ready, G(0, (617, "Chuyển hoá trang bị trung cấp", 1))));
            level.Rows.Add(Row(308, 75, WelfareMessages.Ready, G(0, (419, "Đá cấp 9", 3))));
            level.Rows.Add(Row(309, 101, WelfareMessages.NotYet, G(0, (36, "Bùa bảo vệ trung cấp", 1))));
            var online = new WelfarePart { Part = WelfareMessages.Online, Name = "Online mỗi ngày", Period = "2026-11-20", Progress = 70 };
            online.Rows.Add(Row(47, 30, WelfareMessages.Claimed, G(5000)));
            online.Rows.Add(Row(48, 60, WelfareMessages.Ready, G(0, (415, "Đá cấp 5", 1))));
            online.Rows.Add(Row(49, 120, WelfareMessages.NotYet, G(10000)));
            var month = new WelfarePart { Part = WelfareMessages.Month, Name = "Điểm danh tháng", Period = "2026-11", Progress = 8 };
            month.Rows.Add(Row(299, 7, WelfareMessages.Claimed, G(0, (39, "Vé may mắn", 1))));
            month.Rows.Add(Row(302, 28, WelfareMessages.NotYet, G(0, (35, "Bùa bảo vệ sơ cấp", 1), (39, "Vé may mắn", 1))));
            info.Parts.Add(month);
            info.Parts.Add(level);
            info.Parts.Add(online);
            return info;
        }

        [Test]
        public void Remote_welfare_sends_and_keeps_the_latest_board()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] payload)>();
            var w = new RemoteWelfare(router, (op, p) => { sent.Add((op, p)); return true; });
            int changed = 0;
            w.Changed += () => changed++;

            Assert.IsTrue(w.Open());
            Assert.IsTrue(w.Opening);
            Assert.IsTrue(w.Open(), "đang chờ bảng: không gửi lại");
            Assert.AreEqual(1, sent.Count);
            Assert.AreEqual((Opcodes.C2S.WelfareOpen, 0), (sent[0].op, sent[0].payload.Length));

            router.Dispatch(new Frame(Opcodes.S2C.WelfareInfo, WelfareMessages.Info(Sample(false))));
            Assert.AreEqual(1, changed);
            Assert.IsFalse(w.Opening, "có bảng thì hết chờ");
            Assert.AreEqual((20, false, 2), (w.Info.Day, w.Info.CheckedToday, w.Info.Gifts.Count));
            Assert.IsTrue(w.Open());
            Assert.AreEqual(2, sent.Count, "mở lại sau khi có bảng thì xin lại");

            Assert.IsTrue(w.CheckIn());
            Assert.AreEqual((Opcodes.C2S.WelfareCheckIn, 0), (sent[2].op, sent[2].payload.Length));
            Assert.IsTrue(w.Claim(WelfareMessages.Online, 48));
            Assert.AreEqual(Opcodes.C2S.WelfareClaim, sent[3].op);
            CollectionAssert.AreEqual(WelfareMessages.Claim(WelfareMessages.Online, 48), sent[3].payload);

            Assert.AreEqual(0, w.Dots, "chưa nhận WelfareDots: không chấm");
            router.Dispatch(new Frame(Opcodes.S2C.WelfareDots, WelfareMessages.Dots(9)));
            Assert.AreEqual((9, 2), (w.Dots, changed));

            // Kết quả tới lúc màn bản đồ ẩn: giữ theo thứ tự, lấy một lần.
            router.Dispatch(new Frame(Opcodes.S2C.WelfareResult, WelfareMessages.Result(new WelfareResult { What = 0, Ok = true, Text = "a", Pick = 1 })));
            router.Dispatch(new Frame(Opcodes.S2C.WelfareResult, WelfareMessages.Result(new WelfareResult { What = 3, Ok = true, Text = "b" })));
            CollectionAssert.AreEqual(new[] { "a", "b" }, w.TakeResults().Select(r => r.Text).ToArray());
            Assert.IsEmpty(w.TakeResults());
            var heard = new List<WelfareResult>();
            w.Result += heard.Add;
            router.Dispatch(new Frame(Opcodes.S2C.WelfareResult, WelfareMessages.Result(new WelfareResult { What = 2, Ok = false, Text = "c" })));
            Assert.AreEqual(("c", 2), (heard.Single().Text, heard.Single().What));
            Assert.IsEmpty(w.TakeResults());

            int generation = w.Generation;
            w.Reset();
            Assert.IsNull(w.Info, "đăng xuất: quên bảng của phiên cũ");
            Assert.AreEqual((0, generation + 1), (w.Dots, w.Generation), "và chấm đỏ");
        }

        [Test]
        public void Check_in_button_follows_the_original()
        {
            var box = new WelfareBox();
            int sent = 0;
            string Send() { sent++; return ""; }

            Assert.AreEqual("", box.CheckIn(true, true, Send));
            Assert.AreEqual(0, sent, "đã có tiến độ và hôm nay đã điểm danh: bỏ qua (sqbe.i && sqbe.j)");
            Assert.AreEqual("", box.CheckIn(false, true, Send));
            Assert.AreEqual(1, sent, "chưa có tiến độ thì vẫn gửi như game gốc");
            Assert.IsTrue(box.Waiting(WelfareBox.CheckInPart));
            Assert.AreEqual("", box.CheckIn(true, false, Send));
            Assert.AreEqual(1, sent, "đang chờ (sqy.g): bỏ qua");
            box.Answered();
            Assert.IsFalse(box.Any);
            Assert.AreEqual("Mất kết nối máy chủ", box.CheckIn(true, false, () => "Mất kết nối máy chủ"));
            Assert.IsFalse(box.Waiting(WelfareBox.CheckInPart), "không gửi được thì không chờ");
        }

        [Test]
        public void Claim_button_takes_one_or_all_like_sqy_f()
        {
            var box = new WelfareBox();
            var sent = new List<(int part, uint id)>();
            string Send(int part, uint id) { sent.Add((part, id)); return ""; }
            var none = new List<(long, int)> { (47, 2), (49, 0) };
            var one = new List<(long, int)> { (47, 2), (48, 1), (49, 0) };
            var two = new List<(long, int)> { (303, 2), (307, 1), (308, 1) };

            Assert.AreEqual("", box.Claim(3, false, one, Send));
            Assert.IsEmpty(sent, "chưa có tiến độ (sqy.f = 0): bỏ qua");
            Assert.AreEqual(WelfareBox.NothingReady, box.Claim(3, true, none, Send));
            Assert.AreEqual("Chưa có mốc nào nhận được.", WelfareBox.NothingReady);
            Assert.IsEmpty(sent);
            Assert.AreEqual("", box.Claim(3, true, one, Send));
            CollectionAssert.AreEqual(new[] { (3, 48u) }, sent, "một mốc: nhận đúng mốc đó (sqy.b(I) → c2s/1232)");
            Assert.AreEqual("", box.Claim(3, true, one, Send));
            Assert.AreEqual(1, sent.Count, "phần đó đang chờ: bỏ qua");
            Assert.AreEqual("", box.Claim(2, true, two, Send));
            CollectionAssert.AreEqual(new[] { (3, 48u), (2, 0u) }, sent, "phần khác chờ riêng; từ hai mốc: nhận tất cả (c2s/1233)");
            box.Answered();
            Assert.AreEqual("", box.Claim(3, true, one, Send));
            Assert.AreEqual(3, sent.Count, "hết chờ thì bấm lại được");
            Assert.AreEqual("", box.Claim(0, true, one, Send), "phần 0 là điểm danh, không phải WelfareClaim");
            Assert.AreEqual(3, sent.Count);
        }

        [Test]
        public void Board_fills_the_hud_and_drops_the_mock_data()
        {
            var s = new HudState();
            s.Welfare.LevelUpMilestones.Add(new WelfareState.Milestone { Id = 999 });
            s.Welfare.CheckinRewards.Add(new WelfareState.Reward());
            s.Welfare.Dots = WelfareMessages.DotOnline;
            s.Welfare.CheckedIn = true;
            WelfareView.Apply(s, null, 0);
            Assert.AreEqual((false, false, false, 0, 0), (s.Welfare.Dot, s.Welfare.Loaded, s.Welfare.CheckedIn, s.Welfare.LevelUpMilestones.Count, s.Welfare.CheckinRewards.Count),
                "Online chưa có bảng: không hiện dữ liệu mẫu của nguồn giả");

            s.Welfare.Spin.Start(-1, 0, "");
            Assert.AreEqual(-1, s.Welfare.Spin.Received);
            s.Welfare.Spin.Start(15, 0, "");
            WelfareView.Apply(s, null, 0);
            Assert.AreEqual(-1, s.Welfare.Spin.Received, "chưa có bảng (phiên mới) như sql.reset(): bỏ ô vừa nhận");
            s.Welfare.Spin.Start(15, 0, "");
            WelfareView.Apply(s, Sample(false), WelfareMessages.DotCheckIn);
            Assert.AreEqual((true, true, false, 15), (s.Welfare.Dot, s.Welfare.Loaded, s.Welfare.CheckedIn, s.Welfare.Spin.Received),
                "sang ngày mới game gốc vẫn giữ sql.k tới khi reset");
            Assert.AreEqual((2026, 11, 20, 30, 0x00040000), (s.Welfare.CheckinYear, s.Welfare.CheckinMonth, s.Welfare.CheckinDay, s.Welfare.CheckinDaysInMonth, s.Welfare.CheckinMask));
            Assert.AreEqual(2, s.Welfare.CheckinRewards.Count);
            Assert.AreEqual((WelfareView.XuLockItem, 1500, false), (s.Welfare.CheckinRewards[0].ItemId, s.Welfare.CheckinRewards[0].Quantity, s.Welfare.CheckinRewards[0].Locked));
            Assert.AreEqual((416, "Đá cấp 6", 1, true), (s.Welfare.CheckinRewards[1].ItemId, s.Welfare.CheckinRewards[1].Name, s.Welfare.CheckinRewards[1].Quantity, s.Welfare.CheckinRewards[1].Locked));
            CollectionAssert.AreEqual(new long[] { 303, 307, 308, 309 }, s.Welfare.LevelUpMilestones.Select(m => m.Id).ToArray());
            CollectionAssert.AreEqual(new[] { 10, 51, 75, 101 }, s.Welfare.LevelUpMilestones.Select(m => m.Need).ToArray());
            CollectionAssert.AreEqual(new[] { 2, 1, 1, 0 }, s.Welfare.LevelUpMilestones.Select(m => m.State).ToArray());
            Assert.AreEqual((25000, 1), (s.Welfare.LevelUpMilestones[0].Rewards[0].Quantity, s.Welfare.LevelUpMilestones[0].Rewards.Count));
            Assert.AreEqual(70, s.Welfare.OnlineMinutes);
            CollectionAssert.AreEqual(new[] { 30, 60, 120 }, s.Welfare.OnlineMilestones.Select(m => m.Need).ToArray());

            WelfareView.Apply(s, Sample(true), 0);
            Assert.AreEqual((false, true, 15), (s.Welfare.Dot, s.Welfare.CheckedIn, s.Welfare.Spin.Received), "đã điểm danh: giữ ô quà vừa nhận");

            Assert.IsTrue(WelfareView.Month("2026-02", out int y, out int m));
            Assert.AreEqual((2026, 2), (y, m));
            Assert.IsFalse(WelfareView.Month("-", out _, out _));
        }

        [Test]
        public void Online_source_replaces_the_mock_welfare()
        {
            var router = new PacketRouter();
            var welfare = new RemoteWelfare(router, (op, p) => true);
            var source = new RemoteWorldSource(new RemoteCharacter(router, (op, p) => true), null) { Welfare = welfare };
            var s = new HudState { Welfare = { Dots = WelfareMessages.DotOnline } };
            s.Welfare.OnlineMilestones.Add(new WelfareState.Milestone { Id = 1 });
            source.Fill(s, null);
            Assert.AreEqual((false, 0), (s.Welfare.Dot, s.Welfare.OnlineMilestones.Count));
            router.Dispatch(new Frame(Opcodes.S2C.WelfareInfo, WelfareMessages.Info(Sample(false))));
            router.Dispatch(new Frame(Opcodes.S2C.WelfareDots, WelfareMessages.Dots(WelfareMessages.DotOnline)));
            source.ApplyWelfare(s);
            Assert.AreEqual((true, 3), (s.Welfare.Dot, s.Welfare.OnlineMilestones.Count));
        }

        sealed class FakeHandler : IWelfareHandler
        {
            public readonly List<string> Calls = new List<string>();
            public void Opened() => Calls.Add("open");
            public string CheckIn() { Calls.Add("checkin"); return ""; }
            public string Claim(int part, uint id) { Calls.Add($"claim {part} {id}"); return ""; }
        }

        /// <summary>Cửa sổ Phúc lợi trên một HUD thật: xin bảng khi mở và khi hiện tab Online, nút Điểm danh / Nhận quà gửi qua handler
        /// theo luật của game gốc, vẽ lại đúng tab khi bảng đổi.</summary>
        [Test]
        public void Welfare_window_sends_through_the_handler_and_redraws()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                var h = new FakeHandler();
                hud.WelfareHandler = h;
                WelfareView.Apply(hud.State, Sample(false), WelfareMessages.DotCheckIn);
                Assert.IsTrue(hud.Open("welfare"));
                CollectionAssert.AreEqual(new[] { "open" }, h.Calls, "mở cửa sổ (tab Điểm danh): xin bảng");
                Transform win = Find(root.transform, "Welfare");
                Transform page = Find(win, "Page");
                Assert.IsTrue(Find(win, "Dot").gameObject.activeSelf, "chấm đỏ trong cửa sổ theo WelfareDots");
                Assert.AreEqual("Ngày 20", Find(page, "Day").GetComponent<Text>().text);

                Press(Find(page, "Điểm danh"));
                Press(Find(page, "Điểm danh"));
                CollectionAssert.AreEqual(new[] { "open", "checkin" }, h.Calls, "bấm lần hai lúc đang chờ: bỏ qua");

                hud.State.Welfare.Box.Answered();
                WelfareView.Apply(hud.State, Sample(true), 0);
                hud.WelfareUpdated();
                page = Find(win, "Page");
                Assert.IsNotNull(Find(page, "Đã điểm danh"), "vẽ lại tab Điểm danh khi bảng đổi");
                Assert.IsFalse(Find(win, "Dot").gameObject.activeSelf);
                Press(Find(page, "Đã điểm danh"));
                Assert.AreEqual(2, h.Calls.Count, "đã điểm danh: không gửi");

                Press(Find(win, "Online"));
                Assert.AreEqual("open", h.Calls.Last(), "hiện tab Online: xin tiến độ");
                page = Find(win, "Page");
                List<Transform> claims = All(page, "Nhận quà");
                Assert.AreEqual(2, claims.Count);
                Press(claims[0]);
                Press(claims[1]);
                CollectionAssert.AreEqual(new[] { "claim 2 0", "claim 3 48" }, h.Calls.Skip(3).ToArray(),
                    "Quà thăng cấp hai mốc: nhận tất cả; Quà online một mốc: nhận mốc 48");
                Assert.AreEqual("Hôm nay đã online 70 phút", Find(page, "Online Progress").GetComponent<Text>().text);

            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        /// <summary>Nhân vật mới mở Phúc lợi rồi điểm danh trên server thật (cần GAME_SERVER_URI; bỏ qua khi không có).</summary>
        [Test]
        public void New_character_opens_the_board_and_checks_in()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var net = new NetClient(uri))
            {
                var welfare = new RemoteWelfare(net);
                NetKit.NewCharacterInGame(net, new RemoteAuthService(net, "s1"));
                Assert.IsTrue(welfare.Open());
                NetKit.Until(net, () => welfare.Info != null, "WelfareInfo");
                CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, welfare.Info.Parts.Select(p => p.Part).ToArray());
                if (welfare.Info.Gifts.Count == 0) return; // server không khai [welfare]: điểm danh chưa mở
                Assert.IsFalse(welfare.Info.CheckedToday);
                Assert.AreNotEqual(0, welfare.Dots & WelfareMessages.DotCheckIn, "vào game khi chưa điểm danh: có chấm");
                var results = new List<WelfareResult>();
                welfare.Result += results.Add;
                Assert.IsTrue(welfare.CheckIn());
                NetKit.Until(net, () => results.Count > 0 && welfare.Info.CheckedToday, "WelfareResult + WelfareInfo");
                Assert.AreEqual((WelfareMessages.CheckIn, true), (results[0].What, results[0].Ok));
                StringAssert.StartsWith("Điểm danh ngày ", results[0].Text);
                Assert.Less(results[0].Pick, welfare.Info.Gifts.Count);
                Assert.IsTrue(net.Connected);
            }
        }

        static void Press(Transform t)
        {
            Assert.IsNotNull(t, "không thấy nút");
            Button b = t.GetComponent<Button>();
            Assert.IsNotNull(b, t.name + " không phải nút");
            b.onClick.Invoke();
        }

        static Transform Find(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform f)
                    return f;
            return null;
        }

        static List<Transform> All(Transform t, string name, List<Transform> into = null)
        {
            into = into ?? new List<Transform>();
            if (t.name == name) into.Add(t);
            foreach (Transform c in t) All(c, name, into);
            return into;
        }
    }
}
