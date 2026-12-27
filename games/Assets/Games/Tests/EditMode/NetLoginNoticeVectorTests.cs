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

        static readonly string[] PackageGuardCovered = { "s2c PackageCheck", "c2s PackageReport", "c2s PackageReport(none)" };

        /// <summary>App nguy hiểm (game-server/docs/rules/package-guard.md#gói): PackageCheck, PackageReport khớp vector của server.</summary>
        [Test]
        public void Package_guard_packets()
        {
            Assert.AreEqual(360, Opcodes.S2C.PackageCheck);
            Assert.AreEqual(360, Opcodes.C2S.PackageReport);
            byte[] bytes = V("s2c PackageCheck", Opcodes.S2C.PackageCheck).Bytes;
            var groups = PackageGuardMessages.ReadCheck(bytes);
            Assert.AreEqual(2, groups.Count);
            Assert.AreEqual(("Gỡ app hack\nrồi vào lại", false), (groups[0].Message, groups[0].Allow));
            CollectionAssert.AreEqual(new[] { "catch_.me_.if_.you_.can_", "com.cih.game_cih" }, groups[0].Packages);
            Assert.AreEqual(("Không nên dùng app nhân bản", true), (groups[1].Message, groups[1].Allow));
            CollectionAssert.AreEqual(new[] { "com.lbe.parallel.intl" }, groups[1].Packages);
            Same(bytes, PackageGuardMessages.WriteCheck(groups), "PackageCheck mã hoá lại");

            byte[] report = V("c2s PackageReport", Opcodes.C2S.PackageReport).Bytes;
            CollectionAssert.AreEqual(new[] { "com.lbe.parallel.intl" }, PackageGuardMessages.ReadReport(report));
            Same(report, PackageGuardMessages.WriteReport(new[] { "com.lbe.parallel.intl" }), "PackageReport mã hoá lại");
            byte[] none = V("c2s PackageReport(none)", Opcodes.C2S.PackageReport).Bytes;
            Same(none, PackageGuardMessages.WriteReport(new string[0]), "PackageReport rỗng mã hoá lại");
        }
    }
}
