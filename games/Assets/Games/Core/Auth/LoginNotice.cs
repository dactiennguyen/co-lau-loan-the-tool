using System;
using Games.Core.Net;

namespace Games.Core.Auth
{
    /// <summary>Một thông báo ở màn Đăng nhập: tiêu đề (rỗng: hộp ghi "Thông báo") và lời, có thể nhiều dòng.</summary>
    public sealed class LoginNoticeText
    {
        public LoginNoticeText(string title, string text)
        {
            Title = title ?? "";
            Text = text ?? "";
        }

        public string Title { get; }
        public string Text { get; }

        /// <summary>Cùng tiêu đề và lời: coi là một thông báo (đã hiện thì không hiện lại).</summary>
        public bool SameAs(LoginNoticeText? other) => other != null && other.Title == Title && other.Text == Text;
    }

    /// <summary>
    /// Gói LoginNotice (S2C 350, game-server/docs/rules/login-notice.md#gói): <c>str tiêu đề, str lời</c>. Server gửi ngay sau Welcome
    /// khi trang quản trị bật thông báo; không có gói là không có thông báo. Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class LoginNoticeMessages
    {
        public static LoginNoticeText Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            string title = r.Str();
            string text = r.Str();
            r.End();
            return new LoginNoticeText(title, text);
        }

        public static byte[] Write(LoginNoticeText notice) =>
            new PacketWriter().Str(notice.Title).Str(notice.Text).ToArray();
    }

    /// <summary>
    /// Thông báo ở màn Đăng nhập (game-server/docs/rules/login-notice.md): giữ thông báo server gửi tới khi màn Đăng nhập lấy ra để
    /// hiện. Mỗi nội dung hiện một lần mỗi lần mở app: nối lại, đăng xuất về màn Đăng nhập mà server vẫn gửi đúng thông báo đó thì
    /// không hiện nữa; trang quản trị đổi lời thì lần tới màn Đăng nhập mở (hay đang mở) hiện bản mới.
    /// </summary>
    public sealed class LoginNoticeBoard
    {
        LoginNoticeText? _pending;
        LoginNoticeText? _shown;

        /// <summary>Không có <paramref name="net"/> (test, chơi thử): chỉ nhận qua <see cref="Receive"/>.</summary>
        public LoginNoticeBoard(NetClient? net = null)
        {
            net?.Router.On(Opcodes.S2C.LoginNotice, f => Receive(LoginNoticeMessages.Read(f.Payload)));
        }

        /// <summary>Có thông báo mới chờ hiện (màn Đăng nhập đang mở thì lấy ra hiện ngay).</summary>
        public event Action? Arrived;

        /// <summary>Đang có thông báo chưa hiện.</summary>
        public bool HasPending => _pending != null;

        /// <summary>Server vừa gửi một thông báo; lời trống hay đúng thông báo đã hiện thì bỏ qua.</summary>
        public void Receive(LoginNoticeText notice)
        {
            if (notice == null || string.IsNullOrWhiteSpace(notice.Text) || notice.SameAs(_shown) || notice.SameAs(_pending)) return;
            _pending = notice;
            Arrived?.Invoke();
        }

        /// <summary>Lấy thông báo chờ hiện (null khi không có) và ghi là đã hiện.</summary>
        public LoginNoticeText? Take()
        {
            LoginNoticeText? n = _pending;
            _pending = null;
            if (n != null) _shown = n;
            return n;
        }
    }
}
