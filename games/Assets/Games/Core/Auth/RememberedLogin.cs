namespace Games.Core.Auth
{
    /// <summary>
    /// Phần "Ghi nhớ đăng nhập" của màn Đăng nhập (games/README.md#ghi-nhớ-đăng-nhập): mở màn thì điền gì vào hai ô, bấm Đăng nhập thì
    /// gửi mã ghi nhớ hay mật khẩu, đăng nhập xong thì máy ghi lại gì. Máy có mã ghi nhớ của tài khoản thì ô Mật khẩu để trống với
    /// dấu che và <see cref="UseToken"/> bật; người chơi sửa ô tên hay ô mật khẩu là quay về đăng nhập bằng mật khẩu.
    /// </summary>
    public sealed class RememberedLogin
    {
        /// <summary>Bấm Đăng nhập lúc này là đăng nhập bằng mã ghi nhớ của máy (ô Mật khẩu trống, hiện dấu che).</summary>
        public bool UseToken { get; private set; }

        /// <summary>
        /// Mở màn Đăng nhập: trả tên và mật khẩu điền vào hai ô. Có ghi nhớ và ô tên trống thì điền tài khoản đã ghi nhớ. Tên trong ô
        /// đúng là tài khoản đó: máy có mã ghi nhớ thì không điền mật khẩu (máy không giữ) và bật <see cref="UseToken"/>; chưa có mã mà
        /// còn mật khẩu bản trước lưu thì điền mật khẩu đó để đăng nhập một lần cuối, lấy mã.
        /// </summary>
        /// <param name="typed">tên đang có trong ô (vừa đăng ký xong, hay gõ dở).</param>
        /// <param name="hasToken">máy đang giữ mã ghi nhớ của <paramref name="lastUser"/>.</param>
        /// <param name="savedPassword">mật khẩu bản trước lưu cho <paramref name="lastUser"/>; rỗng khi không có.</param>
        public (string Username, string Password) Open(string? typed, bool remember, string? lastUser, bool hasToken, string? savedPassword)
        {
            UseToken = false;
            string username = typed ?? "";
            string last = lastUser ?? "";
            if (!remember) return (username, "");
            if (username.Length == 0) username = last;
            // So tên đã chuẩn hoá: ô tên giữ chữ người chơi gõ ("Tester01"), tài khoản đã ghi nhớ là tên server trả ("tester01").
            if (last.Length == 0 || AccountRules.Normalize(username) != AccountRules.Normalize(last)) return (username, "");
            if (!hasToken) return (username, savedPassword ?? "");
            UseToken = true;
            return (username, "");
        }

        /// <summary>Người chơi sửa ô tên hay ô mật khẩu, hay server vừa từ chối mã: từ đây đăng nhập bằng mật khẩu gõ trong ô.</summary>
        public void Typed() => UseToken = false;

        /// <summary>
        /// Đăng nhập được: tên và mật khẩu máy ghi lại. Không ghi nhớ thì không ghi gì. Lần đăng nhập chạy trên server có mã ghi nhớ
        /// (<paramref name="tokenServer"/>: giao thức đã chào từ 19 trở lên, <c>RemoteAuthService.TokenServer</c>) thì không bao giờ ghi mật
        /// khẩu, kể cả khi server không cấp mã (mật khẩu bản trước lưu cũng bị xoá); chỉ với server chưa có mã ghi nhớ (hay chế độ
        /// Offline) mới ghi mật khẩu như bản trước.
        /// </summary>
        public static (string LastUser, string LastPassword) Keep(bool remember, string? username, string? password, bool tokenServer) =>
            (remember ? username ?? "" : "", remember && !tokenServer ? password ?? "" : "");

        /// <summary>
        /// Đăng nhập được bằng tài khoản <paramref name="username"/>: máy có phải thôi ghi nhớ tài khoản <paramref name="remembered"/>
        /// (đang được ghi nhớ trước lần đăng nhập này) không. Có khi không tick "Ghi nhớ đăng nhập", hay khi vừa đăng nhập tài khoản khác
        /// (máy chỉ nhớ một tài khoản): mã ghi nhớ của tài khoản cũ phải bỏ ở máy và ở server trước khi tên mới ghi đè lên.
        /// </summary>
        public static bool Forgets(bool remember, string? remembered, string? username) =>
            AccountRules.Normalize(remembered).Length > 0 && (!remember || AccountRules.Normalize(remembered) != AccountRules.Normalize(username));
    }
}
