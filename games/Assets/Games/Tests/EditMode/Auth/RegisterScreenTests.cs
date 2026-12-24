using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Màn Đăng ký: câu báo hiện bằng hộp thông báo giữa màn, ô sai luật báo ngay không gửi, ô mã luôn chữ hoa.</summary>
    public class RegisterScreenTests
    {
        sealed class FakeAuth : IAuthService
        {
            public readonly List<RegisterForm> Sent = new List<RegisterForm>();
            public string Error = "Mã xác nhận không đúng.";

            public Task<AuthResult> Register(RegisterForm form)
            {
                Sent.Add(form);
                return Task.FromResult(AuthResult.Fail(Error));
            }

            public Task<AuthResult> Login(string username, string password, uint captchaId = 0, string captcha = null) =>
                Task.FromResult(AuthResult.Fail(""));

            public Task<List<CharacterRecord>> Characters(Session session) => Task.FromResult(new List<CharacterRecord>());

            public Task<string> CreateCharacter(Session session, CharacterRecord character) => Task.FromResult<string>(null);
        }

        GameObject _canvas;
        RegisterScreen _screen;
        FakeAuth _auth;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu ảnh của bộ ảnh trong EditMode
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            // EditMode không chạy Awake: gắn tay phần của phiên mà màn đọc.
            GameApp app = _canvas.AddComponent<GameApp>();
            app.skipValidation = false;
            _auth = new FakeAuth();
            typeof(GameApp).GetProperty(nameof(GameApp.Services)).SetValue(app, new Services(null) { Auth = _auth });
            _screen = new RegisterScreen();
            _screen.Create(app, _canvas.transform);
            _screen.Root.gameObject.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            UiWait.Hide();
            if (_canvas != null) Object.DestroyImmediate(_canvas);
            LogAssert.ignoreFailingMessages = false;
        }

        T Get<T>(string name) where T : Component => _canvas.GetComponentsInChildren<T>(true).First(c => c.name == name);

        void Fill(string username)
        {
            Get<InputField>("Username").text = username;
            Get<InputField>("FullName").text = "Nguyen Van A";
            Get<InputField>("Password").text = "matkhau123";
            Get<InputField>("Confirm").text = "matkhau123";
            Get<Dropdown>("BirthYear").value = 30;
            Get<InputField>("Email").text = "tenban123@gmail.com";
            Get<Toggle>("Agree").isOn = true;
        }

        void Press() => Get<Button>("Register").onClick.Invoke();

        /// <summary>Chữ của dải báo giữa màn (như màn Đăng nhập); null khi không có.</summary>
        string NoticeText()
        {
            UiToast toast = _canvas.GetComponentsInChildren<UiToast>(true).LastOrDefault();
            Assert.IsNull(_canvas.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Notice"), "không dùng hộp Thông báo có nút Đóng");
            return toast == null ? null : toast.Text;
        }

        [Test]
        public void A_field_against_the_rules_shows_a_toast_and_sends_nothing()
        {
            Fill("ab");
            Press();
            StringAssert.Contains(AccountErrorText.Of(AccountError.UsernameLength), NoticeText());
            Assert.AreEqual(0, _auth.Sent.Count, "không gửi: server từ chối thì mã xác nhận vừa nhập cũng mất");
            Assert.IsNull(_canvas.GetComponentsInChildren<Text>(true).FirstOrDefault(t => t.name == "Message"), "không còn dòng báo dưới đáy khung");
        }

        [Test]
        public void Agreement_off_shows_a_toast()
        {
            Fill("tieulong99");
            Get<Toggle>("Agree").isOn = false;
            Press();
            StringAssert.Contains(L.T("auth.agreement.required"), NoticeText());
            Assert.AreEqual(0, _auth.Sent.Count);
        }

        [Test]
        public void A_refusal_from_the_server_shows_a_toast()
        {
            Fill("tieulong99");
            Press();
            Assert.AreEqual(1, _auth.Sent.Count);
            StringAssert.Contains(_auth.Error, NoticeText());
            Assert.IsTrue(Get<Button>("Register").interactable, "bấm lại được sau khi báo");
        }

        [Test]
        public void The_code_field_always_shows_capitals()
        {
            Assert.AreEqual("AB1CD", CaptchaRowView.Normalize("ab 1c-d"));
            Assert.AreEqual("", CaptchaRowView.Normalize(null));
            InputField code = Get<InputField>("Code");
            // Mỗi ký tự gõ, dán hay từ bàn phím điện thoại qua onValidateInput.
            Assert.AreEqual(new[] { 'K', '7', 'X', '\0', '\0' }, "k7x ?".Select(c => code.onValidateInput("", 0, c)).ToArray());
            Assert.IsTrue(code.shouldHideMobileInput, "ô nhập riêng của bàn phím điện thoại hiện chữ thường: ẩn");
        }
    }
}
