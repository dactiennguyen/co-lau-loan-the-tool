using System;
using System.Collections.Generic;
using Games.Core.Device;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Phiên Kiểm tra thiết bị (<see cref="RemoteDevice"/>): chỉ quét sau DeviceCheck bật, công tắc từ xa, báo cáo đầu rồi chỉ khi có cờ
    /// mới, kết quả lượt cũ bị bỏ, chốt chặn crash quanh phần native, lỗi của phần quét không làm hỏng gì.
    /// </summary>
    public class RemoteDeviceTests
    {
        sealed class FakeProbe : IDeviceProbe
        {
            public DevicePlatform Platform => DevicePlatform.Android;
            public Func<bool, DeviceScan> Next = _ => new DeviceScan().Check(DeviceSpec.Known);
            public readonly List<bool> NativeCalls = new List<bool>();

            public DeviceScan Scan(bool native)
            {
                NativeCalls.Add(native);
                return Next(native);
            }
        }

        sealed class FakeGuard : IDeviceCrashGuard
        {
            public bool NativeAllowed { get; set; } = true;
            public bool Crashed { get; set; }
            public readonly List<string> Calls = new List<string>();
            public void Begin() => Calls.Add("begin");
            public void End() => Calls.Add("end");
        }

        sealed class Rig
        {
            public readonly PacketRouter Router = new PacketRouter();
            public readonly FakeProbe Probe = new FakeProbe();
            public readonly FakeGuard Guard = new FakeGuard();
            public readonly List<DeviceReport> Sent = new List<DeviceReport>();
            public readonly Queue<Action> Jobs = new Queue<Action>();
            public bool Online = true;
            public readonly RemoteDevice Device;

            public Rig()
            {
                Device = new RemoteDevice(Router, Send, Probe, Guard, job => Jobs.Enqueue(job), "0.1.118", Pixel);
            }

            bool Send(int opcode, byte[] payload)
            {
                Assert.AreEqual(Opcodes.C2S.DeviceReport, opcode);
                if (!Online) return false;
                Sent.Add(DeviceMessages.ReadReport(payload));
                return true;
            }

            public void Check(bool on, int secs = 300) =>
                Router.Dispatch(new Frame(Opcodes.S2C.DeviceCheck, DeviceMessages.WriteCheck(new DeviceCheck(on, secs))));

            /// <summary>Chạy các việc nền đang chờ.</summary>
            public void RunJobs()
            {
                while (Jobs.Count > 0) Jobs.Dequeue()();
            }

            /// <summary>Tick, chạy việc nền, Tick lại để lấy kết quả.</summary>
            public void Cycle(long now)
            {
                Device.Tick(now);
                RunJobs();
                Device.Tick(now);
            }
        }

        static readonly DeviceMachine Pixel = new DeviceMachine("Pixel 7", "Android OS 14 / API-34", DeviceMachine.HashId("android-id-1"));

        static DeviceScan Found(DeviceFlag flag, string evidence) => new DeviceScan().Check(DeviceSpec.Known).Found(flag, evidence);

        [Test]
        public void Nothing_runs_before_the_server_asks()
        {
            var rig = new Rig();
            rig.Cycle(0);
            rig.Cycle(1_000_000);
            Assert.AreEqual(0, rig.Probe.NativeCalls.Count);
            Assert.AreEqual(0, rig.Sent.Count);
        }

        [Test]
        public void First_report_is_always_sent_with_version_and_model()
        {
            var rig = new Rig();
            rig.Check(true);
            rig.Cycle(10);
            Assert.AreEqual(1, rig.Sent.Count);
            DeviceReport r = rig.Sent[0];
            Assert.AreEqual(DevicePlatform.Android, r.Platform);
            Assert.AreEqual(DeviceFlag.None, r.Flags);
            Assert.AreEqual(DeviceSpec.Known & ~DeviceFlag.CheckCrashed, r.Checked & ~DeviceFlag.CheckCrashed);
            Assert.AreEqual("0.1.118", r.AppVersion);
            Assert.AreEqual("Pixel 7", r.Model);
            Assert.AreEqual("Android OS 14 / API-34", r.Machine.Os);
            Assert.AreEqual(Pixel.Id, r.Machine.Id);
            CollectionAssert.AreEqual(new[] { "begin", "end" }, rig.Guard.Calls);
        }

        [Test]
        public void Rechecks_send_only_when_new_flags_appear()
        {
            var rig = new Rig();
            rig.Probe.Next = _ => Found(DeviceFlag.Root, "path:/system/xbin/su");
            rig.Check(true, 300);
            rig.Cycle(0);
            Assert.AreEqual(1, rig.Sent.Count);

            rig.Cycle(299_999);
            Assert.AreEqual(1, rig.Probe.NativeCalls.Count, "chưa tới giờ kiểm lại");
            rig.Cycle(300_000);
            Assert.AreEqual(2, rig.Probe.NativeCalls.Count);
            Assert.AreEqual(1, rig.Sent.Count, "cùng cờ: không gửi lại");

            rig.Probe.Next = _ => Found(DeviceFlag.Root, "x").Found(DeviceFlag.Frida, "port:27042");
            rig.Cycle(600_000);
            Assert.AreEqual(2, rig.Sent.Count);
            Assert.AreEqual(DeviceFlag.Root | DeviceFlag.Frida, rig.Sent[1].Flags);
        }

        [Test]
        public void Recheck_interval_is_clamped_to_the_server_gap_and_zero_means_once()
        {
            var rig = new Rig();
            rig.Check(true, 5);
            rig.Cycle(0);
            rig.Cycle(89_999);
            Assert.AreEqual(1, rig.Probe.NativeCalls.Count);
            rig.Cycle(90_000);
            Assert.AreEqual(2, rig.Probe.NativeCalls.Count);

            var once = new Rig();
            once.Check(true, 0);
            once.Cycle(0);
            once.Cycle(10_000_000);
            Assert.AreEqual(1, once.Probe.NativeCalls.Count);
        }

        [Test]
        public void Remote_switch_off_stops_checks_and_drops_a_pending_result()
        {
            var rig = new Rig();
            rig.Check(false);
            rig.Cycle(0);
            Assert.AreEqual(0, rig.Probe.NativeCalls.Count, "tắt từ đầu: không quét");
            Assert.AreEqual(1, rig.Sent.Count, "vẫn gửi một báo cáo chỉ có thông tin máy");
            Assert.AreEqual(DeviceFlag.None, rig.Sent[0].Checked);
            Assert.AreEqual(Pixel.Id, rig.Sent[0].Machine.Id);
            rig.Cycle(1);
            Assert.AreEqual(1, rig.Sent.Count, "chỉ một lần");
            rig.Sent.Clear();

            rig.Check(true);
            rig.Device.Tick(0);           // bắt đầu quét
            rig.Check(false);             // server tắt trong lúc quét
            rig.RunJobs();
            rig.Device.Tick(1);
            Assert.AreEqual(1, rig.Sent.Count, "kết quả của lượt đã tắt bị bỏ, chỉ còn báo cáo thông tin máy");
            Assert.AreEqual(DeviceFlag.None, rig.Sent[0].Checked);
            CollectionAssert.AreEqual(new[] { "begin", "end" }, rig.Guard.Calls, "cờ đang kiểm vẫn được xoá");
            rig.Cycle(10_000_000);
            Assert.AreEqual(1, rig.Probe.NativeCalls.Count);
        }

        [Test]
        public void A_new_session_waits_for_the_old_scan_and_sends_its_own_first_report()
        {
            var rig = new Rig();
            rig.Probe.Next = _ => Found(DeviceFlag.Emulator, "model:emu");
            rig.Check(true);
            rig.Cycle(0);
            Assert.AreEqual(1, rig.Sent.Count);

            rig.Device.Tick(300_000);     // lượt kiểm lại đang chạy
            rig.Device.Reset();           // mất kết nối
            rig.Check(true);              // vào lại: phiên mới
            rig.RunJobs();
            rig.Device.Tick(300_001);     // kết quả cũ bỏ, phiên mới bắt đầu quét
            Assert.AreEqual(1, rig.Sent.Count);
            rig.RunJobs();
            rig.Device.Tick(300_002);
            Assert.AreEqual(2, rig.Sent.Count, "phiên mới gửi báo cáo đầu dù cờ không đổi");
        }

        [Test]
        public void Crash_guard_skips_native_and_reports_check_crashed()
        {
            var rig = new Rig();
            rig.Guard.NativeAllowed = false;
            rig.Guard.Crashed = true;
            rig.Check(true);
            rig.Cycle(0);
            CollectionAssert.AreEqual(new[] { false }, rig.Probe.NativeCalls);
            Assert.AreEqual(0, rig.Guard.Calls.Count, "không chạy native thì không đặt cờ đang kiểm");
            Assert.AreEqual(DeviceFlag.CheckCrashed, rig.Sent[0].Flags);
        }

        [Test]
        public void Probe_errors_and_send_failures_are_contained()
        {
            var rig = new Rig();
            rig.Probe.Next = _ => throw new DllNotFoundException("__Internal");
            rig.Online = false;
            rig.Check(true, 60);
            Assert.DoesNotThrow(() => rig.Cycle(0));
            Assert.AreEqual(0, rig.Sent.Count);
            CollectionAssert.AreEqual(new[] { "begin", "end" }, rig.Guard.Calls);

            rig.Online = true;
            rig.Probe.Next = _ => Found(DeviceFlag.Root, "su");
            rig.Cycle(90_000);
            Assert.AreEqual(1, rig.Sent.Count, "gửi lỗi lần trước: lần này vẫn là báo cáo đầu");
        }

        [Test]
        public void Reset_cancels_a_pending_machine_report()
        {
            var rig = new Rig();
            rig.Check(false);
            rig.Device.Reset();
            rig.Cycle(0);
            Assert.AreEqual(0, rig.Sent.Count);
        }

        [Test]
        public void Background_start_failure_clears_the_running_flag()
        {
            var router = new PacketRouter();
            var guard = new FakeGuard();
            var device = new RemoteDevice(router, (_, __) => true, new FakeProbe(), guard, _ => throw new OutOfMemoryException(), "", DeviceMachine.Unknown);
            device.Take(new DeviceCheck(true, 300));
            Assert.DoesNotThrow(() => device.Tick(0));
            CollectionAssert.AreEqual(new[] { "begin", "end" }, guard.Calls);
        }

        [Test]
        public void Crash_policy()
        {
            DeviceCrashVerdict clean = DeviceCrashPolicy.Decide(false, 0, false);
            Assert.IsTrue(clean.NativeAllowed);
            Assert.IsFalse(clean.Crashed);

            DeviceCrashVerdict once = DeviceCrashPolicy.Decide(true, 0, false);
            Assert.IsFalse(once.NativeAllowed, "lần trước chết giữa lúc kiểm: bỏ native lần này");
            Assert.IsTrue(once.Crashed);
            Assert.AreEqual(1, once.Crashes);

            DeviceCrashVerdict after = DeviceCrashPolicy.Decide(false, 1, false);
            Assert.IsTrue(after.NativeAllowed, "một lần: lần mở sau thử lại");

            DeviceCrashVerdict twice = DeviceCrashPolicy.Decide(false, DeviceSpec.MaxCrashes, false);
            Assert.IsFalse(twice.NativeAllowed, "chết đủ lần: thôi native tới bản sau");
            Assert.IsTrue(twice.Crashed);

            DeviceCrashVerdict newBuild = DeviceCrashPolicy.Decide(false, 5, true);
            Assert.IsTrue(newBuild.NativeAllowed);
            Assert.AreEqual(0, newBuild.Crashes);
        }
    }
}
