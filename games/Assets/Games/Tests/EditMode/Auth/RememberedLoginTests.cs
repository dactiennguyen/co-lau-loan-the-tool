using Games.Core.Auth;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// "Ghi nhớ đăng nhập" bằng mã ghi nhớ máy (games/README.md#ghi-nhớ-đăng-nhập): màn Đăng nhập điền gì, gửi mã hay mật khẩu, máy ghi
    /// lại gì; nơi giữ mã trong bộ nhớ; byte của các gói ghi nhớ máy.
    /// </summary>
    public class RememberedLoginTests
    {
        [Test]
        public void A_remembered_account_with_a_token_shows_no_password_and_uses_the_token()
        {
            var form = new RememberedLogin();
            (string user, string pass) = form.Open("", remember: true, lastUser: "tester01", hasToken: true, savedPassword: "");
            Assert.AreEqual(("tester01", ""), (user, pass), "máy không giữ mật khẩu: ô Mật khẩu trống");
            Assert.IsTrue(form.UseToken);

            // Sửa ô tên hay ô mật khẩu: từ đó là đăng nhập bằng mật khẩu.
            form.Typed();
            Assert.IsFalse(form.UseToken);
            // Mở lại màn (đăng xuất rồi quay lại): lại dùng mã.
            form.Open("tester01", true, "tester01", true, "");
            Assert.IsTrue(form.UseToken);
        }

        [Test]
        public void An_install_that_still_has_a_saved_password_fills_it_once()
        {
            var form = new RememberedLogin();
            (string user, string pass) = form.Open("", true, "tester01", hasToken: false, savedPassword: "matkhau-12345");
            Assert.AreEqual(("tester01", "matkhau-12345"), (user, pass), "bản trước lưu mật khẩu: điền để đăng nhập một lần, lấy mã");
            Assert.IsFalse(form.UseToken);
        }

        /// <summary>Ô tên còn chữ người chơi gõ ("Tester01 "), tài khoản đã ghi nhớ là tên server trả ("tester01"): vẫn là một tài
        /// khoản, dùng mã ghi nhớ chứ không bắt gõ lại mật khẩu.</summary>
        [Test]
        public void The_name_as_typed_still_matches_the_remembered_account()
        {
            var form = new RememberedLogin();
            Assert.AreEqual(("Tester01 ", ""), form.Open("Tester01 ", true, "tester01", hasToken: true, savedPassword: ""));
            Assert.IsTrue(form.UseToken);
            Assert.AreEqual(("TESTER01", "matkhau-12345"), form.Open("TESTER01", true, "tester01", hasToken: false, savedPassword: "matkhau-12345"));
            Assert.IsFalse(form.UseToken);
        }

        [Test]
        public void Nothing_is_filled_without_remember_or_for_another_account()
        {
            var form = new RememberedLogin();
            Assert.AreEqual(("", ""), form.Open("", remember: false, "tester01", true, "matkhau-12345"));
            Assert.IsFalse(form.UseToken);
            // Vừa đăng ký tài khoản khác: tên đó, không mật khẩu, không dùng mã của tài khoản đã ghi nhớ.
            Assert.AreEqual(("tester02", ""), form.Open("tester02", true, "tester01", true, "matkhau-12345"));
            Assert.IsFalse(form.UseToken);
            Assert.AreEqual(("", ""), form.Open(null, true, "", true, "matkhau-12345"), "chưa ghi nhớ ai");
            Assert.IsFalse(form.UseToken);
        }

        [Test]
        public void After_login_the_device_keeps_a_password_only_for_a_server_without_tokens()
        {
            Assert.AreEqual(("tester01", ""), RememberedLogin.Keep(true, "tester01", "matkhau-12345", tokenServer: true),
                "server có mã ghi nhớ: không ghi mật khẩu, kể cả khi server không cấp mã; mật khẩu bản trước lưu bị xoá");
            Assert.AreEqual(("tester01", "matkhau-12345"), RememberedLogin.Keep(true, "tester01", "matkhau-12345", tokenServer: false),
                "server chưa có mã ghi nhớ: như bản trước");
            Assert.AreEqual(("", ""), RememberedLogin.Keep(false, "tester01", "matkhau-12345", false), "không ghi nhớ");
            Assert.AreEqual(("", ""), RememberedLogin.Keep(false, "tester01", "matkhau-12345", true));
        }

        [Test]
        public void Logging_in_forgets_the_remembered_account_when_unticked_or_when_it_is_another_account()
        {
            Assert.IsFalse(RememberedLogin.Forgets(remember: true, remembered: "tester01", username: " Tester01 "), "vẫn tài khoản đó, vẫn tick");
            Assert.IsTrue(RememberedLogin.Forgets(true, "tester01", "tester02"), "tài khoản khác: máy chỉ nhớ một tài khoản");
            Assert.IsTrue(RememberedLogin.Forgets(false, "tester01", "tester01"), "bỏ tick");
            Assert.IsTrue(RememberedLogin.Forgets(false, "tester01", "tester02"));
            Assert.IsFalse(RememberedLogin.Forgets(false, "", "tester01"), "chưa ghi nhớ ai");
            Assert.IsFalse(RememberedLogin.Forgets(true, null, "tester01"));
        }

        [Test]
        public void The_memory_store_keeps_one_token_per_account_ignoring_case()
        {
            var store = new MemoryLoginTokenStore();
            Assert.IsNull(store.Find("tester01"));
            Assert.IsNull(store.Save("Tester01", "aa"), "chưa giữ gì: không mã nào bị thay");
            Assert.IsNull(store.Save("tester02", "bb"), "mỗi tài khoản một chỗ: không đụng mã của tài khoản khác");
            Assert.AreEqual("aa", store.Find(" TESTER01 "));
            Assert.AreEqual(("tester01", "aa"), store.Save("tester01", "cc"), "mã trước của tài khoản bị thay: trả về để báo server xoá");
            Assert.IsNull(store.Save("tester01", "cc"), "ghi lại đúng mã đó: không có gì để xoá");
            Assert.AreEqual("cc", store.Find("tester01"));
            store.Remove("TESTER01");
            Assert.IsNull(store.Find("tester01"));
            Assert.AreEqual("bb", store.Find("tester02"));
            store.Remove(null);
            Assert.IsNull(store.Find(null));
        }

        [Test]
        public void Token_packets_carry_two_strings_or_one()
        {
            CollectionAssert.AreEqual(new byte[] { 0, 2, (byte)'a', (byte)'n', 0, 1, (byte)'t' }, LoginTokenMessages.Login("an", "t"));
            CollectionAssert.AreEqual(LoginTokenMessages.Login("an", "t"), LoginTokenMessages.Forget("an", "t"));
            CollectionAssert.AreEqual(new byte[] { 0, 0 }, LoginTokenMessages.Remember(null));
            Assert.AreEqual("t", LoginTokenMessages.Token(LoginTokenMessages.Token("t")));
            Assert.AreEqual("", LoginTokenMessages.Token(LoginTokenMessages.Token((string)null)));
            Assert.AreEqual(19, Opcodes.LoginTokenProtocol);
            Assert.GreaterOrEqual(Opcodes.MinServerProtocol, Opcodes.LoginTokenProtocol, "mọi server còn chơi được đều có mã ghi nhớ");
        }
    }
}
