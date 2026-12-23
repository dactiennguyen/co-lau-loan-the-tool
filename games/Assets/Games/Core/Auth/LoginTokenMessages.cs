using Games.Core.Net;

namespace Games.Core.Auth
{
    /// <summary>
    /// Gói ghi nhớ máy (giao thức 19, game-server/docs/rules/remember.md): đăng nhập bằng mã ghi nhớ thay mật khẩu, xin mã, bỏ ghi nhớ.
    /// Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class LoginTokenMessages
    {
        /// <summary>LoginToken (C2S 330): <c>str tên, str mã</c>.</summary>
        public static byte[] Login(string? username, string? token) => new PacketWriter().Str(username ?? "").Str(token ?? "").ToArray();

        /// <summary>RememberDevice (C2S 331): <c>str mã máy đã băm</c> (<c>DeviceMachine.HashId</c>; rỗng khi không đọc được).</summary>
        public static byte[] Remember(string? deviceId) => new PacketWriter().Str(deviceId ?? "").ToArray();

        /// <summary>ForgetDevice (C2S 332): <c>str tên, str mã</c>.</summary>
        public static byte[] Forget(string? username, string? token) => Login(username, token);

        /// <summary>LoginToken (S2C 330): <c>str mã</c>; rỗng là máy này không còn mã.</summary>
        public static string Token(byte[] payload) => new PacketReader(payload).Str();

        public static byte[] Token(string? token) => new PacketWriter().Str(token ?? "").ToArray();
    }
}
