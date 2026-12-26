using Games.Core.Auth;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Thông báo ở màn Đăng nhập (game-server/docs/rules/login-notice.md#gói): byte của S2C LoginNotice khớp vector của server.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] LoginNoticeCovered = { "s2c LoginNotice", "s2c LoginNotice(no title)" };

        [Test]
        public void Login_notice_packet()
        {
            Assert.AreEqual(350, Opcodes.S2C.LoginNotice);
            byte[] bytes = V("s2c LoginNotice", Opcodes.S2C.LoginNotice).Bytes;
            LoginNoticeText n = LoginNoticeMessages.Read(bytes);
            Assert.AreEqual(("OPEN TEST", "Mở cửa 8h\nngày 27"), (n.Title, n.Text));
            Same(bytes, LoginNoticeMessages.Write(n), "LoginNotice mã hoá lại");

            byte[] untitled = V("s2c LoginNotice(no title)", Opcodes.S2C.LoginNotice).Bytes;
            n = LoginNoticeMessages.Read(untitled);
            Assert.AreEqual(("", "Bảo trì"), (n.Title, n.Text));
            Same(untitled, LoginNoticeMessages.Write(n), "LoginNotice không tiêu đề mã hoá lại");
        }
    }
}
