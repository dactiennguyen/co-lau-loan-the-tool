using Games.Core.Net;

namespace Games.Core.Auth
{
    /// <summary>
    /// Gói ghi nhớ máy (giao thức 19, game-server/docs/rules/remember.md): đăng nhập bằng mã ghi nhớ thay mật khẩu, xin mã, bỏ ghi nhớ.
    /// Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class LoginTokenMessages
    {
        /// <summary>LoginToken (C2S 330): <c>str tên, str mã</c>; có ô mã xác nhận (<paramref name="captchaId"/> khác 0) hay có vé thì thêm
        /// <c>u32 mã, str đáp án</c> như gói Login (<see cref="AuthMessages.Login"/>, mã 0 là đáp án chứa vé); không thì như cũ.</summary>
        public static byte[] Login(string? username, string? token, uint captchaId = 0, string? captcha = null, string? ticket = null)
        {
            PacketWriter w = new PacketWriter().Str(username ?? "").Str(token ?? "");
            if (captchaId != 0) w.U32(captchaId).Str(captcha ?? "");
            else if (!string.IsNullOrEmpty(ticket)) w.U32(0).Str(ticket);
            return w.ToArray();
        }

        /// <summary>ForgetDevice dùng lại bố cục hai chuỗi của LoginToken, không có ô thêm.</summary>
        static byte[] Pair(string? username, string? token) => new PacketWriter().Str(username ?? "").Str(token ?? "").ToArray();

        /// <summary>RememberDevice (C2S 331): <c>str mã máy đã băm</c> (<c>DeviceMachine.HashId</c>; rỗng khi không đọc được).</summary>
        public static byte[] Remember(string? deviceId) => new PacketWriter().Str(deviceId ?? "").ToArray();

        /// <summary>ForgetDevice (C2S 332): <c>str tên, str mã</c>.</summary>
        public static byte[] Forget(string? username, string? token) => Pair(username, token);

        /// <summary>LoginToken (S2C 330): <c>str mã</c>; rỗng là máy này không còn mã.</summary>
        public static string Token(byte[] payload) => new PacketReader(payload).Str();

        public static byte[] Token(string? token) => new PacketWriter().Str(token ?? "").ToArray();
    }
}
