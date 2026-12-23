using System;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Common;
using NUnit.Framework;

namespace Games.Tests
{
    public class AuthTests
    {
        static readonly DateTime Today = new DateTime(2026, 11, 29);

        static RegisterForm Form(string username = "tester_01", string password = "secret1", string confirm = null,
            string fullName = "Nguyễn Văn An", string email = "nguyenvanan@gmail.com", DateTime? birth = null) =>
            new RegisterForm
            {
                Username = username,
                Password = password,
                Confirm = confirm ?? password,
                FullName = fullName,
                Email = email,
                BirthDate = birth ?? new DateTime(2000, 1, 15),
            };

        static AuthResult Register(LocalAuthService auth, RegisterForm f) => auth.Register(f).GetAwaiter().GetResult();

        [Test]
        public void Register_then_login_with_the_right_password_only()
        {
            var store = new MemoryAccountStore();
            var auth = new LocalAuthService(store);
            AuthResult reg = Register(auth, Form("Tester_01", fullName: "  Nguyễn   Văn An "));
            Assert.IsTrue(reg.Ok, reg.Error);
            Assert.AreEqual("tester_01", reg.Session.Username);
            Assert.AreEqual("Nguyễn Văn An", reg.Session.FullName);
            AccountRecord saved = store.Find("tester_01");
            Assert.AreEqual("2000-01-15", saved.birthDate);
            Assert.AreEqual("nguyenvanan@gmail.com", saved.email);
            AuthResult login = auth.Login("tester_01", "secret1").GetAwaiter().GetResult();
            Assert.IsTrue(login.Ok);
            Assert.AreEqual("Nguyễn Văn An", login.Session.FullName);
            Assert.IsFalse(auth.Login("tester_01", "wrong!!").GetAwaiter().GetResult().Ok);
        }

        [Test]
        public void The_same_username_cannot_register_twice()
        {
            var auth = new LocalAuthService(new MemoryAccountStore());
            Assert.IsTrue(Register(auth, Form("abcdef")).Ok);
            Assert.IsFalse(Register(auth, Form("ABCDEF")).Ok);
        }

