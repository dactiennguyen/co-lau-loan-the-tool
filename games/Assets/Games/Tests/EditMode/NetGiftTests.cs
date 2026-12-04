using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.GiftCode;
using Games.Core.Net;
using Games.Core.Welfare;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Mã quà tặng (bước 6): <see cref="GiftCodeBox"/> theo <c>com.g.g.sqn</c> của game gốc, <see cref="RemoteWelfare"/> với gói như
    /// server gửi; ca cuối trên game server thật khi có <c>GAME_SERVER_URI</c>.
    /// </summary>
    public class NetGiftTests
    {
        [Test]
        public void Box_follows_the_original_tab()
        {
            var box = new GiftCodeBox();
            var sent = new List<string>();
            string Send(string code) { sent.Add(code); return ""; }

            Assert.IsFalse(box.Submit("   ", Send));
            Assert.AreEqual((GiftCodeSpec.Empty, false), (box.Message, box.Ok), "ô trống: lời đỏ, không gửi");
            Assert.IsEmpty(sent);

            Assert.IsTrue(box.Submit("  denbu ", Send));
            CollectionAssert.AreEqual(new[] { "DENBU" }, sent, "cắt dấu cách, chữ hoa");
            Assert.AreEqual(("", true, false), (box.Message, box.Waiting, box.CanPress), "gửi: xoá lời, chờ, nút mờ");
            Assert.IsFalse(box.Submit("KHAC", Send), "đang chờ thì bỏ qua");
            Assert.AreEqual(1, sent.Count);

            int cleared = box.Cleared;
            box.Result(false, "Mã không tồn tại");
            Assert.AreEqual(("Mã không tồn tại", false, false, cleared), (box.Message, box.Ok, box.Waiting, box.Cleared), "lỗi: lời đỏ, giữ ô");
            Assert.IsFalse(box.CanPress, "khoá 2 giây sau kết quả");
            box.Tick(1.9f);
            Assert.IsFalse(box.CanPress);
            box.Tick(0.2f);
            Assert.IsTrue(box.CanPress);

            Assert.IsTrue(box.Submit("TANTHU", Send));
            box.Result(true, "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư");
            Assert.AreEqual((true, cleared + 1), (box.Ok, box.Cleared), "được: lời xanh, xoá ô");

            box.Tick(5);
            Assert.IsFalse(box.Submit("X", c => "Mất kết nối máy chủ"));
            Assert.AreEqual(("Mất kết nối máy chủ", false, false), (box.Message, box.Ok, box.Waiting), "gửi lỗi: báo lời đỏ, không chờ");
            Assert.IsFalse(box.Submit("X", null));
            Assert.AreEqual(GiftCodeSpec.NotConnected, box.Message, "Offline");
        }

        [Test]
        public void Welfare_keeps_a_result_nobody_heard()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] payload)>();
            var welfare = new RemoteWelfare(router, (op, payload) => { sent.Add((op, payload)); return true; });
            Assert.IsTrue(welfare.SendGiftCode("TANTHU"));
            Assert.AreEqual(Opcodes.C2S.GiftCode, sent[0].op);
            CollectionAssert.AreEqual(GiftMessages.GiftCode("TANTHU"), sent[0].payload);

            router.Dispatch(new Frame(Opcodes.S2C.GiftCodeResult, GiftMessages.GiftCodeResult(false, "Mã không tồn tại")));
            Assert.AreEqual((false, "Mã không tồn tại"), welfare.TakeGiftResult());
            Assert.IsNull(welfare.TakeGiftResult());

            var heard = new List<(bool, string)>();
            welfare.GiftCodeResult += (ok, text) => heard.Add((ok, text));
            router.Dispatch(new Frame(Opcodes.S2C.GiftCodeResult, GiftMessages.GiftCodeResult(true, "Được")));
            CollectionAssert.AreEqual(new[] { (true, "Được") }, heard);
            Assert.IsNull(welfare.TakeGiftResult());

            int generation = welfare.Generation;
            welfare.Reset();
            Assert.AreEqual(generation + 1, welfare.Generation);
        }

        /// <summary>Nhân vật mới nhập một mã không có: server trả lỗi "Mã không tồn tại" (game-server/docs/rules/giftcode.md).</summary>
        [Test]
        public void Unknown_code_is_refused_by_the_server()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var net = new NetClient(uri))
            {
                var welfare = new RemoteWelfare(net);
                NetKit.NewCharacterInGame(net, new RemoteAuthService(net, "s1"));
                var box = new GiftCodeBox();
                welfare.GiftCodeResult += box.Result;
                Assert.IsTrue(box.Submit("  khong-co-ma-nay ", code => welfare.SendGiftCode(code) ? "" : "Mất kết nối"));
                NetKit.Until(net, () => !box.Waiting, "GiftCodeResult");
                Assert.AreEqual((false, "Mã không tồn tại"), (box.Ok, box.Message));
                Assert.IsTrue(net.Connected);
            }
        }
    }
}
