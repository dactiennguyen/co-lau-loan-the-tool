namespace Games.Core.Net
{
    /// <summary>Tình trạng của game lúc kết nối đóng, đủ để quyết định có tự nối lại không.</summary>
    public readonly struct ReconnectContext
    {
        public ReconnectContext(bool online, bool inGame, bool canRelogin, bool reconnecting)
        {
            Online = online;
            InGame = inGame;
            CanRelogin = canRelogin;
            Reconnecting = reconnecting;
        }

        /// <summary>Chế độ Online (Offline không có kết nối để nối lại).</summary>
        public bool Online { get; }

        /// <summary>Đã vào game với một nhân vật (bản đồ hay trận), không phải đang ở màn Đăng nhập, Tạo nhân vật.</summary>
        public bool InGame { get; }

        /// <summary>Còn tài khoản, mật khẩu của phiên trong bộ nhớ.</summary>
        public bool CanRelogin { get; }

        /// <summary>Đang nối lại: lần đóng này là của một lần thử, lần thử tự xử lý.</summary>
        public bool Reconnecting { get; }
    }

    /// <summary>
    /// Khi nào tự nối lại (games/README.md#kết-nối-lại): chỉ khi đứt mạng (<see cref="CloseCause.Transport"/>) lúc đang trong game.
    /// Server đóng kèm câu báo (vào game ở nơi khác, khoá tài khoản, quản trị viên đẩy ra, server đầy, sai phiên bản), client tự
    /// đóng (đăng xuất, đổi chế độ), gói sai khung, chế độ Offline: không nối lại.
    /// </summary>
    public static class ReconnectPolicy
    {
        public static bool ShouldReconnect(CloseCause cause, ReconnectContext context) =>
            cause == CloseCause.Transport && context.Online && context.InGame && context.CanRelogin && !context.Reconnecting;
    }
}
