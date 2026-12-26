using Games.Core.Auth;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Thông báo ở màn Đăng nhập: mỗi nội dung hiện một lần mỗi lần mở app, đổi lời thì hiện lại.</summary>
    public class LoginNoticeBoardTests
    {
        static LoginNoticeText N(string title, string text) => new LoginNoticeText(title, text);

        [Test]
        public void Shows_once_until_the_text_changes()
        {
            var board = new LoginNoticeBoard();
            int arrived = 0;
            board.Arrived += () => arrived++;
            Assert.IsNull(board.Take(), "chưa có gì");

            board.Receive(N("OPEN TEST", "Mở cửa 8h ngày 27"));
            Assert.AreEqual(1, arrived);
            LoginNoticeText got = board.Take();
            Assert.AreEqual(("OPEN TEST", "Mở cửa 8h ngày 27"), (got.Title, got.Text));
            Assert.IsNull(board.Take(), "lấy một lần");

            // Nối lại, đăng xuất về màn Đăng nhập: server gửi lại đúng thông báo đó thì không hiện nữa.
            board.Receive(N("OPEN TEST", "Mở cửa 8h ngày 27"));
            Assert.AreEqual(1, arrived);
            Assert.IsFalse(board.HasPending);

            // Trang quản trị đổi lời: hiện bản mới.
            board.Receive(N("OPEN TEST", "Lùi sang 10h ngày 27"));
            Assert.AreEqual(2, arrived);
            Assert.AreEqual("Lùi sang 10h ngày 27", board.Take().Text);
        }

        [Test]
        public void Same_pending_notice_twice_arrives_once_and_empty_text_is_ignored()
        {
            var board = new LoginNoticeBoard();
            int arrived = 0;
            board.Arrived += () => arrived++;
            board.Receive(N("", "Bảo trì"));
            board.Receive(N("", "Bảo trì"));
            board.Receive(N("Tiêu đề", "   "));
            Assert.AreEqual(1, arrived);
            LoginNoticeText got = board.Take();
            Assert.AreEqual(("", "Bảo trì"), (got.Title, got.Text));
            Assert.IsNull(board.Take());
        }
    }
}
