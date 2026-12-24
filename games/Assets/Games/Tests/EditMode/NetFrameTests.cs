using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Khung gói, URI server, router và các gói phiên (Core/Net), không cần mạng.</summary>
    public class NetFrameTests
    {
        static List<Frame> Decode(FrameDecoder d, byte[] bytes)
        {
            var output = new List<Frame>();
            d.Feed(bytes, 0, bytes.Length, output);
            return output;
        }

        [Test]
        public void HelloHasTheBytesOfTheProtocol()
        {
            // [u32 N = 4][u16 opcode 1][u16 phiên bản 20]
            byte[] bytes = FrameCodec.Encode(Opcodes.C2S.Hello, SessionMessages.Hello());
            CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 4, 0, 1, 0, 20 }, bytes);
        }

        [Test]
        public void PingAndPongCarryTheNonce()
        {
            byte[] bytes = FrameCodec.Encode(Opcodes.C2S.Ping, SessionMessages.Ping(0x01020304));
            CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 6, 0, 4, 1, 2, 3, 4 }, bytes);
            Assert.AreEqual(0x01020304u, SessionMessages.Pong(new byte[] { 1, 2, 3, 4 }));
        }

        [Test]
        public void WelcomeAndReasonReadUtf8()
        {
            byte[] welcome = new PacketWriter().U16(1).Str("Thập Nhị Sứ Quân").ToArray();
            (int version, string name) = SessionMessages.Welcome(welcome);
            Assert.AreEqual(1, version);
            Assert.AreEqual("Thập Nhị Sứ Quân", name);
            Assert.AreEqual("Phải gửi Hello trước", SessionMessages.Reason(new PacketWriter().Str("Phải gửi Hello trước").ToArray()));
            Assert.Throws<FormatException>(() => SessionMessages.Pong(new byte[] { 1, 2, 3, 4, 5 }));
        }

        [Test]
        public void DecoderJoinsSplitFramesAndSplitsJoinedOnes()
        {
            byte[] a = FrameCodec.Encode(7, new byte[] { 9, 8, 7 });
            byte[] b = FrameCodec.Encode(255, new byte[0]);
            byte[] all = a.Concat(b).ToArray();

            var d = new FrameDecoder();
            var got = new List<Frame>();
            for (int i = 0; i < all.Length; i++) d.Feed(all, i, 1, got);
            Assert.AreEqual(2, got.Count);
            Assert.AreEqual(7, got[0].Opcode);
            CollectionAssert.AreEqual(new byte[] { 9, 8, 7 }, got[0].Payload);
            Assert.AreEqual(255, got[1].Opcode);
            Assert.AreEqual(0, got[1].Payload.Length);
            Assert.AreEqual(0, d.Buffered);

            var both = Decode(new FrameDecoder(), all);
            Assert.AreEqual(new[] { 7, 255 }, both.Select(f => f.Opcode).ToArray());
        }

        [Test]
        public void DecoderHandlesTheLargestFrame()
        {
            var payload = new byte[FrameCodec.MaxLength - 2];
            payload[payload.Length - 1] = 42;
            var frames = Decode(new FrameDecoder(), FrameCodec.Encode(14, payload));
            Assert.AreEqual(1, frames.Count);
            Assert.AreEqual(42, frames[0].Payload[payload.Length - 1]);
            Assert.Throws<ArgumentException>(() => FrameCodec.Encode(14, new byte[FrameCodec.MaxLength - 1]));
        }

        [Test]
        public void DecoderRejectsBadLengths()
        {
            Assert.Throws<FormatException>(() => Decode(new FrameDecoder(), new byte[] { 0, 0, 0, 1, 0 }));
            Assert.Throws<FormatException>(() => Decode(new FrameDecoder(), new byte[] { 0, 1, 0, 1, 0, 0 }));
        }

        [Test]
        public void ServerUriParsesTcpAndDefaults()
        {
            ServerUri u = ServerUri.Parse("tcp://server-dev.thapnhisuquan.com:39218");
            Assert.AreEqual("server-dev.thapnhisuquan.com", u.Host);
            Assert.AreEqual(39218, u.Port);
            Assert.AreEqual("tcp://server-dev.thapnhisuquan.com:39218", u.ToString());
            Assert.AreEqual(7777, ServerUri.Parse("127.0.0.1").Port);
            Assert.AreEqual(7777, ServerUri.Parse("tcp://localhost").Port);
            Assert.IsFalse(ServerUri.TryParse("wss://x.com", out _, out string why));
            StringAssert.Contains("wss", why);
            Assert.IsFalse(ServerUri.TryParse("", out _, out _));
            Assert.IsFalse(ServerUri.TryParse("tcp://host:7777/path", out _, out _));
        }

        [Test]
        public void OpcodesHaveNoDuplicateNumbers()
        {
            foreach (Type t in new[] { typeof(Opcodes.C2S), typeof(Opcodes.S2C) })
            {
                var values = t.GetFields().Select(f => (int)f.GetRawConstantValue()).ToList();
                Assert.AreEqual(values.Count, values.Distinct().Count(), t.Name);
            }
            Assert.AreEqual(1, Opcodes.C2S.Hello);
            Assert.AreEqual(255, Opcodes.S2C.Error);
        }

        [Test]
        public void RouterSendsToHandlersAndReportsTheRest()
        {
            var router = new PacketRouter();
            var seen = new List<int>();
            var unhandled = new List<int>();
            router.Unhandled += f => unhandled.Add(f.Opcode);
            IDisposable sub = router.On(4, f => seen.Add((int)SessionMessages.Pong(f.Payload)));
            router.Dispatch(new Frame(4, new byte[] { 0, 0, 0, 5 }));
            router.Dispatch(new Frame(99, new byte[0]));
            sub.Dispose();
            router.Dispatch(new Frame(4, new byte[] { 0, 0, 0, 6 }));
            Assert.AreEqual(new[] { 5 }, seen.ToArray());
            Assert.AreEqual(new[] { 99, 4 }, unhandled.ToArray());

            var failures = new List<int>();
            router.Failed += (f, e) => failures.Add(f.Opcode);
            router.On(8, f => throw new FormatException("sai"));
            router.Dispatch(new Frame(8, new byte[0]));
            Assert.AreEqual(new[] { 8 }, failures.ToArray());
        }

        /// <summary>Handler đăng ký hay gỡ trong lúc chạy: gói đang chuyển vẫn tới đúng những handler có lúc bắt đầu, gói sau thì theo
        /// danh sách mới.</summary>
        [Test]
        public void RouterChangesDuringDispatchApplyFromTheNextFrame()
        {
            var router = new PacketRouter();
            var calls = new List<string>();
            IDisposable second = null;
            IDisposable first = router.On(5, f =>
            {
                calls.Add("a");
                second?.Dispose();
                router.On(5, g => calls.Add("c"));
            });
            second = router.On(5, f => calls.Add("b"));
            router.Dispatch(new Frame(5, new byte[0]));
            CollectionAssert.AreEqual(new[] { "a", "b" }, calls, "b gỡ giữa chừng vẫn nhận gói này, c thêm giữa chừng thì chưa");
            calls.Clear();
            first.Dispose();
            first.Dispose();
            router.Dispatch(new Frame(5, new byte[0]));
            CollectionAssert.AreEqual(new[] { "c" }, calls);

            // Cùng một handler đăng ký hai lần: mỗi lần gỡ bỏ một.
            var count = new List<int>();
            Action<Frame> h = f => count.Add(1);
            IDisposable x = router.On(6, h), y = router.On(6, h);
            router.Dispatch(new Frame(6, new byte[0]));
            Assert.AreEqual(2, count.Count);
            x.Dispose();
            router.Dispatch(new Frame(6, new byte[0]));
            Assert.AreEqual(3, count.Count);
            y.Dispose();
            var unhandled = new List<int>();
            router.Unhandled += f => unhandled.Add(f.Opcode);
            router.Dispatch(new Frame(6, new byte[0]));
            Assert.AreEqual(3, count.Count);
            CollectionAssert.AreEqual(new[] { 6 }, unhandled, "gỡ hết: gói chưa ai nhận");
        }

        [Test]
        public void ReaderReadsBigEndianAndRejectsMissingBytes()
        {
            byte[] data = new PacketWriter().U8(0xAB).U16(0x1234).U32(0xDEADBEEF).U64(0x0102030405060708UL).Str("Hùng").Raw(new byte[] { 9, 8 }).ToArray();
            var r = new PacketReader(data);
            Assert.AreEqual(0xAB, r.U8());
            Assert.AreEqual(0x1234, r.U16());
            Assert.AreEqual(0xDEADBEEFu, r.U32());
            Assert.AreEqual(0x0102030405060708UL, r.U64());
            Assert.AreEqual("Hùng", r.Str());
            CollectionAssert.AreEqual(new byte[] { 9, 8 }, r.Raw(2));
            Assert.IsTrue(r.Done);
            r.End();

            var shortU32 = new PacketReader(new byte[] { 1, 2, 3 });
            var e = Assert.Throws<FormatException>(() => shortU32.U32());
            StringAssert.Contains("cần 4 ở byte 0, còn 3", e.Message);
            Assert.AreEqual(3, shortU32.Remaining, "đọc hỏng không ăn byte nào");
            Assert.AreEqual(0x0102, shortU32.U16());
            Assert.Throws<FormatException>(() => shortU32.U16());
            Assert.AreEqual(3, shortU32.U8());
            Assert.Throws<FormatException>(() => shortU32.U8());

            // Chuỗi khai dài 5 byte mà chỉ còn 2.
            var shortStr = new PacketReader(new byte[] { 0, 5, 65, 66 });
            e = Assert.Throws<FormatException>(() => shortStr.Str());
            StringAssert.Contains("cần 5 ở byte 2, còn 2", e.Message);
            Assert.Throws<FormatException>(() => new PacketReader(new byte[2]).Raw(-1));
            Assert.Throws<FormatException>(() => new PacketReader(new byte[] { 1 }).End());
        }
    }
}
