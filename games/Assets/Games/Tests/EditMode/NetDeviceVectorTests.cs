using Games.Core.Device;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Vector byte của Kiểm tra thiết bị (S2C 260 DeviceCheck, C2S 260 DeviceReport; game-server/docs/rules/device.md): DeviceCheck đọc
    /// rồi ghi lại đúng byte, DeviceReport đọc rồi ghi lại bằng <see cref="DeviceMessages.Write"/> đúng byte server sinh.
    /// </summary>
    public partial class NetVectorTests
    {
        static readonly string[] DeviceCovered = { "s2c DeviceCheck", "s2c DeviceCheck(off)", "c2s DeviceReport" };

        [Test]
        public void Device_packets()
        {
            byte[] on = V("s2c DeviceCheck", Opcodes.S2C.DeviceCheck).Bytes;
            DeviceCheck check = DeviceMessages.ReadCheck(on);
            Assert.IsTrue(check.On);
            Assert.AreEqual(300, check.RecheckSecs);
            Same(on, DeviceMessages.WriteCheck(check), "DeviceCheck ghi lại");

            byte[] off = V("s2c DeviceCheck(off)", Opcodes.S2C.DeviceCheck).Bytes;
            DeviceCheck stopped = DeviceMessages.ReadCheck(off);
            Assert.IsFalse(stopped.On);
            Same(off, DeviceMessages.WriteCheck(stopped), "DeviceCheck(off) ghi lại");

            byte[] report = V("c2s DeviceReport", Opcodes.C2S.DeviceReport).Bytes;
            DeviceReport r = DeviceMessages.ReadReport(report);
            Assert.AreEqual(DevicePlatform.Android, r.Platform);
            Assert.AreEqual(DeviceFlag.Root | DeviceFlag.Frida, r.Flags);
            Assert.AreEqual(DeviceSpec.Known, r.Checked);
            Assert.AreEqual("0.1.118", r.AppVersion);
            Assert.AreEqual("Pixel 7", r.Model);
            Assert.AreEqual("Android OS 14 / API-34", r.Machine.Os);
            Assert.AreEqual("0123456789abcdef0123456789abcdef", r.Machine.Id);
            CollectionAssert.AreEqual(new[] { "su:/system/xbin/su", "maps:frida-agent" }, r.Evidence);
            var machine = new DeviceMachine("Pixel 7", "Android OS 14 / API-34", "0123456789abcdef0123456789abcdef");
            var rebuilt = new DeviceReport(DevicePlatform.Android, DeviceFlag.Root | DeviceFlag.Frida, DeviceSpec.Known, "0.1.118", machine,
                new[] { "su:/system/xbin/su", "maps:frida-agent" });
            Same(report, DeviceMessages.Write(rebuilt), "DeviceReport dựng lại");
        }
    }
}
