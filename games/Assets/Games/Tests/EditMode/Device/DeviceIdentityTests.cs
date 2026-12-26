using System;
using Games.Core.Device;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Mã máy (game-server/docs/rules/device.md#mã-máy): một máy một mã, nền tảng không có mã máy thì dùng mã ngẫu nhiên đã lưu.</summary>
    public class DeviceIdentityTests
    {
        [Test]
        public void Hardware_id_wins_and_nothing_is_saved()
        {
            string saved = null;
            string id = DeviceIdentity.Resolve("5f2a9c1b7e3d4a60", () => "ffffffffffffffffffffffffffffffff", v => saved = v);
            Assert.AreEqual(DeviceMachine.HashId("5f2a9c1b7e3d4a60"), id, "cùng mã với DeviceReport và ghi nhớ đăng nhập");
            Assert.IsNull(saved);
        }

        [Test]
        public void Without_a_hardware_id_a_random_id_is_made_once_then_kept()
        {
            string store = "";
            int made = 0;
            Func<byte[]> random = () =>
            {
                made++;
                var b = new byte[16];
                for (int i = 0; i < b.Length; i++) b[i] = (byte)(0xA0 + i);
                return b;
            };
            string first = DeviceIdentity.Resolve("n/a", () => store, v => store = v, random);
            Assert.AreEqual("a0a1a2a3a4a5a6a7a8a9aaabacadaeaf", first);
            Assert.AreEqual(first, store);
            string again = DeviceIdentity.Resolve("", () => store, v => store = v, random);
            Assert.AreEqual(first, again, "lần chạy sau dùng lại mã đã lưu");
            Assert.AreEqual(1, made);
        }

        [Test]
        public void A_broken_saved_id_is_replaced()
        {
            string store = "khong-phai-hex";
            string id = DeviceIdentity.Resolve(null, () => store, v => store = v, () => new byte[16]);
            Assert.AreEqual(new string('0', 32), id);
            Assert.AreEqual(id, store);
        }

        [Test]
        public void Hello_carries_the_machine_after_the_version()
        {
            var hello = new DeviceHello(DevicePlatform.Windows, new DeviceMachine("PC", "Windows 11", DeviceMachine.HashId("x")));
            byte[] bytes = SessionMessages.Hello(Opcodes.ProtocolVersion, hello);
            var r = new PacketReader(bytes);
            Assert.AreEqual(Opcodes.ProtocolVersion, r.U16());
            Assert.AreEqual((byte)DevicePlatform.Windows, r.U8());
            Assert.AreEqual("PC", r.Str());
            Assert.AreEqual("Windows 11", r.Str());
            Assert.AreEqual(DeviceMachine.HashId("x"), r.Str());
            r.End();
            CollectionAssert.AreEqual(new PacketWriter().U16(Opcodes.ProtocolVersion).ToArray(), SessionMessages.Hello(), "không có máy: như cũ");
        }
    }
}
