using System;
using System.Security.Cryptography;
using System.Text;

namespace Games.Core.Device
{
    /// <summary>
    /// Máy đang chạy game, gửi trong mọi DeviceReport (game-server/docs/rules/device.md): tên máy, hệ điều hành và mã máy đã băm. Mã máy
    /// gốc (<c>SystemInfo.deviceUniqueIdentifier</c>) không rời máy: chỉ gửi 128 bit đầu của SHA-256, đủ để quản trị viên thấy nhiều tài
    /// khoản dùng chung một máy. Đọc trên luồng chính lúc dựng; chữ đã làm sạch như server.
    /// </summary>
    public sealed class DeviceMachine
    {
        /// <summary>Tiền tố trước mã gốc khi băm, để mã đã băm không trùng với mã của app khác băm cùng cách.</summary>
        const string HashSalt = "anhhungloanthe-device:";

        public static readonly DeviceMachine Unknown = new DeviceMachine("", "", "");

        public string Model { get; }
        public string Os { get; }
        /// <summary><see cref="DeviceSpec.DeviceIdLen"/> chữ số hex thường; rỗng khi không đọc được.</summary>
        public string Id { get; }

        /// <param name="id">mã máy đã băm (<see cref="HashId"/>); sai dạng thì thành rỗng.</param>
        public DeviceMachine(string? model, string? os, string? id)
        {
            Model = DeviceReport.Clean(model, DeviceSpec.ModelLen);
            Os = DeviceReport.Clean(os, DeviceSpec.OsLen);
            Id = CleanId(id);
        }

        /// <summary>
        /// Băm mã máy gốc. Rỗng, toàn khoảng trắng hay <c>n/a</c> (Unity trả khi nền tảng không có, <c>SystemInfo.unsupportedIdentifier</c>)
        /// thì trả rỗng.
        /// </summary>
        public static string HashId(string? raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length == 0 || string.Equals(s, "n/a", StringComparison.OrdinalIgnoreCase)) return "";
            byte[] hash;
            using (var sha = SHA256.Create())
                hash = sha.ComputeHash(Encoding.UTF8.GetBytes(HashSalt + s));
            var b = new StringBuilder(DeviceSpec.DeviceIdLen);
            for (int i = 0; i < DeviceSpec.DeviceIdLen / 2; i++) b.Append(hash[i].ToString("x2"));
            return b.ToString();
        }

        /// <summary>Như <c>core::device::device_id</c>: đúng <see cref="DeviceSpec.DeviceIdLen"/> chữ số hex (về chữ thường), khác thì rỗng.</summary>
        public static string CleanId(string? id)
        {
            string s = (id ?? "").Trim();
            if (s.Length != DeviceSpec.DeviceIdLen) return "";
            foreach (char c in s)
                if (!Uri.IsHexDigit(c)) return "";
            return s.ToLowerInvariant();
        }
    }
}