        [TestCase("abcde", "123456", "123456", "Nguyễn An", "nguyenvanan@gmail.com", "Tên tài khoản từ 6 đến 50 ký tự!")]
        [TestCase("có dấu ạ", "123456", "123456", "Nguyễn An", "nguyenvanan@gmail.com", "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!")]
        [TestCase("abcdef", "12345", "12345", "Nguyễn An", "nguyenvanan@gmail.com", "Mật khẩu từ 6 đến 50 ký tự!")]
        [TestCase("abcdef", "123456", "654321", "Nguyễn An", "nguyenvanan@gmail.com", "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!")]
        [TestCase("abcdef", "123456", "123456", "   ", "nguyenvanan@gmail.com", "Vui lòng nhập họ và tên!")]
        [TestCase("abcdef", "123456", "123456", "An", "nguyenvanan@gmail.com", "Họ và tên từ 3 đến 100 ký tự!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "  ", "Vui lòng nhập email!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "nguyenvanan@yahoo.com", "Chỉ nhận email Gmail (đuôi @gmail.com)!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "nguyenvanan@googlemail.com", "Chỉ nhận email Gmail (đuôi @gmail.com)!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "0385123456", "Chỉ nhận email Gmail (đuôi @gmail.com)!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "an@gmail.com", "Địa chỉ Gmail không hợp lệ!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "nguyen..an@gmail.com", "Địa chỉ Gmail không hợp lệ!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", ".nguyenan@gmail.com", "Địa chỉ Gmail không hợp lệ!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "nguyen_an@gmail.com", "Địa chỉ Gmail không hợp lệ!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "nguyen an@gmail.com", "Địa chỉ Gmail không hợp lệ!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "nguyenan\n@gmail.com", "Địa chỉ Gmail không hợp lệ!")]
        public void Bad_registrations_are_refused_with_the_game_message(string u, string p, string c, string name, string email, string message)
        {
            Assert.AreEqual(message, AccountErrorText.Of(AccountRules.CheckRegister(Form(u, p, c, name, email), Today)));
        }

        [TestCase("nguyenvanan@gmail.com")]
        [TestCase("  Nguyen.Van.An@GMAIL.com ")]
        [TestCase("an123456@gmail.com")]
        public void Gmail_addresses_are_accepted(string email)
        {
            Assert.AreEqual(AccountError.None, AccountRules.CheckEmail(email));
        }

        [Test]
        public void The_saved_email_is_trimmed_and_lower_case()
        {
            var store = new MemoryAccountStore();
            Assert.IsTrue(Register(new LocalAuthService(store), Form("tester_02", email: "  Nguyen.An99@Gmail.COM ")).Ok);
            Assert.AreEqual("nguyen.an99@gmail.com", store.Find("tester_02").email);
        }

        [Test]
        public void Relaxed_mode_lets_anything_through_for_ui_tests()
        {
            var auth = new LocalAuthService(new MemoryAccountStore()) { Relaxed = true };
            AuthResult reg = Register(auth, new RegisterForm());
            Assert.IsTrue(reg.Ok, reg.Error);
            StringAssert.StartsWith("thu_", reg.Session.Username);
            Assert.IsTrue(auth.Login("ab", "").GetAwaiter().GetResult().Ok);
            Assert.IsTrue(auth.Login("ab", "khac").GetAwaiter().GetResult().Ok);
            Session s = auth.Login("ab", "").GetAwaiter().GetResult().Session;
            var c = new CharacterRecord { name = "", serverId = "s1", element = 0 };
            Assert.IsNull(auth.CreateCharacter(s, c).GetAwaiter().GetResult());
            Assert.AreEqual("Nhân Vật Thử", c.name);
        }

        [Test]
        public void Lengths_follow_the_game()
        {
            Assert.AreEqual(AccountError.None, AccountRules.CheckUsername(new string('a', 50)));
            Assert.AreNotEqual(AccountError.None, AccountRules.CheckUsername(new string('a', 51)));
            Assert.AreEqual(AccountError.None, AccountRules.CheckPassword(new string('x', 50)));
            Assert.AreNotEqual(AccountError.None, AccountRules.CheckPassword(new string('x', 51)));
            Assert.AreEqual(AccountError.None, AccountRules.CheckFullName("Lê Ý"));
            Assert.AreEqual(AccountError.None, AccountRules.CheckFullName(new string('a', 100)));
            Assert.AreNotEqual(AccountError.None, AccountRules.CheckFullName(new string('a', 101)));
        }

        [Test]
        public void Birth_date_must_be_chosen_and_not_in_the_future()
        {
            Assert.AreEqual(AccountError.None, AccountRules.CheckBirthDate(Today, Today));
            Assert.AreNotEqual(AccountError.None, AccountRules.CheckBirthDate(null, Today));
            Assert.AreNotEqual(AccountError.None, AccountRules.CheckBirthDate(Today.AddDays(1), Today));
            Assert.AreNotEqual(AccountError.None, AccountRules.CheckBirthDate(new DateTime(1926, 1, 1), Today));
            Assert.AreEqual(AccountError.None, AccountRules.CheckBirthDate(new DateTime(1927, 1, 1), Today));
        }

        [Test]
        public void One_character_per_server()
        {
            var auth = new LocalAuthService(new MemoryAccountStore());
            Session s = Register(auth, Form("abcdef")).Session;
            Assert.IsNull(auth.CreateCharacter(s, new CharacterRecord { name = "HungVuong", serverId = "s1", element = 1 }).GetAwaiter().GetResult());
            Assert.IsNotNull(auth.CreateCharacter(s, new CharacterRecord { name = "LanAnh", serverId = "s1", element = 4 }).GetAwaiter().GetResult());
            Assert.AreEqual(1, auth.Characters(s).GetAwaiter().GetResult().Count);
        }

        [TestCase("", "Chưa nhập tên nhân vật")]
        [TestCase("Hung", "Tên nhân vật từ 5 đến 15 ký tự!")]
        [TestCase("TranHungDaoVuong1", "Tên nhân vật từ 5 đến 15 ký tự!")]
        [TestCase("Hung_Vuong", "Tên nhân vật chỉ gồm chữ không dấu (hoa, thường) và số!")]
        [TestCase("Hung Vuong", "Tên nhân vật chỉ gồm chữ không dấu (hoa, thường) và số!")]
        [TestCase("HùngVương", "Tên nhân vật chỉ gồm chữ không dấu (hoa, thường) và số!")]
        [TestCase("LyCongUan", null)]
        [TestCase("  Sapporo99  ", null)]
        public void Character_names_follow_the_game(string name, string message)
        {
            Assert.AreEqual(message, AccountErrorText.Of(AccountRules.CheckCharacterName(name)));
        }

        [Test]
        public void A_character_needs_one_of_the_three_elements()
        {
            var auth = new LocalAuthService(new MemoryAccountStore());
            Session s = Register(auth, Form("abcdef")).Session;
            Assert.AreEqual("Chưa chọn Hệ", auth.CreateCharacter(s, new CharacterRecord { name = "HungVuong", serverId = "s1", element = 3 }).GetAwaiter().GetResult());
            Assert.IsNull(auth.CreateCharacter(s, new CharacterRecord { name = "HungVuong", serverId = "s1", element = 2 }).GetAwaiter().GetResult());
        }

        [Test]
        public void The_creation_screen_has_six_rows_in_the_game_order()
        {
            var o = CharacterOptionSet.Default();
            CollectionAssert.AreEqual(new[] { "Giới Tính", "Khuôn Mặt", "Kiểu Tóc", "Màu Da", "Màu Tóc", "Hệ" }, CharacterOptionSpec.Titles);
            Assert.AreEqual("Nam", o.Get(CharacterOptionSet.Gender, 0).name);
            Assert.AreEqual("Nữ", o.Get(CharacterOptionSet.Gender, 1).name);
            Assert.AreEqual("Lôi", CharacterOptionSet.ElementName(2));
            Assert.AreEqual("Thủy", CharacterOptionSet.ElementName(4));
            Assert.IsNull(o.Check(new Appearance()));
            Assert.IsNotNull(o.Check(new Appearance { element = 3 }));
            for (int row = 0; row < CharacterOptionSet.Rows; row++) Assert.Greater(o.Count(row), 0);
        }

        static string[] Names(CharacterOptionSet o, int row, int gender) => o.Choices(row, gender).ConvertAll(c => c.name).ToArray();

        [Test]
        public void Options_are_the_s2c8_of_an_account_without_character()
        {
            var o = CharacterOptionSet.Default();
            int m = CharacterChoice.Male, f = CharacterChoice.Female;
            CollectionAssert.AreEqual(new[] { "Khôi Ngô", "Vui Vẻ", "Chất Phác", "Đa Nghi", "Kiên Định" }, Names(o, CharacterOptionSet.Face, m));
            CollectionAssert.AreEqual(new[] { "Dễ Thương", "Chất Phác", "Vui Vẻ", "Kiên Định", "Ngây Thơ" }, Names(o, CharacterOptionSet.Face, f));
            CollectionAssert.AreEqual(new[] { "Ngố", "Nhím", "Thư Sinh" }, Names(o, CharacterOptionSet.Hair, m));
            CollectionAssert.AreEqual(new[] { "Đuôi Gà", "Ngắn", "Búi" }, Names(o, CharacterOptionSet.Hair, f));
            CollectionAssert.AreEqual(new[] { 50100, 50400, 50500 }, o.Choices(CharacterOptionSet.Hair, m).ConvertAll(c => c.sheet));
            CollectionAssert.AreEqual(new[] { 60000, 60100, 60200, 60800, 60900 }, o.Choices(CharacterOptionSet.Face, f).ConvertAll(c => c.sheet));
            CollectionAssert.AreEqual(new[] { "Vàng", "Trắng", "Đen", "Tái", "Đỏ" }, Names(o, CharacterOptionSet.Skin, m));
            Assert.AreEqual(15, o.Count(CharacterOptionSet.HairColor));
            Assert.AreEqual(("Đen", 9), (o.Get(CharacterOptionSet.HairColor, 0).name, o.Get(CharacterOptionSet.HairColor, 0).palette.Length));
            Assert.AreEqual(("Bạc", 0xFFD1F9FFu), (o.Get(CharacterOptionSet.HairColor, 1).name, o.Get(CharacterOptionSet.HairColor, 1).palette[0]));
            Assert.AreEqual(("Tím", 0xFFB934B7u), (o.Get(CharacterOptionSet.HairColor, 14).name, o.Get(CharacterOptionSet.HairColor, 14).palette[0]));
            Assert.AreEqual(("Đỏ", 0xFFFF925Cu), (o.Get(CharacterOptionSet.Skin, 4).name, o.Get(CharacterOptionSet.Skin, 4).palette[0]));
            Assert.AreEqual(5, o.Get(CharacterOptionSet.Skin, 0).palette.Length, "Vàng giữ 5 màu gốc của da");
        }
    }
}
