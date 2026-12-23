using Games.Core.PinLock;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        /// <summary>Khoá đồ (docs/app/hud-windows.md#khoá-đồ); null: server chưa có Khoá đồ, hay Offline.</summary>
        public PinLockState PinLock;
    }

    /// <summary>Khoá đồ theo gói PinLock gần nhất; các mốc là giờ máy (ms Unix, <c>GameClock.UtcNowMs</c>).</summary>
    public sealed class PinLockState
    {
        public PinLockKind Kind;
        public long OpenUntil, BlockedUntil, ResendAt;
        /// <summary>Số phút tự khoá sau khi nhập đúng mã; 0: không tự khoá.</summary>
        public int AutoMinutes;
        public int Tries = 5;
        /// <summary>Gmail nhận mã đặt lại, đã che; rỗng khi không xin mã được.</summary>
        public string Email = "";

        /// <summary>Đang mở mà không tự khoá (<see cref="OpenUntil"/> không dùng).</summary>
        public bool Kept => OpenUntil == long.MaxValue;

        /// <summary>Trạng thái lúc <paramref name="now"/>: hết giờ mở là đang khoá, không đợi server báo.</summary>
        public PinLockKind At(long now) => Kind == PinLockKind.Open && now >= OpenUntil ? PinLockKind.Locked : Kind;

        /// <param name="at">lúc nhận gói (ms Unix).</param>
        public static PinLockState From(PinLockInfo i, long at) => new PinLockState
        {
            Kind = i.Kind, Tries = i.Tries, Email = i.Email, AutoMinutes = i.AutoMinutes,
            OpenUntil = i.OpenSeconds == 0 ? long.MaxValue : at + i.OpenSeconds * 1000L, BlockedUntil = at + i.BlockedSeconds * 1000L, ResendAt = at + i.ResendSeconds * 1000L,
        };
    }
}
