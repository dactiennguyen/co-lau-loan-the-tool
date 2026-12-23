using Games.Core.Auth;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Mã ghi nhớ đăng nhập trong PlayerPrefs (games/README.md#ghi-nhớ-đăng-nhập): máy nhận mã thì xoá mật khẩu bản trước lưu, không bật
    /// Ghi nhớ đăng nhập thì không ghi gì, bỏ ghi nhớ thì xoá cả mã lẫn mật khẩu; mã không nằm ở dạng chữ thường.
    /// </summary>
    public class PrefsLoginTokensTests
    {
        const string Token = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";

        (bool on, string user, string password, string token) _old;

        [SetUp]
        public void KeepPrefs() => _old = (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword, AppPrefs.LoginToken);

        [TearDown]
        public void RestorePrefs() => (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword, AppPrefs.LoginToken) = _old;

        [Test]
        public void The_first_token_replaces_the_saved_password()
        {
            // Bản trước: ghi nhớ bằng mật khẩu.
            (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword, AppPrefs.LoginToken) = (true, "tester_01", "matkhau1", "");
            var store = new PrefsLoginTokens();
            Assert.IsNull(store.Find("tester_01"), "chưa có mã");
            var form = new RememberedLogin();
            Assert.AreEqual(("tester_01", "matkhau1"), form.Open("", AppPrefs.Remember, AppPrefs.LastUser, false, AppPrefs.LastPassword),
                "còn mật khẩu bản trước lưu: điền để đăng nhập một lần cuối");

            // Đăng nhập xong server cấp mã: mật khẩu đã lưu bị xoá hẳn.
            Assert.IsNull(store.Save("tester_01", Token), "máy chưa giữ mã nào: không có gì phải bỏ ở server");
            Assert.AreEqual(Token, AppPrefs.LoginToken);
            Assert.AreEqual("", AppPrefs.LastPassword);
            Assert.IsFalse(PlayerPrefs.HasKey(AppSpec.Prefs.LastPassword), "khoá mật khẩu cũ không còn");
            Assert.AreEqual(Token, store.Find(" TESTER_01 "), "tên không phân biệt hoa thường, khoảng trắng hai đầu");
            Assert.IsNull(store.Find("tester_02"), "chỉ ghi nhớ một tài khoản");
            Assert.IsNull(store.Find(""));

            string raw = PlayerPrefs.GetString(AppSpec.Prefs.LoginToken, "");
            Assert.IsNotEmpty(raw);
            StringAssert.DoesNotContain(Token, raw, "mã lưu đã mã hoá theo máy");

            // Lần mở app sau: ô Mật khẩu trống, đăng nhập bằng mã.
            Assert.AreEqual(("tester_01", ""), form.Open("", AppPrefs.Remember, AppPrefs.LastUser, store.Find(AppPrefs.LastUser) != null, AppPrefs.LastPassword));
            Assert.IsTrue(form.UseToken);
        }

        [Test]
        public void A_token_for_another_account_takes_over_the_remembered_one()
        {
            (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword, AppPrefs.LoginToken) = (true, "tester_01", "", Token);
            var store = new PrefsLoginTokens();
            Assert.AreEqual(("tester_01", Token), store.Save("tester_02", "ff" + Token.Substring(2)),
                "mã của tài khoản đang ghi nhớ bị ghi đè: trả về để báo server xoá");
            Assert.AreEqual("tester_02", AppPrefs.LastUser);
            Assert.IsNull(store.Find("tester_01"));
            Assert.AreEqual("ff" + Token.Substring(2), store.Find("tester_02"));
        }

        [Test]
        public void Without_remember_nothing_is_written()
        {
            (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword, AppPrefs.LoginToken) = (false, "tester_01", "", Token);
            var store = new PrefsLoginTokens();
            Assert.AreEqual(("tester_01", Token), store.Save("tester_01", "ff" + Token.Substring(2)), "mã cũ bị bỏ khỏi máy: trả về để báo server xoá");
            Assert.AreEqual("", AppPrefs.LoginToken, "không ghi nhớ: mã chỉ sống trong phiên, mã cũ trên máy cũng bỏ");
            Assert.IsFalse(PlayerPrefs.HasKey(AppSpec.Prefs.LoginToken));
            Assert.IsNull(store.Find("tester_01"));
        }

        [Test]
        public void Without_remember_a_token_for_another_account_drops_the_remembered_one()
        {
            (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword, AppPrefs.LoginToken) = (false, "tester_01", "", Token);
            var store = new PrefsLoginTokens();
            Assert.AreEqual(("tester_01", Token), store.Save("tester_02", "ff" + Token.Substring(2)),
                "mã của tài khoản khác đang ghi nhớ bị bỏ khỏi máy: trả về kèm đúng tài khoản của nó");
            Assert.IsFalse(PlayerPrefs.HasKey(AppSpec.Prefs.LoginToken));
            Assert.AreEqual("tester_01", AppPrefs.LastUser, "tên do màn Đăng nhập ghi sau");
            Assert.IsNull(store.Save("tester_02", Token), "không còn mã nào trên máy");
        }

        [Test]
        public void Remove_clears_only_the_remembered_account()
        {
            (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword, AppPrefs.LoginToken) = (true, "tester_01", "", Token);
            var store = new PrefsLoginTokens();
            store.Remove("tester_02");
            Assert.AreEqual(Token, store.Find("tester_01"));
            store.Remove("Tester_01");
            Assert.IsNull(store.Find("tester_01"));
            Assert.IsFalse(PlayerPrefs.HasKey(AppSpec.Prefs.LoginToken));
            Assert.AreEqual("tester_01", AppPrefs.LastUser, "tên vẫn điền sẵn, chỉ phải gõ lại mật khẩu");
        }

        [Test]
        public void Forget_clears_the_user_the_token_and_the_old_password()
        {
            (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword, AppPrefs.LoginToken) = (true, "tester_01", "matkhau1", Token);
            AppPrefs.Forget();
            Assert.IsFalse(AppPrefs.Remember);
            Assert.AreEqual(("", "", ""), (AppPrefs.LastUser, AppPrefs.LastPassword, AppPrefs.LoginToken));
            foreach (string key in new[] { AppSpec.Prefs.LastUser, AppSpec.Prefs.LastPassword, AppSpec.Prefs.LoginToken })
                Assert.IsFalse(PlayerPrefs.HasKey(key), key);
            Assert.IsNull(new PrefsLoginTokens().Find("tester_01"));
        }

        [Test]
        public void The_mask_of_a_remembered_account_is_not_a_password()
        {
            Assert.IsNotEmpty(LoginScreenSpec.RememberedMask);
            foreach (char c in LoginScreenSpec.RememberedMask) Assert.AreEqual('\u2022', c, "chỉ là dấu che, không phải ký tự gõ được của mật khẩu");
            string device = PrefsLoginTokens.DeviceId();
            Assert.IsTrue(device.Length == 0 || device.Length == 32, "mã máy đã băm như DeviceReport, hay rỗng khi không đọc được");
        }
    }
}
