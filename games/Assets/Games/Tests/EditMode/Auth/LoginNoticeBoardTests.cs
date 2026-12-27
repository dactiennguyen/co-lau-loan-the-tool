using System.Collections.Generic;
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

    /// <summary>App nguy hiểm (game-server/docs/rules/package-guard.md): quét theo danh sách server gửi, cảnh báo theo nhóm khớp.</summary>
    public class PackageGuardTests
    {
        const string Hack = "catch_.me_.if_.you_.can_", Clone = "com.lbe.parallel.intl";

        static List<PackageGroup> Groups() => new List<PackageGroup>
        {
            new PackageGroup("Gỡ app hack", false, new[] { Hack, "com.cih.game_cih" }),
            new PackageGroup("Không nên dùng app nhân bản", true, new[] { Clone }),
            new PackageGroup("Gỡ app hack", false, new[] { "com.cih.game_cih" }),
        };

        [Test]
        public void Nothing_before_the_list_and_clean_device_has_no_warning()
        {
            var installed = new HashSet<string>();
            var guard = new PackageGuard(null, installed.Contains);
            int changed = 0;
            guard.Changed += () => changed++;
            guard.Rescan();
            Assert.IsNull(guard.Current, "chưa nhận danh sách: không quét");
            guard.Receive(Groups());
            Assert.IsNull(guard.Current);
            Assert.IsFalse(guard.Blocked);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void Allowed_group_warns_without_blocking()
        {
            var installed = new HashSet<string> { Clone, "com.khac" };
            var guard = new PackageGuard(null, installed.Contains);
            guard.Receive(Groups());
            Assert.IsFalse(guard.Blocked);
            CollectionAssert.AreEqual(new[] { "Không nên dùng app nhân bản" }, guard.Current.Messages);
        }

        [Test]
        public void Reset_drops_the_list_and_the_warning()
        {
            var installed = new HashSet<string> { "com.cih.game_cih" };
            var guard = new PackageGuard(null, installed.Contains);
            guard.Receive(Groups());
            Assert.IsTrue(guard.Blocked);
            int changed = 0;
            guard.Changed += () => changed++;
            guard.Reset();
            Assert.IsNull(guard.Current, "kết nối mới chưa gửi danh sách: không còn hộp cũ");
            Assert.IsFalse(guard.Blocked);
            Assert.AreEqual(1, changed);
            guard.Rescan();
            Assert.IsNull(guard.Current, "quét lại không dùng danh sách cũ");
            guard.Reset();
            Assert.AreEqual(1, changed, "không có gì để bỏ thì không báo");
        }

        [Test]
        public void Blocked_group_blocks_and_rescan_follows_uninstall()
        {
            var installed = new HashSet<string> { "com.cih.game_cih", Clone };
            var guard = new PackageGuard(null, installed.Contains);
            int changed = 0;
            guard.Changed += () => changed++;
            guard.Receive(Groups());
            Assert.IsTrue(guard.Blocked);
            // Hai nhóm chặn cùng lời: một lần; theo thứ tự nhóm.
            CollectionAssert.AreEqual(new[] { "Gỡ app hack", "Không nên dùng app nhân bản" }, guard.Current.Messages);
            Assert.AreEqual("Gỡ app hack\n\nKhông nên dùng app nhân bản", guard.Current.Text);
            Assert.AreEqual(1, changed);

            guard.Rescan();
            Assert.AreEqual(1, changed, "quét lại cùng kết quả: không báo đổi");

            installed.Remove("com.cih.game_cih");
            guard.Rescan();
            Assert.IsFalse(guard.Blocked);
            Assert.AreEqual(2, changed);

            installed.Clear();
            guard.Rescan();
            Assert.IsNull(guard.Current);
            Assert.AreEqual(3, changed);
        }

        [Test]
        public void Probe_errors_count_as_not_installed_and_each_package_is_asked_once()
        {
            var asked = new List<string>();
            var guard = new PackageGuard(null, p =>
            {
                asked.Add(p);
                if (p == Hack) throw new System.InvalidOperationException("JNI");
                return p == "com.cih.game_cih";
            });
            guard.Receive(Groups());
            Assert.IsTrue(guard.Blocked);
            CollectionAssert.AreEqual(new[] { Hack, "com.cih.game_cih", Clone }, asked);
        }

        [Test]
        public void Ios_schemes_fit_the_plist_limit()
        {
            Assert.LessOrEqual(PackageGuardSpec.IosSchemes.Length, 50);
            CollectionAssert.AllItemsAreUnique(PackageGuardSpec.IosSchemes);
            foreach (string s in PackageGuardSpec.IosSchemes) StringAssert.IsMatch("^[a-z][a-z0-9+.-]*$", s);
        }
    }
}
