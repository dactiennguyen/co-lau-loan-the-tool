using Games.Core.Security;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        /// <summary>Bảo mật (docs/app/hud-windows.md#bảo-mật); null: server chưa có Bảo mật, hay Offline.</summary>
        public SecurityState Security;
    }

    /// <summary>Gmail của tài khoản theo gói Security gần nhất.</summary>
    public sealed class SecurityState
    {
        /// <summary>Đã che; rỗng: tài khoản không có Gmail.</summary>
        public string Email = "";
        public bool Verified, VerifyOpen, HasCode;
        public int Digits = 6;
        /// <summary>Giờ máy (ms Unix) gửi lại mã được.</summary>
        public long ResendAt;

        /// <summary>Còn phải xác minh và làm được ngay.</summary>
        public bool CanVerify => !Verified && VerifyOpen && Email.Length > 0;

        /// <param name="at">lúc nhận gói (ms Unix).</param>
        public static SecurityState From(SecurityInfo i, long at) => new SecurityState
            { Email = i.Email, Verified = i.Verified, VerifyOpen = i.VerifyOpen, HasCode = i.HasCode, Digits = i.Digits, ResendAt = at + i.Wait * 1000L };
    }
}
