using Games.Core.Text;

namespace Games.UI.Specs
{
    /// <summary>Màn tải lúc mở game như <c>com.d.sqa</c> của game gốc (docs/app/loading-screen.md). Khung giữa màn: <see cref="LoadingBoxSpec"/>.</summary>
    public static class SplashSpec
    {
        /// <summary>
        /// <c>sqa.render</c> (0x23e8ce4) cộng thời gian khung hình vào <c>j</c>; <c>j ≥ sqa.a = 0.5f</c> lần đầu thì mới chạy luồng
        /// khởi động. Trạng thái DONE tới khi <c>j</c> đã quá 0,5 nên sang màn Đăng nhập ngay trong khung hình đó (không chờ
        /// thêm, không mờ dần).
        /// </summary>
        public const float StartDelay = 0.5f;

        /// <summary>Chữ đầu tiên của luồng khởi động (<c>com.mh.c.sqd.run</c>).</summary>
        public static string Checking => L.T("splash.status.checking");

        /// <summary>
        /// Nối server game. Game gốc nối khi màn Đăng nhập hiện và hiện hộp chờ khi bấm Đăng nhập lúc chưa nối xong
        /// (<c>com.mh.x.sqk</c>); project đặt (02/12) nối ngay ở màn tải, màn Đăng nhập chỉ đăng nhập. Chữ lấy của game:
        /// <c>sqk.b</c> "Đang kết nối máy chủ...", lỗi nối của luồng khởi động <c>sqd.e()</c>.
        /// </summary>
        public static string Connecting => L.T("splash.status.connecting");
        public static string ConnectFailed => Games.Core.Auth.RemoteAuthService.UnreachableText;
        public static string Retry => L.T("common.button.retry");
    }
}
