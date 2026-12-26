#nullable enable
using System;
using System.Security.Cryptography;
using System.Text;

namespace Games.Core.Device
{
    /// <summary>
    /// Mã máy của bản game (game-server/docs/rules/device.md#mã-máy): mỗi máy một mã, dùng chung cho Hello, DeviceReport và ghi nhớ đăng
    /// nhập. Mã là 128 bit đầu của SHA-256 có muối của mã máy Unity (<see cref="DeviceMachine.HashId"/>); mã gốc không rời máy. Nền tảng
    /// không đọc được mã máy (Unity trả rỗng hay <c>n/a</c>) thì tạo một lần mã ngẫu nhiên 128 bit, lưu lại, dùng mãi trên bản cài đó.
    /// </summary>
    public static class DeviceIdentity
    {
        /// <param name="hardware">mã máy gốc (<c>SystemInfo.deviceUniqueIdentifier</c>).</param>
        /// <param name="load">đọc mã ngẫu nhiên đã lưu (rỗng: chưa có).</param>
        /// <param name="save">lưu mã ngẫu nhiên vừa tạo.</param>
        /// <param name="random">16 byte ngẫu nhiên (test thay được); mặc định <see cref="RandomNumberGenerator"/>.</param>
        /// <returns><see cref="DeviceSpec.DeviceIdLen"/> chữ số hex thường.</returns>
        public static string Resolve(string? hardware, Func<string?> load, Action<string> save, Func<byte[]>? random = null)
        {
            if (load == null) throw new ArgumentNullException(nameof(load));
            if (save == null) throw new ArgumentNullException(nameof(save));
            string id = DeviceMachine.HashId(hardware);
            if (id.Length > 0) return id;
            string kept = DeviceMachine.CleanId(load());
            if (kept.Length > 0) return kept;
            byte[] bytes = (random ?? NewRandom)();
            if (bytes == null || bytes.Length < DeviceSpec.DeviceIdLen / 2) throw new ArgumentException("16 random bytes", nameof(random));
            var b = new StringBuilder(DeviceSpec.DeviceIdLen);
            for (int i = 0; i < DeviceSpec.DeviceIdLen / 2; i++) b.Append(bytes[i].ToString("x2"));
            string fresh = b.ToString();
            save(fresh);
            return fresh;
        }

        static byte[] NewRandom()
        {
            var bytes = new byte[DeviceSpec.DeviceIdLen / 2];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return bytes;
        }
    }

    /// <summary>Máy gửi trong Hello (C2S 1): nền tảng và <see cref="DeviceMachine"/> (tên máy, hệ điều hành, mã máy).</summary>
    public sealed class DeviceHello
    {
        public DeviceHello(DevicePlatform platform, DeviceMachine? machine)
        {
            Platform = platform;
            Machine = machine ?? DeviceMachine.Unknown;
        }

        public DevicePlatform Platform { get; }
        public DeviceMachine Machine { get; }
    }
}
