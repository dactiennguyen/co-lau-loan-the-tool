using System;
using System.Collections.Generic;
using System.Threading;
using Games.Core.Auth;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Captcha khi đăng ký (S2C RegisterGuard 320, Captcha 321; C2S Captcha 320; đuôi <c>u32 mã, str đáp án</c> của C2S Register): bố cục gói,
    /// và chỉ xin ảnh khi kết nối đã nhận RegisterGuard bật (server cũ ngắt kết nối khi gặp gói lạ).
    /// </summary>
    public partial class NetConnectionTests
    {
        static readonly byte[] TinyPng = { 0x89, 0x50, 0x4E };

        [Test]
        public void Captcha_packets_follow_the_contract()
        {
            Assert.IsTrue(CaptchaMessages.Guard(new byte[] { 1 }));
            Assert.IsFalse(CaptchaMessages.Guard(new byte[] { 0 }));
            Assert.IsTrue(CaptchaMessages.Guard(new byte[] { 1, 9, 9 }), "byte thêm của server mới hơn bỏ qua");
            CollectionAssert.AreEqual(new byte[] { 1 }, CaptchaMessages.Guard(true));
            Assert.IsEmpty(CaptchaMessages.Request());

            byte[] wire = { 0, 0, 1, 2, 5, 0, 0, 0, 3, 0x89, 0x50, 0x4E };
            CaptchaImage c = CaptchaMessages.Read(wire);
            Assert.AreEqual((258u, 5, true), (c.Id, c.Length, c.Shown));
            CollectionAssert.AreEqual(TinyPng, c.Png);
            CollectionAssert.AreEqual(wire, CaptchaMessages.Write(c));

            CaptchaImage none = CaptchaMessages.Read(new byte[] { 0, 0, 0, 0, 5, 0, 0, 0, 0 });
            Assert.IsFalse(none.Shown);
            Assert.IsEmpty(none.Png);
            Assert.Throws<FormatException>(() => CaptchaMessages.Read(new byte[] { 0, 0, 0, 1, 5, 0, 0, 0, 9, 1 }), "thiếu byte ảnh");
        }

        [Test]
        public void Register_adds_the_captcha_only_when_one_is_shown()
        {
            var birth = new DateTime(2000, 1, 31);
            byte[] old = AuthMessages.Register("tester01", "mk-12345", "mk-12345", "An", birth, "an@gmail.com");
            CollectionAssert.AreEqual(old, AuthMessages.Register("tester01", "mk-12345", "mk-12345", "An", birth, "an@gmail.com", 0, "ABCDE"),
                "không có ô mã thì gói như cũ");
            byte[] with = AuthMessages.Register("tester01", "mk-12345", "mk-12345", "An", birth, "an@gmail.com", 0x01020304, "K7XPM");
            var tail = new List<byte>(with).GetRange(old.Length, with.Length - old.Length).ToArray();
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 0, 5, (byte)'K', (byte)'7', (byte)'X', (byte)'P', (byte)'M' }, tail);
        }

        static bool PumpUntil(NetClient net, Func<bool> done) => SpinWait.SpinUntil(() =>
        {
            net.Pump();
            return done();
        }, Wait);

        [Test]
        public void Captcha_is_asked_only_after_register_guard_on()
        {
            using (var server = new FakeServer(async s =>
            {
                var d = new FrameDecoder();
                var q = new Queue<Frame>();
                Assert.AreEqual(Opcodes.C2S.Hello, (await ReadFrame(s, d, q)).Opcode);
                await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));
                await Write(s, Opcodes.S2C.RegisterGuard, CaptchaMessages.Guard(true));
                Frame ask = await ReadFrame(s, d, q);
                Assert.AreEqual(Opcodes.C2S.Captcha, ask.Opcode, "màn Đăng ký mở trước khi nối xong: RegisterGuard bật thì tự xin ảnh");
                Assert.IsEmpty(ask.Payload);
                await Write(s, Opcodes.S2C.Captcha, CaptchaMessages.Write(new CaptchaImage { Id = 7, Length = 5, Png = TinyPng }));
                Frame again = await ReadFrame(s, d, q);
                Assert.AreEqual(Opcodes.C2S.Captcha, again.Opcode, "nút đổi mã");
                await Write(s, Opcodes.S2C.Captcha, CaptchaMessages.Write(new CaptchaImage { Id = 0, Length = 5 }));
                Assert.AreEqual(Opcodes.C2S.Ping, (await ReadFrame(s, d, q)).Opcode);
            }))
            using (var net = new NetClient(server.Uri))
            {
                var captcha = new RemoteCaptcha(net);
                var seen = new List<uint>();
                captcha.Changed += c => seen.Add(c?.Id ?? 0);
                captcha.Open(); // chưa nối: tự nối, chưa gửi gì
                Assert.IsTrue(PumpUntil(net, () => seen.Count == 1), "ảnh đầu");
                Assert.IsTrue(captcha.GuardOn);
                Assert.AreEqual(7u, captcha.Current.Id);
                Assert.IsTrue(captcha.Refresh());
                Assert.IsFalse(captcha.Refresh(), "đang chờ ảnh: không gửi thêm");
                Assert.IsTrue(PumpUntil(net, () => seen.Count == 2));
                CollectionAssert.AreEqual(new uint[] { 7, 0 }, seen, "mã 0: ẩn ô mã");
                Assert.IsNull(captcha.Current);
                net.Send(Opcodes.C2S.Ping, SessionMessages.Ping(1));
                Run(server.Done);
            }
        }

        [Test]
        public void Captcha_is_never_asked_without_register_guard()
        {
            using (var server = new FakeServer(async s =>
            {
                var d = new FrameDecoder();
                var q = new Queue<Frame>();
                Assert.AreEqual(Opcodes.C2S.Hello, (await ReadFrame(s, d, q)).Opcode);
                await Write(s, Opcodes.S2C.Welcome, Welcome("Server cũ"));
                Assert.AreEqual(Opcodes.C2S.Ping, (await ReadFrame(s, d, q)).Opcode, "không có C2S Captcha trước Ping");
            }))
            using (var net = new NetClient(server.Uri))
            {
                var captcha = new RemoteCaptcha(net);
                Assert.IsTrue(Run(net.EnsureConnectedAsync()));
                captcha.Open();
                SpinWait.SpinUntil(() => { net.Pump(); return false; }, TimeSpan.FromMilliseconds(300));
                Assert.IsFalse(captcha.GuardOn);
                Assert.IsFalse(captcha.Refresh());
                Assert.IsNull(captcha.Current);
                net.Send(Opcodes.C2S.Ping, SessionMessages.Ping(1));
                Run(server.Done);
            }
        }
    }
}
