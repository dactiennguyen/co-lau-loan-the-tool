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
        /// <summary>Thử nối lại (mỗi lần: nối, đăng nhập, vào game) trong chừng này rồi mới về màn Đăng nhập: đủ cho lúc mất sóng, khởi động
        /// lại modem hay server khởi động lại. Chỉ tính lúc app chạy, không tính lúc tắt màn hình hay ẩn app.</summary>
        public static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

        /// <summary>Chờ giữa hai lần thử (lần đầu thử ngay).</summary>
        public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);

        /// <summary>Cộng thêm ngẫu nhiên tới chừng này vào <see cref="RetryDelay"/>: server khởi động lại thì mọi máy rớt cùng lúc, không để
        /// tất cả đăng nhập lại cùng một nhịp.</summary>
        public static readonly TimeSpan RetryJitter = TimeSpan.FromSeconds(1);

        /// <summary>Server từ chối ở bước vào game chừng này lần liền thì mới thôi: lúc đó thường là tạm thời (kết nối cũ của nhân vật chưa
        /// lưu xong, lỗi database). Mật khẩu đã đổi hay tài khoản bị khoá thì bước đăng nhập của lần thử sau từ chối ngay.</summary>
        public const int EnterRefusals = 3;

        /// <summary>Vào lại được rồi mà rớt tiếp trong chừng này thì tính là chưa yên: lần nối lại sau chờ <see cref="RetryDelay"/> rồi mới
        /// thử và đếm tiếp số lần, để không đăng nhập dồn dập.</summary>
        public static readonly TimeSpan StableAfter = TimeSpan.FromSeconds(10);

        /// <summary>Từ lần thử này hộp chờ có nút "Hủy" về màn Đăng nhập. Chủ game 29/12: có ngay từ lần đầu (trước là lần 2), server
        /// bảo trì vài phút thì người chơi chọn được chờ hay thôi.</summary>
        public const int CancelFromAttempt = 1;

        /// <summary>Hạn chờ gói thử khi app quay lại (<see cref="NetClient.CheckAlive"/>): mạng di động vừa thức có thể chậm vài giây.</summary>
        public static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(8);

        /// <summary>Ngoài bản đồ (trong trận): gửi Ping rồi mà chừng này không có gói nào về thì coi là đứt mạng (<see cref="ConnectionWatch.Silent"/>).</summary>
        public static readonly TimeSpan SilenceTimeout = TimeSpan.FromSeconds(30);
    }
}
