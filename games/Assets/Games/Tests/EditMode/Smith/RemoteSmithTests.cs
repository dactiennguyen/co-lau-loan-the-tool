using System.Collections.Generic;
using Games.Core.Craft;
using Games.Core.Net;
using Games.Core.Smith;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// <see cref="RemoteSmith"/> với server có gói Refused (giao thức 19): một yêu cầu Pháp sư chờ tới SmithQuote / SmithResult, Refused đúng
    /// opcode, hạn an toàn hay mất kết nối. Trước đây Notice của việc khác (thư thưởng boss) tới lúc kết quả về chậm hơn 0,75 s được tính
    /// là lời từ chối: hộp bận đóng, người chơi bấm Bắt đầu lần nữa và trả đá, tiền hai lần. Cách đoán cũ còn dùng với server cũ
    /// (SmithTests.cs, và ca cuối ở đây).
    /// </summary>
    public class RemoteSmithTests
    {
        sealed class Rig
        {
            public readonly PacketRouter Router = new PacketRouter();
            public readonly List<int> Sent = new List<int>();
            public readonly List<(string text, bool shown)> Refused = new List<(string, bool)>();
            public readonly RemoteSmith Smith;
            public int Finished, Quoted;

            public Rig(int protocol)
            {
                Smith = new RemoteSmith(Router, (op, body) => { Sent.Add(op); return true; }, () => protocol);
                Smith.Refused += text => Refused.Add((text, Smith.RefusalShown));
                Smith.Finished += _ => Finished++;
                Smith.Quoted += _ => Quoted++;
            }

            public void Notice(string text) => Router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str(text).ToArray()));
            public void Refuse(int opcode) => Router.Dispatch(new Frame(Opcodes.S2C.Refused, SessionMessages.Refused(opcode)));
            public void Result(SmithJob job = SmithJob.Upgrade) => Router.Dispatch(new Frame(Opcodes.S2C.SmithResult,
                SmithMessages.Result(new SmithResult { Job = job, Success = true, Text = "x" })));
            public void Quote(SmithJob job = SmithJob.Upgrade) => Router.Dispatch(new Frame(Opcodes.S2C.SmithQuote,
                SmithMessages.Quote(new SmithQuote { Job = job, Ready = true, Text = "ok" })));
        }

        static SmithRequest Upgrade(bool start) => new SmithRequest { Job = SmithJob.Upgrade, Start = start, Item = 1 };

        const string Mail = "Thưởng Boss đã gửi vào hộp thư", NoXu = "Không đủ Xu";

        [Test]
        public void A_gem_request_waits_for_its_answer_and_never_times_out()
        {
            var rig = new Rig(Opcodes.ProtocolVersion);
            var gem = new SmithRequest { Job = SmithJob.StarUp, Start = true, Item = 1, Seq = 3 };
            Assert.IsTrue(rig.Smith.Send(gem));
            Assert.AreEqual(Opcodes.C2S.SmithGem, rig.Sent[0]);
            // Server chậm: không có lời "không có trả lời", kết quả về muộn vẫn là của yêu cầu này (không phải trả lời trễ gán cho yêu cầu sau).
            rig.Smith.Tick(CraftSpec.AnswerWait * 10);
            Assert.AreEqual(1, rig.Smith.Pending);
            CollectionAssert.IsEmpty(rig.Refused);
            rig.Result(SmithJob.StarUp);
            Assert.AreEqual((1, 0), (rig.Finished, rig.Smith.Pending));
            // Mất kết nối lúc đang chờ: vẫn nhả như mọi yêu cầu.
            rig.Smith.Send(gem);
            rig.Smith.Reset();
            rig.Smith.Tick(0.1f);
            Assert.AreEqual(1, rig.Refused.Count);
            Assert.AreEqual(0, rig.Smith.Pending);
        }

        [Test]
        public void A_late_answer_of_an_expired_request_does_not_take_a_gem_request_place()
        {
            var rig = new Rig(Opcodes.ProtocolVersion);
            rig.Smith.Send(new SmithRequest { Job = SmithJob.Fuse });         // Luyện đá hỏi giá, quá hạn
            rig.Smith.Send(new SmithRequest { Job = SmithJob.Inlay, Item = 1 }); // Khảm hỏi giá, không bao giờ quá hạn
            rig.Smith.Tick(CraftSpec.AnswerWait + 1);
            Assert.AreEqual(1, rig.Smith.Pending, "chỉ còn yêu cầu bảo thạch");
            rig.Quote(SmithJob.Fuse); // báo giá Luyện đá về trễ
            Assert.AreEqual(1, rig.Smith.Pending, "báo giá trễ của Luyện đá không lấy chỗ của Khảm");
            rig.Quote(SmithJob.Inlay);
            Assert.AreEqual(0, rig.Smith.Pending);
            rig.Smith.Send(new SmithRequest { Job = SmithJob.Unsocket, Start = true, Item = 1 });
            rig.Refuse(Opcodes.C2S.SmithGem);
            Assert.AreEqual(1, rig.Refused.Count, "lời từ chối Tháo khớp đúng yêu cầu, hộp bận được nhả");
        }

        [Test]
        public void A_refusal_says_which_request_it_is_for()
        {
            var rig = new Rig(Opcodes.ProtocolVersion);
            var opcodes = new List<int>();
            rig.Smith.Refused += _ => opcodes.Add(rig.Smith.RefusedOpcode);
            rig.Smith.Send(new SmithRequest { Job = SmithJob.RingMerge, Start = true });
            rig.Smith.Send(new SmithRequest { Job = SmithJob.Inlay, Start = true, Item = 1 });
            rig.Refuse(Opcodes.C2S.SmithGem);
            rig.Smith.Tick(CraftSpec.AnswerWait + 1); // Ghép Nhẫn quá hạn, việc bảo thạch không bao giờ
            rig.Smith.Send(new SmithRequest { Job = SmithJob.Inlay, Start = true, Item = 1 });
            rig.Smith.Reset();
            rig.Smith.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.SmithGem, Opcodes.C2S.SmithRingMerge, 0 }, opcodes, "từ chối, quá hạn, mất kết nối (0)");
        }

        [Test]
        public void An_unrelated_notice_and_a_late_result_keep_the_request_pending()
        {
            var rig = new Rig(Opcodes.RefusedProtocol);
            Assert.IsTrue(rig.Smith.Send(Upgrade(true)));
            Assert.AreEqual(Opcodes.C2S.SmithUpgrade, rig.Sent[0]);
            rig.Notice(Mail);
            // Kết quả về chậm hơn nhiều so với hạn đoán cũ: vẫn chờ, không có lời từ chối.
            rig.Smith.Tick(CraftSpec.RejectWait * 4);
            rig.Notice(Mail);
            rig.Smith.Tick(CraftSpec.AnswerWait / 2);
            Assert.AreEqual(1, rig.Smith.Pending);
            CollectionAssert.IsEmpty(rig.Refused);

            rig.Result();
            Assert.AreEqual(1, rig.Finished);
            Assert.AreEqual(0, rig.Smith.Pending);
            rig.Smith.Tick(CraftSpec.AnswerWait * 2);
            CollectionAssert.IsEmpty(rig.Refused, "đã có kết quả: không có lời từ chối nào về sau");
        }

        [Test]
        public void Refused_of_the_request_reports_the_notice_once()
        {
            var rig = new Rig(Opcodes.RefusedProtocol);
            rig.Smith.Send(Upgrade(true));
            rig.Notice(Mail);
            rig.Notice(NoXu);
            rig.Refuse(Opcodes.C2S.SmithUpgrade);
            // Lời là Notice ngay trước Refused, đã hiện qua RemoteWorld: cửa sổ không báo lại.
            CollectionAssert.AreEqual(new[] { (NoXu, true) }, rig.Refused);
            Assert.AreEqual(0, rig.Smith.Pending);

            rig.Refuse(Opcodes.C2S.SmithUpgrade);
            rig.Smith.Tick(CraftSpec.AnswerWait * 2);
            Assert.AreEqual(1, rig.Refused.Count, "báo một lần");
        }

        [Test]
        public void Refused_of_another_opcode_is_ignored()
        {
            var rig = new Rig(Opcodes.RefusedProtocol);
            rig.Smith.Send(Upgrade(true));
            rig.Notice("Hãy lại gần Lợn Rừng để thách đấu");
            rig.Refuse(Opcodes.C2S.Challenge);
            rig.Refuse(Opcodes.C2S.SmithFuse);
            rig.Smith.Tick(1);
            Assert.AreEqual(1, rig.Smith.Pending);
            CollectionAssert.IsEmpty(rig.Refused);
            rig.Result();
            Assert.AreEqual(1, rig.Finished);
            Assert.AreEqual(0, rig.Smith.Pending);
        }

        [Test]
        public void A_quote_and_a_start_are_answered_in_the_order_sent()
        {
            var rig = new Rig(Opcodes.RefusedProtocol);
            rig.Smith.Send(Upgrade(false));
            rig.Smith.Send(Upgrade(true));
            Assert.AreEqual(2, rig.Smith.Pending);
            rig.Quote();
            Assert.AreEqual(1, rig.Smith.Pending);
            rig.Notice(NoXu);
            rig.Refuse(Opcodes.C2S.SmithUpgrade);
            Assert.AreEqual(0, rig.Smith.Pending);
            Assert.AreEqual(1, rig.Quoted);
            CollectionAssert.AreEqual(new[] { (NoXu, true) }, rig.Refused);
        }

        [Test]
        public void The_safety_timeout_reports_no_answer()
        {
            var rig = new Rig(Opcodes.RefusedProtocol);
            rig.Smith.Send(Upgrade(true));
            rig.Notice(Mail);
            rig.Smith.Tick(CraftSpec.AnswerWait - 1);
            CollectionAssert.IsEmpty(rig.Refused);
            rig.Smith.Tick(1);
            // Lời của client, chưa hiện ở đâu: cửa sổ tự báo.
            CollectionAssert.AreEqual(new[] { (CraftSpec.NoAnswer, false) }, rig.Refused);
            Assert.AreEqual(0, rig.Smith.Pending);
            rig.Smith.Tick(CraftSpec.AnswerWait);
            Assert.AreEqual(1, rig.Refused.Count, "báo một lần");

            // Kết quả về sau khi đã thôi chờ vẫn tới cửa sổ, không làm lệch số đang chờ.
            rig.Result();
            Assert.AreEqual(1, rig.Finished);
            Assert.AreEqual(0, rig.Smith.Pending);
        }

        [Test]
        public void A_lost_connection_releases_the_open_window_without_a_second_message()
        {
            var rig = new Rig(Opcodes.RefusedProtocol);
            rig.Smith.Send(Upgrade(true));
            rig.Smith.Reset();
            Assert.AreEqual(0, rig.Smith.Pending);
            CollectionAssert.IsEmpty(rig.Refused, "Reset không gọi cửa sổ");
            rig.Smith.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { (CraftSpec.Lost, true) }, rig.Refused);
            rig.Smith.Tick(CraftSpec.AnswerWait * 2);
            Assert.AreEqual(1, rig.Refused.Count);

            // Cửa sổ đã đóng lúc mất kết nối (không ai đếm): yêu cầu của phiên mới không bị báo thay.
            rig.Refused.Clear();
            rig.Smith.Send(Upgrade(true));
            rig.Smith.Reset();
            rig.Smith.Send(Upgrade(true));
            rig.Smith.Tick(0.1f);
            CollectionAssert.IsEmpty(rig.Refused);
            Assert.AreEqual(1, rig.Smith.Pending);

            // Không có gì đang chờ lúc mất kết nối: không báo gì.
            rig.Result();
            rig.Smith.Reset();
            rig.Smith.Tick(0.1f);
            CollectionAssert.IsEmpty(rig.Refused);
        }

        /// <summary>Server cũ không gửi Refused: Notice lúc đang chờ vẫn là lời từ chối sau hạn chờ cũ, như trước.</summary>
        [Test]
        public void An_old_server_still_refuses_by_notice_and_timing()
        {
            var rig = new Rig(Opcodes.RefusedProtocol - 1);
            rig.Smith.Send(Upgrade(true));
            rig.Notice(NoXu);
            rig.Smith.Tick(CraftSpec.RejectWait / 2);
            CollectionAssert.IsEmpty(rig.Refused);
            rig.Smith.Tick(CraftSpec.RejectWait);
            CollectionAssert.AreEqual(new[] { (NoXu, true) }, rig.Refused);
            Assert.AreEqual(0, rig.Smith.Pending);

            // Không có hạn an toàn, mất kết nối không báo: như bản trước.
            rig.Refused.Clear();
            rig.Smith.Send(Upgrade(true));
            rig.Smith.Tick(CraftSpec.AnswerWait * 2);
            Assert.AreEqual(1, rig.Smith.Pending);
            rig.Smith.Reset();
            rig.Smith.Tick(1);
            CollectionAssert.IsEmpty(rig.Refused);
            Assert.AreEqual(0, rig.Smith.Pending);
        }
        [Test]
        public void Auto_stones_only_after_the_server_says_it_can()
        {
            var rig = new Rig(Opcodes.ProtocolVersion);
            var picks = new List<SmithAutoPick>();
            rig.Smith.AutoPicked += picks.Add;

            // Server cũ không gửi SmithFeatures: không hiện nút, không gửi gói lạ (server cũ cắt kết nối).
            Assert.IsFalse(rig.Smith.CanAutoStones);
            Assert.IsFalse(rig.Smith.AutoStones(1, false));
            CollectionAssert.IsEmpty(rig.Sent);

            rig.Router.Dispatch(new Frame(Opcodes.S2C.SmithFeatures, SmithMessages.Features(SmithMessages.FeatureAutoStones)));
            Assert.IsTrue(rig.Smith.CanAutoStones);
            Assert.IsTrue(rig.Smith.AutoStones(1, true));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.SmithAutoStones }, rig.Sent);
            Assert.AreEqual(1, rig.Smith.Pending);

            var answer = new SmithAutoPick { Item = 1, Rate = 65, Best = true };
            answer.Picks.Add((15, 2));
            rig.Router.Dispatch(new Frame(Opcodes.S2C.SmithAutoStones, SmithMessages.AutoStones(answer)));
            Assert.AreEqual(0, rig.Smith.Pending);
            Assert.AreEqual(1, picks.Count);
            Assert.AreEqual((1, 65, true), (picks[0].Item, picks[0].Rate, picks[0].Best));
            CollectionAssert.AreEqual(new[] { (15, 2) }, picks[0].Picks);

            // Nối lại tới server khác: chờ cờ mới.
            rig.Smith.Reset();
            Assert.IsFalse(rig.Smith.CanAutoStones);
        }
    }
}
