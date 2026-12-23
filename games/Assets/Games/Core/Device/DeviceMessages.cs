using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Device
{
    /// <summary>Lệnh DeviceCheck của server: có kiểm không (công tắc từ xa) và mỗi bao lâu kiểm lại.</summary>
    public readonly struct DeviceCheck
    {
        public readonly bool On;
        /// <summary>Giây kiểm lại; 0 = chỉ kiểm một lần trong phiên.</summary>
        public readonly int RecheckSecs;

        public DeviceCheck(bool on, int recheckSecs)
        {
            On = on;
            RecheckSecs = recheckSecs;
        }
    }

    /// <summary>
    /// Gói của Kiểm tra thiết bị (game-server/docs/rules/device.md): S2C 260 DeviceCheck <c>u8 bật, u16 giây kiểm lại</c>; C2S 260
    /// DeviceReport <c>u8 nền tảng, u32 cờ thấy, u32 cờ đã kiểm, str phiên bản app, str máy, str hệ điều hành, str mã máy đã băm, u8 n,
    /// n × str bằng chứng</c>.
    /// </summary>
    public static class DeviceMessages
    {
        /// <summary>Đọc DeviceCheck; byte thêm phía sau (server mới hơn) bỏ qua.</summary>
        public static DeviceCheck ReadCheck(byte[] payload)
        {
            var r = new PacketReader(payload);
            bool on = r.U8() != 0;
            int secs = r.U16();
            return new DeviceCheck(on, secs);
        }

        public static byte[] WriteCheck(DeviceCheck check) =>
            new PacketWriter().U8(check.On ? 1 : 0).U16(check.RecheckSecs).ToArray();

        public static byte[] Write(DeviceReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            var w = new PacketWriter()
                .U8((byte)report.Platform)
                .U32((uint)report.Flags)
                .U32((uint)report.Checked)
                .Str(report.AppVersion)
                .Str(report.Machine.Model)
                .Str(report.Machine.Os)
                .Str(report.Machine.Id)
                .U8(report.Evidence.Count);
            foreach (string line in report.Evidence) w.Str(line);
            return w.ToArray();
        }

        /// <summary>Đọc lại DeviceReport (test, server giả).</summary>
        public static DeviceReport ReadReport(byte[] payload)
        {
            var r = new PacketReader(payload);
            var platform = (DevicePlatform)r.U8();
            var flags = (DeviceFlag)r.U32();
            var checkedFlags = (DeviceFlag)r.U32();
            string version = r.Str();
            var machine = new DeviceMachine(r.Str(), r.Str(), r.Str());
            int n = r.U8();
            var lines = new List<string>(n);
            for (int i = 0; i < n; i++) lines.Add(r.Str());
            r.End();
            return new DeviceReport(platform, flags, checkedFlags, version, machine, lines);
        }
    }
}
