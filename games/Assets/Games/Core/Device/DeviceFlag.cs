using System;

namespace Games.Core.Device
{
    /// <summary>
    /// Cờ của DeviceReport (C2S 260), cùng bit với <c>core::device::DeviceFlag</c> của server (game-server/docs/rules/device.md).
    /// Bit lạ server bỏ. Thêm cờ: thêm ở cả hai phía và trong <see cref="DeviceSpec.Known"/>.
    /// </summary>
    [Flags]
    public enum DeviceFlag : uint
    {
        None = 0,
        Root = 1u << 0,
        Jailbreak = 1u << 1,
        Emulator = 1u << 2,
        Frida = 1u << 3,
        Hook = 1u << 4,
        Debugger = 1u << 5,
        InjectedLib = 1u << 6,
        CheatProcess = 1u << 7,
        SipOff = 1u << 8,
        SystemDebuggable = 1u << 9,
        /// <summary>Lần kiểm trước chết giữa chừng (cờ PlayerPrefs còn bật lúc mở game): phiên này bỏ phần kiểm native. Server chỉ lưu.</summary>
        CheckCrashed = 1u << 10,
    }

    /// <summary>Byte nền tảng của DeviceReport (<c>core::device::Platform</c>).</summary>
    public enum DevicePlatform : byte
    {
        Unknown = 0,
        Android = 1,
        Ios = 2,
        Windows = 3,
        MacOs = 4,
        Linux = 5,
    }

    /// <summary>Giới hạn của DeviceReport, như <c>core::device</c> của server (server cắt lại, client cắt trước cho gói nhỏ).</summary>
    public static class DeviceSpec
    {
        /// <summary>Mọi cờ server biết (0x7ff).</summary>
        public const DeviceFlag Known = (DeviceFlag)0x7ffu;

        /// <summary>Cờ công cụ can thiệp (cảnh báo <c>device_tamper</c>, server nhắc người chơi một lần mỗi phiên).</summary>
        public const DeviceFlag Tamper = DeviceFlag.Frida | DeviceFlag.Hook | DeviceFlag.Debugger | DeviceFlag.InjectedLib | DeviceFlag.CheatProcess;

        /// <summary>Số dòng bằng chứng tối đa (server: quá thì Error).</summary>
        public const int EvidenceMax = 16;

        /// <summary>Số dòng bằng chứng tối đa của một cờ, để một cờ nhiều dấu vết không chiếm hết chỗ của cờ khác.</summary>
        public const int EvidencePerFlag = 4;

        /// <summary>Số ký tự tối đa của một dòng bằng chứng, của phiên bản app, của tên máy.</summary>
        public const int EvidenceLen = 64;
        public const int VersionLen = 32;
        public const int ModelLen = 64;

        /// <summary>Số ký tự tối đa của tên hệ điều hành; số chữ số hex của mã máy đã băm (128 bit).</summary>
        public const int OsLen = 64;
        public const int DeviceIdLen = 32;

        /// <summary>Khoảng kiểm lại nhỏ nhất (giây). Server bỏ im lặng báo cáo cách lần nhận trước dưới 60 giây (<c>REPORT_GAP_MS</c>);
        /// kiểm lại tính từ lúc bắt đầu quét nên hai lượt quét dài ngắn khác nhau có thể gửi gần nhau hơn khoảng này, vì vậy chừa thêm 30
        /// giây để báo cáo có cờ mới không bị bỏ.</summary>
        public const int MinRecheckSecs = 90;

        /// <summary>Byte của bộ đệm chữ mà phần kiểm native ghi bằng chứng vào (dòng cách nhau bằng '\n', kết thúc bằng 0).</summary>
        public const int NativeBufferBytes = 2048;

        /// <summary>Số lần chết giữa lúc kiểm (cùng bản app) thì thôi hẳn phần kiểm native cho tới bản app sau.</summary>
        public const int MaxCrashes = 2;

        /// <summary>Số dòng /proc/self/maps, số tiến trình, số thư viện tối đa mỗi lần quét (máy lạ có hàng chục nghìn dòng).</summary>
        public const int MaxLines = 20000;
        public const int MaxProcesses = 4000;

        /// <summary>Cổng mặc định của frida-server.</summary>
        public const int FridaPort = 27042;

        /// <summary>Thời gian chờ nối thử cổng Frida (ms).</summary>
        public const int PortTimeoutMs = 250;
    }
}
