using System.Collections.Generic;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// <see cref="PendingRequests"/> (giao thức 19, game-server/docs/rules/protocol.md#từ-chối-một-yêu-cầu): một yêu cầu chỉ hết chờ khi có
    /// kết quả, Refused đúng opcode, quá hạn an toàn hay mất kết nối; Notice không bao giờ làm hết chờ.
    /// </summary>
    public class PendingRequestsTests
    {
        const double Timeout = 15;

        sealed class Rig
        {
            public readonly PacketRouter Router = new PacketRouter();
            public readonly PendingRequests Requests;
            public readonly List<(int opcode, string text)> Refused = new List<(int, string)>();
            public readonly List<int> TimedOut = new List<int>();
            public double Now;

            public Rig()
            {
                Requests = new PendingRequests(Router, () => Now, Timeout);
                Requests.Refused += (opcode, text) => Refused.Add((opcode, text));
                Requests.TimedOut += TimedOut.Add;
            }

            public void Notice(string text) => Router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str(text).ToArray()));
            public void Refuse(int opcode) => Router.Dispatch(new Frame(Opcodes.S2C.Refused, SessionMessages.Refused(opcode)));
        }

        [Test]
        public void Refused_has_the_bytes_of_the_protocol()
        {
            CollectionAssert.AreEqual(new byte[] { 0, 110 }, SessionMessages.Refused(Opcodes.C2S.SmithUpgrade));
            Assert.AreEqual(Opcodes.C2S.SmithUpgrade, SessionMessages.Refused(new byte[] { 0, 110 }));
            Assert.AreEqual(254, Opcodes.S2C.Refused);
            Assert.AreEqual(19, Opcodes.RefusedProtocol);
            Assert.LessOrEqual(Opcodes.MinServerProtocol, Opcodes.ProtocolVersion);
        }

        [Test]
        public void A_request_that_does_not_expire_waits_until_answered()
        {
            var rig = new Rig();
            rig.Requests.Sent(Opcodes.C2S.SmithGem, expires: false);
            rig.Now = Timeout * 10;
            rig.Requests.Expire();
            CollectionAssert.IsEmpty(rig.TimedOut);
            Assert.AreEqual(1, rig.Requests.Count);
            // Yêu cầu thường gửi sau vẫn có hạn của nó; cái không hạn vẫn chờ.
            rig.Requests.Sent(Opcodes.C2S.SmithUpgrade);
            rig.Now += Timeout;
            rig.Requests.Expire();
            Assert.AreEqual(1, rig.Requests.Count);
            Assert.IsTrue(rig.Requests.IsWaiting(Opcodes.C2S.SmithGem));
            Assert.IsTrue(rig.Requests.Answered());
            Assert.AreEqual(0, rig.Requests.Count);
        }

        [Test]
        public void A_notice_never_ends_the_wait()
        {
            var rig = new Rig();
            rig.Requests.Sent(Opcodes.C2S.SmithUpgrade);
            rig.Notice("Thưởng Boss đã gửi vào hộp thư");
            rig.Now = Timeout - 1;
            rig.Requests.Expire();
            Assert.IsTrue(rig.Requests.IsWaiting(Opcodes.C2S.SmithUpgrade));
            Assert.AreEqual(1, rig.Requests.Count);
            CollectionAssert.IsEmpty(rig.Refused);
            CollectionAssert.IsEmpty(rig.TimedOut);

            Assert.IsTrue(rig.Requests.Answered(Opcodes.C2S.SmithUpgrade));
            Assert.IsFalse(rig.Requests.Any);
            Assert.IsFalse(rig.Requests.Answered(Opcodes.C2S.SmithUpgrade), "không còn gì chờ");
            rig.Now = Timeout * 3;
            rig.Requests.Expire();
            CollectionAssert.IsEmpty(rig.TimedOut, "đã có kết quả: không báo hết hạn");
        }

        [Test]
        public void Refused_ends_the_wait_of_its_opcode_with_the_notice_just_before_it()
        {
            var rig = new Rig();
            rig.Notice("Notice trước khi gửi: không phải lời của yêu cầu");
            rig.Requests.Sent(Opcodes.C2S.SmithUpgrade);
            rig.Requests.Sent(Opcodes.C2S.Craft);

            // Refused của opcode không chờ ở đây (tính năng khác): bỏ qua.
            rig.Notice("Hãy lại gần Lợn Rừng để thách đấu");
            rig.Refuse(Opcodes.C2S.Challenge);
            CollectionAssert.IsEmpty(rig.Refused);
            Assert.AreEqual(2, rig.Requests.Count);

            rig.Notice("Thưởng Boss đã gửi vào hộp thư");
            rig.Notice("Không đủ Xu");
            rig.Refuse(Opcodes.C2S.Craft);
            CollectionAssert.AreEqual(new[] { (Opcodes.C2S.Craft, "Không đủ Xu") }, rig.Refused);
            Assert.IsFalse(rig.Requests.IsWaiting(Opcodes.C2S.Craft));
            Assert.IsTrue(rig.Requests.IsWaiting(Opcodes.C2S.SmithUpgrade));

            // Refused lần hai của cùng opcode khi không còn yêu cầu nào của nó: bỏ qua.
            rig.Refuse(Opcodes.C2S.Craft);
            Assert.AreEqual(1, rig.Refused.Count);

            // Refused không có Notice ngay trước: lời rỗng (lời cũ đã dùng cho lần từ chối trước).
            rig.Refuse(Opcodes.C2S.SmithUpgrade);
            Assert.AreEqual((Opcodes.C2S.SmithUpgrade, ""), rig.Refused[1]);
            Assert.IsFalse(rig.Requests.Any);
        }

        [Test]
        public void Two_requests_of_one_opcode_are_answered_in_the_order_sent()
        {
            var rig = new Rig();
            rig.Requests.Sent(Opcodes.C2S.SmithUpgrade);
            rig.Now = 2;
            rig.Requests.Sent(Opcodes.C2S.SmithUpgrade);
            Assert.IsTrue(rig.Requests.Answered());
            Assert.AreEqual(1, rig.Requests.Count);
            rig.Notice("Không đủ Xu");
            rig.Refuse(Opcodes.C2S.SmithUpgrade);
            CollectionAssert.AreEqual(new[] { (Opcodes.C2S.SmithUpgrade, "Không đủ Xu") }, rig.Refused);
            Assert.IsFalse(rig.Requests.Any);
            Assert.IsFalse(rig.Requests.Answered());
        }

        [Test]
        public void The_safety_timeout_reports_once_when_nothing_is_left_waiting()
        {
            var rig = new Rig();
            rig.Requests.Sent(Opcodes.C2S.SmithUpgrade);
            rig.Now = Timeout - 0.01;
            rig.Requests.Expire();
            CollectionAssert.IsEmpty(rig.TimedOut);
            rig.Now = Timeout;
            rig.Requests.Expire();
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.SmithUpgrade }, rig.TimedOut);
            Assert.IsFalse(rig.Requests.Any);
            rig.Now = Timeout * 2;
            rig.Requests.Expire();
            Assert.AreEqual(1, rig.TimedOut.Count, "báo một lần");

            // Yêu cầu cũ quá hạn khi yêu cầu mới hơn còn hạn: bỏ im lặng, người nghe không nhả lần chờ còn hạn.
            rig.TimedOut.Clear();
            rig.Requests.Sent(Opcodes.C2S.SmithUpgrade);
            rig.Now += Timeout - 1;
            rig.Requests.Sent(Opcodes.C2S.SmithUpgrade);
            rig.Now += 1;
            rig.Requests.Expire();
            CollectionAssert.IsEmpty(rig.TimedOut);
            Assert.AreEqual(1, rig.Requests.Count);
            rig.Now += Timeout;
            rig.Requests.Expire();
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.SmithUpgrade }, rig.TimedOut);

            // Refused tới sau khi đã hết hạn: không còn yêu cầu nào, bỏ qua.
            rig.Notice("Không đủ Xu");
            rig.Refuse(Opcodes.C2S.SmithUpgrade);
            CollectionAssert.IsEmpty(rig.Refused);
        }

        [Test]
        public void A_lost_connection_forgets_every_wait_without_reporting()
        {
            var rig = new Rig();
            rig.Requests.Sent(Opcodes.C2S.SmithUpgrade);
            rig.Requests.Sent(Opcodes.C2S.Craft);
            rig.Notice("Không đủ Xu");
            Assert.AreEqual(2, rig.Requests.Clear());
            Assert.IsFalse(rig.Requests.Any);
            Assert.AreEqual(0, rig.Requests.Clear());
            rig.Now = Timeout * 2;
            rig.Requests.Expire();
            rig.Refuse(Opcodes.C2S.Craft);
            CollectionAssert.IsEmpty(rig.TimedOut);
            CollectionAssert.IsEmpty(rig.Refused);

            // Lời của phiên cũ không dính sang yêu cầu của phiên mới.
            rig.Requests.Sent(Opcodes.C2S.Craft);
            rig.Refuse(Opcodes.C2S.Craft);
            Assert.AreEqual((Opcodes.C2S.Craft, ""), rig.Refused[0]);
        }
    }
}
