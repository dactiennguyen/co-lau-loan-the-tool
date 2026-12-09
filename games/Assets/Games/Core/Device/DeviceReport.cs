using System;
using System.Collections.Generic;
using System.Text;

namespace Games.Core.Device
{
    /// <summary>
    /// Kết quả một lần quét thiết bị: cờ thấy, cờ đã kiểm, các dòng bằng chứng ngắn ("su:/system/xbin/su", "maps:frida-agent").
    /// Dựng trên luồng nền rồi giao cho luồng chính (không dùng chung giữa hai luồng cùng lúc). Bằng chứng đã cắt, bỏ trùng, giới hạn
    /// <see cref="DeviceSpec.EvidenceMax"/> dòng và <see cref="DeviceSpec.EvidencePerFlag"/> dòng mỗi cờ.
    /// </summary>
    public sealed class DeviceScan
    {
        readonly List<string> _evidence = new List<string>();
        readonly Dictionary<DeviceFlag, int> _perFlag = new Dictionary<DeviceFlag, int>();

        public DeviceFlag Flags { get; private set; }
        public DeviceFlag Checked { get; private set; }
        public IReadOnlyList<string> Evidence => _evidence;

        /// <summary>Đã kiểm các cờ này (không thấy thì là "sạch").</summary>
        public DeviceScan Check(DeviceFlag flags)
        {
            Checked |= flags;
            return this;
        }

        /// <summary>Thấy một cờ, kèm một dòng bằng chứng ("" không thêm dòng).</summary>
        public DeviceScan Found(DeviceFlag flag, string evidence)
        {
            Flags |= flag;
            Checked |= flag;
            AddEvidence(flag, evidence);
            return this;
        }

        public void Merge(DeviceScan other)
        {
            if (other == null) return;
            Flags |= other.Flags;
            Checked |= other.Checked;
            foreach (string e in other._evidence) AddEvidence(DeviceFlag.None, e);
        }

        /// <summary>Gộp kết quả của phần native: cờ, cờ đã kiểm, bộ đệm chữ UTF-8 (dòng cách nhau bằng '\n', dừng ở byte 0).</summary>
        public void MergeNative(uint flags, uint checkedFlags, byte[]? text)
        {
            var f = (DeviceFlag)flags & DeviceSpec.Known;
            Flags |= f;
            Checked |= f | ((DeviceFlag)checkedFlags & DeviceSpec.Known);
            if (text == null) return;
            int len = Array.IndexOf(text, (byte)0);
            if (len < 0) len = text.Length;
            string all;
            try
            {
                all = Encoding.UTF8.GetString(text, 0, len);
            }
            catch (ArgumentException)
            {
                return;
            }
            foreach (string line in all.Split('\n')) AddEvidence(DeviceFlag.None, line);
        }

        void AddEvidence(DeviceFlag flag, string? evidence)
        {
            string line = DeviceReport.Clean(evidence, DeviceSpec.EvidenceLen);
            if (line.Length == 0 || _evidence.Count >= DeviceSpec.EvidenceMax || _evidence.Contains(line)) return;
            if (flag != DeviceFlag.None)
            {
                _perFlag.TryGetValue(flag, out int n);
                if (n >= DeviceSpec.EvidencePerFlag) return;
                _perFlag[flag] = n + 1;
            }
            _evidence.Add(line);
        }
    }

    /// <summary>Một DeviceReport (C2S 260) đã làm sạch như server làm: bit lạ bỏ, chữ cắt, bằng chứng bỏ trùng, bỏ dòng rỗng.</summary>
    public sealed class DeviceReport
    {
        public DevicePlatform Platform { get; }
        public DeviceFlag Flags { get; }
        /// <summary>Cờ đã kiểm, luôn gồm cờ thấy.</summary>
        public DeviceFlag Checked { get; }
        public string AppVersion { get; }
        public DeviceMachine Machine { get; }
        public string Model => Machine.Model;
        public IReadOnlyList<string> Evidence { get; }

        public DeviceReport(DevicePlatform platform, DeviceFlag flags, DeviceFlag checkedFlags, string? appVersion, DeviceMachine? machine,
            IEnumerable<string>? evidence)
        {
            Platform = platform;
            Flags = flags & DeviceSpec.Known;
            Checked = (checkedFlags | flags) & DeviceSpec.Known;
            AppVersion = Clean(appVersion, DeviceSpec.VersionLen);
            Machine = machine ?? DeviceMachine.Unknown;
            var lines = new List<string>();
            if (evidence != null)
            {
                foreach (string e in evidence)
                {
                    string line = Clean(e, DeviceSpec.EvidenceLen);
                    if (line.Length == 0 || lines.Contains(line)) continue;
                    if (lines.Count >= DeviceSpec.EvidenceMax) break;
                    lines.Add(line);
                }
            }
            Evidence = lines;
        }

        public static DeviceReport From(DevicePlatform platform, DeviceScan scan, string? appVersion, DeviceMachine machine) =>
            new DeviceReport(platform, scan.Flags, scan.Checked, appVersion, machine, scan.Evidence);

        /// <summary>Báo cáo chỉ có thông tin máy, không kết quả kiểm (cờ đã kiểm rỗng): gửi khi server tắt kiểm.</summary>
        public static DeviceReport MachineOnly(DevicePlatform platform, string? appVersion, DeviceMachine machine) =>
            new DeviceReport(platform, DeviceFlag.None, DeviceFlag.None, appVersion, machine, null);

        /// <summary>Có cờ công cụ can thiệp (server nhắc người chơi).</summary>
        public bool Tampered => (Flags & DeviceSpec.Tamper) != 0;

        /// <summary>
        /// Bỏ ký tự điều khiển, cắt khoảng trắng hai đầu, cắt còn <paramref name="max"/> ký tự (như <c>core::device::clean</c>, đếm
        /// theo điểm mã: không cắt đôi một cặp surrogate).
        /// </summary>
        public static string Clean(string? s, int max)
        {
            if (string.IsNullOrEmpty(s) || max <= 0) return "";
            var b = new StringBuilder(Math.Min(s!.Length, max * 2));
            foreach (char c in s)
                if (!char.IsControl(c)) b.Append(c);
            string t = b.ToString().Trim();
            int chars = 0;
            for (int i = 0; i < t.Length; i++)
            {
                if (chars == max) return t.Substring(0, i).TrimEnd();
                if (char.IsHighSurrogate(t[i]) && i + 1 < t.Length && char.IsLowSurrogate(t[i + 1])) i++;
                chars++;
            }
            return t;
        }
    }
}
