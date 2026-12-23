using System.Linq;
using Games.Core.Device;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Gom cờ, làm sạch bằng chứng và mã hoá DeviceReport/DeviceCheck như server (game-server/docs/rules/device.md).</summary>
    public class DeviceReportTests
    {
        [Test]
        public void Flag_bits_match_the_server()
        {
            Assert.AreEqual(0x7ffu, (uint)DeviceSpec.Known);
            Assert.AreEqual(1u << 3, (uint)DeviceFlag.Frida);
            Assert.AreEqual(1u << 7, (uint)DeviceFlag.CheatProcess);
            Assert.AreEqual(1024u, (uint)DeviceFlag.CheckCrashed);
            Assert.AreEqual(0b1111_1000u, (uint)DeviceSpec.Tamper);
            Assert.AreEqual(1, (int)DevicePlatform.Android);
            Assert.AreEqual(5, (int)DevicePlatform.Linux);
        }

        [Test]
        public void Report_masks_unknown_bits_and_counts_found_flags_as_checked()
        {
            var r = new DeviceReport(DevicePlatform.Android, (DeviceFlag)0xffff_f009u, DeviceFlag.Debugger, "0.1.118", new DeviceMachine("Pixel 7", "", ""), null);
            Assert.AreEqual(DeviceFlag.Root | DeviceFlag.Frida, r.Flags);
            Assert.AreEqual(DeviceFlag.Root | DeviceFlag.Frida | DeviceFlag.Debugger, r.Checked);
            Assert.IsTrue(r.Tampered);
            Assert.IsFalse(new DeviceReport(DevicePlatform.Ios, DeviceFlag.Jailbreak, DeviceFlag.None, "", null, null).Tampered);
        }

        [Test]
        public void Clean_strips_controls_trims_and_cuts_by_code_point()
        {
            Assert.AreEqual("su:/x", DeviceReport.Clean("  su:\u0001/x\n ", 64));
            Assert.AreEqual("", DeviceReport.Clean(null, 64));
            Assert.AreEqual("abc", DeviceReport.Clean("abcdef", 3));
            // Một emoji là một điểm mã (hai char): không cắt đôi.
            Assert.AreEqual("a\U0001F600", DeviceReport.Clean("a\U0001F600b", 2));
            Assert.AreEqual(new string('x', DeviceSpec.EvidenceLen), DeviceReport.Clean(new string('x', 200), DeviceSpec.EvidenceLen));
        }

        [Test]
        public void Evidence_is_deduplicated_capped_and_limited_per_flag()
        {
            var scan = new DeviceScan();
            for (int i = 0; i < 10; i++) scan.Found(DeviceFlag.Root, "path:/su" + i);
            scan.Found(DeviceFlag.Frida, "maps:frida-agent");
            scan.Found(DeviceFlag.Frida, "maps:frida-agent");
            scan.Found(DeviceFlag.Hook, "");
            Assert.AreEqual(DeviceSpec.EvidencePerFlag + 1, scan.Evidence.Count, "4 dòng root + 1 dòng frida, dòng trùng và rỗng bỏ");
            Assert.AreEqual(DeviceFlag.Root | DeviceFlag.Frida | DeviceFlag.Hook, scan.Flags);

            var many = new DeviceScan();
            for (int i = 0; i < 40; i++) many.Found((DeviceFlag)(1u << (i % 10)), "line" + i);
            Assert.AreEqual(DeviceSpec.EvidenceMax, many.Evidence.Count);
        }

        [Test]
        public void Native_text_is_split_on_newlines_and_stops_at_zero()
        {
            var scan = new DeviceScan();
            byte[] text = new byte[64];
            byte[] body = System.Text.Encoding.UTF8.GetBytes("port:27042\nhook:open\n\n");
            System.Array.Copy(body, text, body.Length);
            text[body.Length + 1] = (byte)'z'; // sau số 0: bỏ
            scan.MergeNative((uint)(DeviceFlag.Frida | DeviceFlag.Hook) | 0x8000_0000u, (uint)DeviceFlag.SystemDebuggable, text);
            Assert.AreEqual(new[] { "port:27042", "hook:open" }, scan.Evidence.ToArray());
            Assert.AreEqual(DeviceFlag.Frida | DeviceFlag.Hook, scan.Flags, "bit lạ của native bỏ");
            Assert.AreEqual(DeviceFlag.Frida | DeviceFlag.Hook | DeviceFlag.SystemDebuggable, scan.Checked);
            scan.MergeNative(0, 0, null);
            Assert.AreEqual(2, scan.Evidence.Count);
        }

        [Test]
        public void Report_bytes_round_trip()
        {
            var machine = new DeviceMachine("Pixel 7", "Android OS 14", DeviceMachine.HashId("abc"));
            var r = new DeviceReport(DevicePlatform.Android, DeviceFlag.Root | DeviceFlag.Frida, DeviceSpec.Known, "0.1.118", machine,
                new[] { "su:/system/xbin/su", "maps:frida-agent" });
            byte[] bytes = DeviceMessages.Write(r);
            DeviceReport back = DeviceMessages.ReadReport(bytes);
            Assert.AreEqual(r.Platform, back.Platform);
            Assert.AreEqual(r.Flags, back.Flags);
            Assert.AreEqual(r.Checked, back.Checked);
            Assert.AreEqual(r.AppVersion, back.AppVersion);
            Assert.AreEqual(r.Model, back.Model);
            Assert.AreEqual("Android OS 14", back.Machine.Os);
            Assert.AreEqual(machine.Id, back.Machine.Id);
            CollectionAssert.AreEqual(r.Evidence, back.Evidence);
        }

        [Test]
        public void Machine_id_is_a_salted_hash_and_never_the_raw_id()
        {
            string id = DeviceMachine.HashId("5f2a9c1b7e3d4a60");
            Assert.AreEqual(DeviceSpec.DeviceIdLen, id.Length);
            StringAssert.IsMatch("^[0-9a-f]{32}$", id);
            Assert.AreEqual(id, DeviceMachine.HashId("  5f2a9c1b7e3d4a60 "), "bỏ khoảng trắng hai đầu");
            Assert.AreNotEqual(id, DeviceMachine.HashId("5f2a9c1b7e3d4a61"));
            Assert.IsFalse(id.Contains("5f2a9c1b7e3d4a60"));
            // Cố định: đổi muối hay cách băm thì mọi máy thành máy mới trong trang quản trị.
            Assert.AreEqual(Sha256Hex("anhhungloanthe-device:5f2a9c1b7e3d4a60").Substring(0, 32), id);
            Assert.AreEqual("", DeviceMachine.HashId(null));
            Assert.AreEqual("", DeviceMachine.HashId(" "));
            Assert.AreEqual("", DeviceMachine.HashId("n/a"));
        }

        [Test]
        public void Machine_text_is_cleaned_like_the_server()
        {
            var m = new DeviceMachine(" Pixel\u0007 7 ", new string('x', 100), "0123456789ABCDEF0123456789abcdef");
            Assert.AreEqual("Pixel 7", m.Model);
            Assert.AreEqual(DeviceSpec.OsLen, m.Os.Length);
            Assert.AreEqual("0123456789abcdef0123456789abcdef", m.Id);
            Assert.AreEqual("", new DeviceMachine("", "", "xyz").Id);
            Assert.AreEqual("", DeviceMachine.CleanId("g123456789abcdef0123456789abcdef"));
        }

        static string Sha256Hex(string s)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            byte[] h = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s));
            return string.Concat(h.Select(b => b.ToString("x2")));
        }

        [Test]
        public void Check_reads_switch_and_interval_and_ignores_trailing_bytes()
        {
            DeviceCheck on = DeviceMessages.ReadCheck(new byte[] { 1, 0x01, 0x2c });
            Assert.IsTrue(on.On);
            Assert.AreEqual(300, on.RecheckSecs);
            DeviceCheck off = DeviceMessages.ReadCheck(new byte[] { 0, 0x01, 0x2c, 0xff });
            Assert.IsFalse(off.On);
            CollectionAssert.AreEqual(new byte[] { 1, 0x01, 0x2c }, DeviceMessages.WriteCheck(on));
        }
    }
}
