using System;

namespace Games.Core.Net
{
    /// <summary>
    /// Số của việc tự nối lại (games/README.md#kết-nối-lại). Bản 1.1.2 của game gốc không tự nối lại (mất kết nối là hộp "Mất kết
    /// nối với máy chủ!" rồi về màn Đăng nhập); bản 1.1.0 có chữ "Mất kết nối, đang kết nối lại..." nhưng thư viện đó không còn để
    /// đọc số lần thử, nên các số dưới đây là của bản làm lại.
    /// </summary>
    public static class ReconnectSpec
    {
        /// <summary>Số lần thử nối lại (mỗi lần: nối, đăng nhập, vào game) trước khi về màn Đăng nhập.</summary>
        public const int MaxAttempts = 3;

        /// <summary>Chờ giữa hai lần thử (lần đầu thử ngay).</summary>
        public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);

        /// <summary>Hạn chờ gói thử khi app quay lại (<see cref="NetClient.CheckAlive"/>): mạng di động vừa thức có thể chậm vài giây.</summary>
        public static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(8);
    }
}
