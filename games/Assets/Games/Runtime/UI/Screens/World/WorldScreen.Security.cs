using Games.Core.Security;

namespace Games.UI.Screens
{
    // Bảo mật (docs/app/hud-windows.md#bảo-mật).
    public sealed partial class WorldScreen
    {
        RemoteSecurity _security;
        RemoteSecurityHandler _securityHandler;

        void AttachSecurity(RemoteSecurity security)
        {
            if (_security == security) return;
            if (_security != null) _security.Changed -= ApplySecurity;
            _security = security;
            _securityHandler = security != null ? new RemoteSecurityHandler(security, KeepPassword) : null;
            _hud.SecurityHandler = _securityHandler;
            if (_security == null)
            {
                _hud.State.Security = null;
                _hud.CloseSecurity();
                return;
            }
            _security.Changed += ApplySecurity;
            ApplySecurity();
        }

        void ApplySecurity()
        {
            _securityHandler.Apply(_hud.State);
            _hud.SecurityUpdated();
        }

        void KeepPassword(string password)
        {
            if (App == null) return;
            Games.Core.Auth.RemoteAuthService auth = App.Services.RemoteAuth;
            auth?.PasswordChanged(password);
            // Phiên đăng nhập trên server có mã ghi nhớ thì máy không ghi mật khẩu ra đĩa: mật khẩu bản trước còn lưu (đã hết đúng) bị xoá.
            if (App.Session != null) RemoteSecurityHandler.Remember(App.Session.Username, auth != null && auth.TokenServer ? "" : password);
        }
    }
}
