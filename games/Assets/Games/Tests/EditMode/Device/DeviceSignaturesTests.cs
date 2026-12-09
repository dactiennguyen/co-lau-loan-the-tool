using System.Collections.Generic;
using System.Linq;
using Games.Core.Device;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Dấu vết thiết bị (<see cref="DeviceSignatures"/>): thấy đúng dấu vết, không báo nhầm tên thường gặp.</summary>
    public class DeviceSignaturesTests
    {
        [Test]
        public void Modules_map_to_flags()
        {
            Assert.AreEqual(DeviceFlag.Frida, DeviceSignatures.Module("/data/local/tmp/re.frida.server/frida-agent-64.so"));
            Assert.AreEqual(DeviceFlag.Hook, DeviceSignatures.Module("/system/framework/XposedBridge.jar"));
            Assert.AreEqual(DeviceFlag.Hook, DeviceSignatures.Module("/usr/lib/libsubstrate.dylib"));
            Assert.AreEqual(DeviceFlag.Hook, DeviceSignatures.Module("speedhack-x86_64.dll"));
            Assert.AreEqual(DeviceFlag.Debugger, DeviceSignatures.Module("vehdebug-x86_64.dll"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.Module("/system/lib64/libc.so"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.Module("/data/app/vn.game/lib/arm64/libil2cpp.so"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.Module(null));
        }

        [Test]
        public void Processes_match_whole_short_names_only()
        {
            Assert.AreEqual(DeviceFlag.CheatProcess, DeviceSignatures.Process("cheatengine-x86_64-SSE4-AVX2.exe"));
            Assert.AreEqual(DeviceFlag.CheatProcess, DeviceSignatures.Process("Cheat Engine 7.5"));
            Assert.AreEqual(DeviceFlag.CheatProcess, DeviceSignatures.Process("x64dbg.exe"));
            Assert.AreEqual(DeviceFlag.CheatProcess, DeviceSignatures.Process("ida64"));
            Assert.AreEqual(DeviceFlag.Frida, DeviceSignatures.Process("frida-server"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.Process("NVIDIA Share.exe"), "\"ida\" chỉ trùng hẳn");
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.Process("idea64.exe"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.Process("chrome"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.Process(""));
        }

        [Test]
        public void Window_titles_match_tool_windows_not_browser_pages()
        {
            Assert.AreEqual(DeviceFlag.CheatProcess, DeviceSignatures.WindowTitle("Cheat Engine 7.5"));
            Assert.AreEqual(DeviceFlag.CheatProcess, DeviceSignatures.WindowTitle("x64dbg"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.WindowTitle("Cheat Engine tutorial - YouTube - Google Chrome"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.WindowTitle("Cheat Engine \u2014 Mozilla Firefox"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.WindowTitle("Frida docs"), "tiêu đề không tính Frida");
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.WindowTitle("Charles Dickens"));
            Assert.AreEqual(DeviceFlag.None, DeviceSignatures.WindowTitle(null));
        }

        [Test]
        public void Threads_models_and_mounts()
        {
            Assert.IsTrue(DeviceSignatures.FridaThread("gum-js-loop\n"));
            Assert.IsFalse(DeviceSignatures.FridaThread("gmain"), "gmain là luồng GLib, không riêng Frida");
            Assert.IsFalse(DeviceSignatures.FridaThread("gmainx"));
            Assert.IsFalse(DeviceSignatures.FridaThread("UnityMain"));
            Assert.IsTrue(DeviceSignatures.EmulatorModel("Android SDK built for x86"));
            Assert.IsTrue(DeviceSignatures.EmulatorModel("LDPlayer"));
            Assert.IsTrue(DeviceSignatures.EmulatorModel("sdk_gphone64_arm64"));
            Assert.IsFalse(DeviceSignatures.EmulatorModel("samsung SM-S918B"));
            Assert.IsFalse(DeviceSignatures.EmulatorModel("Google Pixel 7"));
            Assert.IsTrue(DeviceSignatures.RootMount("magisk /system/bin tmpfs ro 0 0"));
            Assert.IsFalse(DeviceSignatures.RootMount("/dev/block/dm-0 /system ext4 ro 0 0"));
        }

        [Test]
        public void Tracer_pid_is_read_from_status_text()
        {
            Assert.AreEqual(4321, DeviceSignatures.TracerPid("Name:\tgame\nState:\tS\nTracerPid:\t4321\nUid:\t10123\n"));
            Assert.AreEqual(0, DeviceSignatures.TracerPid("Name:\tgame\nTracerPid:\t0\n"));
            Assert.AreEqual(0, DeviceSignatures.TracerPid("TracerPid:\tabc"));
            Assert.AreEqual(0, DeviceSignatures.TracerPid(null));
        }

        [Test]
        public void Maps_lines_give_paths_and_one_line_per_library()
        {
            const string frida = "7b2c000000-7b2c100000 r-xp 00000000 fd:05 123   /data/local/tmp/frida-agent-64.so";
            Assert.AreEqual("/data/local/tmp/frida-agent-64.so", DeviceSignatures.MapsPath(frida));
            Assert.AreEqual("", DeviceSignatures.MapsPath("7b2c000000-7b2c100000 rw-p 00000000 00:00 0"));
            Assert.AreEqual("/a b/c.so", DeviceSignatures.MapsPath("1-2 r--p 0 0:0 9 /a b/c.so"));

            var scan = new DeviceScan();
            DeviceSignatures.ScanMaps(new[]
            {
                frida,
                "7b2c100000-7b2c200000 r--p 00100000 fd:05 123   /data/local/tmp/frida-agent-64.so",
                "7000000000-7000100000 r-xp 00000000 fd:05 77    /system/lib64/libc.so",
            }, scan);
            Assert.AreEqual(DeviceFlag.Frida, scan.Flags);
            Assert.AreEqual(new[] { "maps:frida-agent-64.so" }, scan.Evidence.ToArray());
            Assert.IsTrue((scan.Checked & DeviceFlag.Hook) != 0);
        }

        [Test]
        public void Paths_use_the_given_check_and_survive_errors()
        {
            var present = new HashSet<string> { "/system/xbin/su" };
            var scan = new DeviceScan();
            DeviceSignatures.ScanPaths(DeviceSignatures.AndroidRootPaths, p => p == "/cache/su" ? throw new System.UnauthorizedAccessException() : present.Contains(p), scan);
            Assert.AreEqual(DeviceFlag.Root, scan.Flags);
            Assert.AreEqual(new[] { "path:/system/xbin/su" }, scan.Evidence.ToArray());
            Assert.IsTrue((scan.Checked & DeviceFlag.Frida) != 0, "đường dẫn Frida cũng đã kiểm");
        }

        [Test]
        public void Base_name_hides_folders()
        {
            Assert.AreEqual("frida-agent.so", DeviceSignatures.BaseName("/data/local/tmp/frida-agent.so"));
            Assert.AreEqual("x.dll", DeviceSignatures.BaseName("C:\\Users\\name\\x.dll"));
            Assert.AreEqual("", DeviceSignatures.BaseName(null));
        }
    }
}
