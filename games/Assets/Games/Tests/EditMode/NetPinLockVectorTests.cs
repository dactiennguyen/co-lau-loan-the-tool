using System.Collections.Generic;
using Games.Core.Net;
using Games.Core.PinLock;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Khoá đồ (opcode 281; game-server/docs/rules/pin-lock.md#gói) và <see cref="RemotePinLock"/>.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] PinLockCovered =
        {
            "c2s PinLock(unlock)", "c2s PinLock(close)", "c2s PinLock(set)", "c2s PinLock(change)", "c2s PinLock(remove)", "c2s PinLock(send code)",
            "c2s PinLock(reset)", "s2c PinLock(unset)", "s2c PinLock(wrong)", "s2c PinLock(refused)", "s2c PinLock(open)",
            "c2s PinLock(auto)", "s2c PinLock(kept open)",
        };

        static byte[] PinLockBytes(string name) => V($"s2c PinLock({name})", Opcodes.S2C.PinLock).Bytes;

        [Test]
        public void Pin_lock_packets()
        {
            foreach ((string name, PinLockOp op, string[] texts) in new[]
            {
                ("unlock", PinLockOp.Unlock, new[] { "2580" }), ("close", PinLockOp.Close, new string[0]), ("set", PinLockOp.Set, new[] { "2580" }),
                ("change", PinLockOp.Change, new[] { "2580", "7391" }), ("remove", PinLockOp.Remove, new[] { "2580" }),
                ("send code", PinLockOp.SendCode, new string[0]), ("reset", PinLockOp.Reset, new[] { "482913", "7391" }),
                ("auto", PinLockOp.Auto, new[] { "2580", "480" }),
            })
                CollectionAssert.AreEqual(V($"c2s PinLock({name})", Opcodes.C2S.PinLock).Bytes, PinLockMessages.Do(op, texts), name);

            PinLockInfo i = PinLockMessages.Info(PinLockBytes("unset"));
            Assert.AreEqual((PinLockOp.None, true, "", PinLockKind.Unset, 5, 480), (i.Op, i.Ok, i.Text, i.Kind, i.Tries, i.AutoMinutes));
            Assert.IsFalse(i.Refused);
            i = PinLockMessages.Info(PinLockBytes("wrong"));
            Assert.AreEqual((PinLockOp.Unlock, false, PinLockKind.Locked, 3, 900u), (i.Op, i.Ok, i.Kind, i.Tries, i.BlockedSeconds));
            Assert.AreEqual(("te•••@gmail.com", 42), (i.Email, i.ResendSeconds));
            Assert.IsFalse(i.Refused, "sai mã là trả lời của lệnh mở, không phải một việc bị chặn");
            i = PinLockMessages.Info(PinLockBytes("refused"));
            Assert.AreEqual((true, PinLockKind.Locked), (i.Refused, i.Kind));
            i = PinLockMessages.Info(PinLockBytes("open"));
            Assert.AreEqual((true, PinLockKind.Open, 28_800u), (i.Ok, i.Kind, i.OpenSeconds));
            i = PinLockMessages.Info(PinLockBytes("kept open"));
            Assert.AreEqual((PinLockOp.Auto, PinLockKind.Open, 0u, 0), (i.Op, i.Kind, i.OpenSeconds, i.AutoMinutes));
        }

        [Test]
        public void Pin_lock_commands_need_a_state_from_the_server_first()
        {
            var sent = new List<int>();
            var router = new PacketRouter();
            var pin = new RemotePinLock(router, (op, payload) => { sent.Add(op); return true; });
            var events = new List<string>();
            pin.Answered += i => events.Add($"answered {i.Op}");
            pin.Refused += () => events.Add("refused");
            void Receive(string name) => router.Dispatch(new Frame(Opcodes.S2C.PinLock, PinLockBytes(name)));

            Assert.IsFalse(pin.Do(PinLockOp.Close), "server cũ chưa có Khoá đồ: không gửi gói lạ");
            Receive("unset");
            CollectionAssert.IsEmpty(events, "chỉ báo trạng thái");
            Assert.IsTrue(pin.Do(PinLockOp.Unlock, "2580"));
            Assert.IsTrue(pin.Waiting);
            Receive("refused");
            Assert.IsTrue(pin.Waiting, "một việc khác bị chặn không phải câu trả lời");
            Receive("wrong");
            Assert.IsFalse(pin.Waiting);
            CollectionAssert.AreEqual(new[] { "refused", "answered Unlock" }, events);
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.PinLock }, sent);
            pin.Reset();
            Assert.IsNull(pin.Info);
        }

        [Test]
        public void A_late_pin_lock_error_is_not_the_answer_to_the_command_sent_after_it()
        {
            var router = new PacketRouter();
            var pin = new RemotePinLock(router, (op, payload) => true);
            var answers = new List<bool>();
            pin.Answered += i => answers.Add(i.Ok);
            void Receive(string name) => router.Dispatch(new Frame(Opcodes.S2C.PinLock, PinLockBytes(name)));
            Receive("unset");

            pin.Do(PinLockOp.Unlock, "2581");
            pin.Do(PinLockOp.Unlock, "2580"); // lệnh trước quá giờ chờ, người chơi nhập lại
            Receive("wrong");
            Assert.IsTrue(pin.Waiting, "cùng việc nhưng là câu trả lời của lần nhập trước");
            CollectionAssert.IsEmpty(answers);
            Receive("wrong");
            Assert.IsFalse(pin.Waiting);
            CollectionAssert.AreEqual(new[] { false }, answers);

            pin.Do(PinLockOp.Auto, "2580", "0");
            pin.Do(PinLockOp.Close);
            Receive("kept open");
            CollectionAssert.AreEqual(new[] { false, true }, answers, "việc đã xong thì vẫn báo");
            Assert.IsTrue(pin.Waiting);
            pin.Reset();
            Assert.IsFalse(pin.Waiting);
        }

        [TestCase("0000", true)]
        [TestCase("1234", true)]
        [TestCase("9876", true)]
        [TestCase("2580", false)]
        [TestCase("1123", false)]
        [TestCase("8901", false)]
        public void Easy_pins(string pin, bool weak) => Assert.AreEqual(weak, PinRules.Weak(pin));
    }
}
