using Games.Core.Auth;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    public sealed partial class LoginScreen : UiScreen
    {
        InputField _username, _password;
        Toggle _remember, _agree;
        Button _submitButton;
        Text _message;
        /// <summary>Nút chữ đổi chế độ mạng; null khi bản này không có nút.</summary>
        Text _netMode;
        bool _busy;
        bool _usesArtwork;

        protected override void Build(RectTransform root)
        {
            var art = LoginArt.Load();
            if (art != null)
            {
                _usesArtwork = true;
                BuildArtwork(root, art);
                _netMode = NetModeSwitch.Build(root, App, () => _busy);
                Keyboard(Submit, _username, _password);
                return;
            }
            AuthChrome.Build(root, App);
            RectTransform panel = AuthChrome.Panel(root, L.T("login.title"), LoginScreenSpec.PanelSize, LoginScreenSpec.PanelOffset, LoginScreenSpec.Title);
            _username = AuthChrome.Input(panel, "Username", L.T("login.field.username"), false, AccountSpec.UsernameMax, LoginScreenSpec.Username);
            _password = AuthChrome.Input(panel, "Password", L.T("auth.field.password"), true, AccountSpec.PasswordMax, LoginScreenSpec.Password);
            _remember = UiKit.Toggle("Remember", panel, L.T("login.remember"), AppPrefs.Remember);
            UiKit.Place((RectTransform)_remember.transform, LoginScreenSpec.Remember);
            _message = Message(panel);
            UiKit.Place(_message.rectTransform, LoginScreenSpec.Message);
            _submitButton = AuthChrome.Button(panel, "Login", L.T("login.button.login"), Submit, AuthChrome.Orange, LoginScreenSpec.LoginButton);
            AuthChrome.Button(panel, "ToRegister", L.T("login.button.register"), () => App.Show<RegisterScreen>(), AuthChrome.Green, LoginScreenSpec.RegisterButton);
            _agree = AuthChrome.Agree(panel, LoginScreenSpec.AgreeBox, LoginScreenSpec.AgreeText, true);
            _netMode = NetModeSwitch.Build(root, App, () => _busy);
            Keyboard(Submit, _username, _password);
        }

        public override void OnShow()
        {
            NetModeSwitch.Refresh(_netMode, App);
            Tell(App.TakeNotice(out bool box), box);
            _password.text = "";
            if (AppPrefs.Remember)
            {
                if (string.IsNullOrEmpty(_username.text)) _username.text = AppPrefs.LastUser;
                // Ghi nhớ đăng nhập: điền cả mật khẩu đã lưu khi tên trong ô đúng là tài khoản đã ghi nhớ.
                if (_username.text == AppPrefs.LastUser) _password.text = AppPrefs.LastPassword;
            }
            Focus(string.IsNullOrEmpty(_username.text) ? _username : _password);
        }

        /// <summary>Vừa đăng ký xong (màn Đăng ký đóng về đây): điền tên tài khoản, chờ nhập mật khẩu để đăng nhập; tạo nhân vật
        /// sau khi đăng nhập.</summary>
        public void Registered(string username)
        {
            _username.text = username ?? "";
            _password.text = "";
            Say(_message, L.T("login.registered"), true);
            Focus(_password);
        }

        async void Submit()
        {
            if (_busy) return;
            if (!_agree.isOn && !App.skipValidation)
            {
                Say(_message, L.T("auth.agreement.required"));
                return;
            }
            _busy = true;
            SetBusy(true);
            Say(_message, "");
            bool failed = false;
            try
            {
                CrashReports.Step("login pressed");
                AuthResult r = await App.Auth.Login(_username.text, _password.text);
                if (!r.Ok)
                {
                    Tell(r.Error, false);
                    failed = true;
                    return;
                }
                AppPrefs.Remember = _remember.isOn;
                AppPrefs.LastUser = _remember.isOn ? r.Session.Username : "";
                AppPrefs.LastPassword = _remember.isOn ? _password.text : "";
                App.Session = r.Session;
                await App.EnterGame(); // vẫn bận tới khi vào game: không gửi Login hai lần, không đổi chế độ giữa chừng
            }
            finally
            {
                _busy = false;
                SetBusy(false);
                // Sau SetBusy(false): ô còn khoá (không tương tác được) thì không nhận con trỏ.
                if (failed) Focus(_password);
            }
        }

        /// <summary>
        /// Báo lỗi: dòng chữ đỏ dưới ô nhập; câu server đẩy ra (<paramref name="box"/>) hay câu dài quá dòng (tài khoản bị khoá
        /// kèm lý do tới 200 ký tự) thì hộp thông báo (<see cref="UiKit.Notice"/>).
        /// </summary>
        void Tell(string text, bool box)
        {
            Say(_message, text ?? "");
            if (string.IsNullOrEmpty(text) || !box && Fits(_message)) return;
            Say(_message, "");
            Notice(text);
        }

        /// <summary>Chữ đang có vừa khung của dòng (không tràn xuống dưới).</summary>
        static bool Fits(Text t) => t.preferredHeight <= t.rectTransform.rect.height + 0.5f;

        /// <summary>Bận: hộp chờ "Đang đăng nhập..." tới khi có trả lời hay đã vào game. Game gốc để hộp không chữ, chỉ vòng quay
        /// (docs/app/loading-screen.md#bấm-đăng-nhập); bản làm lại thêm chữ theo chủ game.</summary>
        void SetBusy(bool on)
        {
            _submitButton.interactable = !on;
            _username.interactable = _password.interactable = !on;
            if (on) UiWait.Show(Root, L.T("login.busy"));
            else UiWait.Hide();
        }

        new void Say(Text target, string text, bool ok = false)
        {
            if (!_usesArtwork) { base.Say(target, text, ok); return; }
            base.Say(target, "", ok);
            if (!string.IsNullOrEmpty(text)) Toast(text);
        }
    }
}
