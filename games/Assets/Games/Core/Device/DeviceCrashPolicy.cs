namespace Games.Core.Device
{
    /// <summary>Quyết định lúc mở game của chốt chặn crash (<see cref="DeviceCrashPolicy.Decide"/>).</summary>
    public readonly struct DeviceCrashVerdict
    {
        /// <summary>Lần mở game này được chạy phần kiểm native.</summary>
        public readonly bool NativeAllowed;
        /// <summary>Báo cờ <see cref="DeviceFlag.CheckCrashed"/> (phần native bị bỏ vì từng chết giữa lúc kiểm).</summary>
        public readonly bool Crashed;
        /// <summary>Số lần chết cần lưu lại.</summary>
        public readonly int Crashes;

        public DeviceCrashVerdict(bool nativeAllowed, bool crashed, int crashes)
        {
            NativeAllowed = nativeAllowed;
            Crashed = crashed;
            Crashes = crashes;
        }
    }

    /// <summary>
    /// Chốt chặn crash của phần kiểm native: trước khi chạy đặt cờ "đang kiểm" (file <c>dev_chk_running</c>), xong thì luồng quét xoá
    /// ngay. Mở game mà cờ còn 1 là lần trước chết giữa lúc kiểm: lần này bỏ phần native, chỉ chạy phần đọc file bằng C# và báo
    /// <see cref="DeviceFlag.CheckCrashed"/>. Chết <see cref="DeviceSpec.MaxCrashes"/> lần ở cùng bản app thì thôi native hẳn tới bản sau
    /// (không để người chơi cứ mở game là văng xen kẽ).
    /// </summary>
    public static class DeviceCrashPolicy
    {
        /// <param name="leftRunning">cờ "đang kiểm" còn 1 lúc mở game.</param>
        /// <param name="crashes">số lần chết đã lưu của bản app này.</param>
        /// <param name="versionChanged">bản app khác lần lưu trước: đếm lại từ 0.</param>
        public static DeviceCrashVerdict Decide(bool leftRunning, int crashes, bool versionChanged)
        {
            int count = versionChanged || crashes < 0 ? 0 : crashes;
            if (leftRunning) count++;
            bool blocked = leftRunning || count >= DeviceSpec.MaxCrashes;
            return new DeviceCrashVerdict(!blocked, blocked, count);
        }
    }

    /// <summary>Nơi giữ cờ "đang kiểm" (Unity: một file trong persistentDataPath). Dựng và <see cref="Begin"/> trên luồng chính;
    /// <see cref="End"/> gọi trên luồng quét nên phải an toàn đa luồng.</summary>
    public interface IDeviceCrashGuard
    {
        /// <summary>Lần mở game này được chạy phần kiểm native.</summary>
        bool NativeAllowed { get; }

        /// <summary>Phần native bị bỏ vì từng chết giữa lúc kiểm: báo cờ <see cref="DeviceFlag.CheckCrashed"/>.</summary>
        bool Crashed { get; }

        /// <summary>Đặt cờ "đang kiểm" và lưu ngay, trước khi phần native chạy.</summary>
        void Begin();

        /// <summary>Xoá cờ "đang kiểm" khi phần native đã xong; gọi trên luồng quét (không dùng API Unity).</summary>
        void End();
    }

    /// <summary>
    /// Phần quét của một nền tảng. <see cref="Scan"/> chạy trên luồng nền: không gọi API Unity, không ném ngoại lệ (tự bắt từng phần
    /// kiểm), không bao giờ làm văng game.
    /// </summary>
    public interface IDeviceProbe
    {
        DevicePlatform Platform { get; }

        /// <param name="native">false: chỉ phần đọc file bằng C# (chốt chặn crash đang chặn native).</param>
        DeviceScan Scan(bool native);
    }
}
