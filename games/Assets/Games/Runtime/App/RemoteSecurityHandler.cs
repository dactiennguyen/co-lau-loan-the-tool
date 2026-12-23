using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Security;
using Games.UI.Screens;

namespace Games
{
    /// <summary>Bảo mật ở chế độ Online: lệnh gửi qua <see cref="RemoteSecurity"/>, gói Security đổ vào <see cref="HudState.Security"/>. Đổi mật
    /// khẩu xong thì báo cho phiên: server đã xoá mọi mã ghi nhớ của tài khoản nên phiên xin mã mới cho máy này
    /// (<c>RemoteAuthService.PasswordChanged</c>); với server chưa có mã ghi nhớ thì thay mật khẩu máy đang giữ (của phiên và của ô Ghi
    /// nhớ đăng nhập). Server có mã ghi nhớ thì mật khẩu không bao giờ ghi ra máy.</summary>
    public sealed class RemoteSecurityHandler : ISecurityHandler
    {
        readonly RemoteSecurity _security;
        readonly Action<string> _passwordChanged;

        /// <param name="passwordChanged">Nhận mật khẩu mới khi server đã đổi.</param>
        public RemoteSecurityHandler(RemoteSecurity security, Action<string> passwordChanged)
        {
            _security = security ?? throw new ArgumentNullException(nameof(security));
            _passwordChanged = passwordChanged ?? throw new ArgumentNullException(nameof(passwordChanged));
        }

        public async Task<SecurityInfo> Do(SecurityOp op, params string[] texts)
        {
            SecurityInfo info = await _security.Do(op, texts);
            if (op == SecurityOp.Password && info.Op == op && info.Ok) _passwordChanged(texts[1]);
            return info;
        }

        public void Apply(HudState s) => s.Security = _security.Info != null ? SecurityState.From(_security.Info, _security.ReceivedAt) : null;

        /// <summary>Thay mật khẩu đã ghi nhớ của <paramref name="user"/> (<paramref name="password"/> rỗng: xoá, khi phiên chạy trên server
        /// có mã ghi nhớ); máy không lưu mật khẩu (không ghi nhớ, hay đã ghi nhớ bằng mã), hay nhớ tài khoản khác, thì giữ nguyên.</summary>
        public static void Remember(string user, string password)
        {
            if (AppPrefs.Remember && !string.IsNullOrEmpty(AppPrefs.LastPassword) && AccountRules.Normalize(AppPrefs.LastUser) == AccountRules.Normalize(user))
                AppPrefs.LastPassword = password;
        }
    }
}
