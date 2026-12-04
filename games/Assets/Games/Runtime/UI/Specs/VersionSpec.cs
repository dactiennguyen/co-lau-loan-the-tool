using Games.Core.Text;

namespace Games.UI.Specs
{
    /// <summary>
    /// Kiểm tra phiên bản lúc mở game (docs/app/loading-screen.md mục "Kiểm tra phiên bản", games/README.md mục "Kiểm tra
    /// phiên bản"). Game gốc (<c>com.mh.c.sqd.d()</c>, JSON đọc ở <c>com.mh.c.sqp.a</c>) tải <c>&lt;gốc&gt;&lt;nền tảng&gt;.json</c>;
    /// bản làm lại đọc file workflow "Game publish" đăng kèm release Latest của repo tải game.
    /// </summary>
    public static class VersionSpec
    {
        /// <summary>
        /// Link cố định tới file của release Latest (project đặt 04/12): <c>version-&lt;nền tảng&gt;.json</c>. Link tải file
        /// của GitHub không tính vào giới hạn 60 lần mỗi giờ của API.
        /// </summary>
        public const string BaseUrl = "https://github.com/anhhungloanthe/anhhungloanthe-release/releases/latest/download/version-";

        /// <summary>Hằng <c>sqp.a = 1</c> của game gốc: bản bố cục JSON (trường <c>schema</c>).</summary>
        public const int Schema = 1;

        /// <summary>
        /// Thời gian chờ mỗi lần tải (giây) và số lần thử. Game gốc có hằng 4000 / 10000 ms và 2 / 3 lần của <c>sqd</c>
        /// (gán cho bước nào là OPEN); bản làm lại lấy 4 s, 2 lần để màn tải không đứng lâu.
        /// </summary>
        public const int TimeoutSeconds = 4, Tries = 2;

        /// <summary>Chữ hộp bắt buộc cập nhật (<c>sqd.i</c>), dùng khi JSON không có <c>message</c> (<c>sqp.b</c>).</summary>
        public static string Required => L.T("version.required");

        /// <summary>Nút của hộp bắt buộc (<c>sqb.a(String, String)</c> 0x1b5ed2c): Cập nhật mở <c>updateUrl</c> rồi thoát, Thoát thì thoát.</summary>
        public static string Update => L.T("version.update");
        public static string Quit => L.T("common.button.quit");

        /// <summary>
        /// Có bản mới hơn nhưng chưa bắt buộc: game gốc chỉ ghi log ("Co ban moi hon (khong bat buoc)"); bản làm lại hỏi một
        /// lần mỗi bản (người dùng 04/12). Để sau thì không hỏi lại bản đó.
        /// </summary>
        public static string Optional(string latest) => L.F("version.optional", ("latest", latest));
        public static string Later => L.T("version.later");

        /// <summary>PlayerPrefs: bản người chơi đã chọn Để sau.</summary>
        public const string SkippedKey = "version.skipped";
    }
}
