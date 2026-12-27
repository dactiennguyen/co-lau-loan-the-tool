using System.Collections.Generic;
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
        RectTransform _panel;
        Vector2 _panelSize, _panelOffset;
        CaptchaRowView _captchaRow;
        ICaptchaField _captcha;
        /// <summary>Thông báo trang quản trị đặt (game-server/docs/rules/login-notice.md) và hộp đang hiện nó.</summary>
        LoginNoticeBoard _notices;
        GameObject _noticeBox;
        /// <summary>App nguy hiểm (game-server/docs/rules/package-guard.md): cảnh báo đang có, hộp đang hiện nó, cảnh báo đã bấm OK (cùng lời
        /// thì không hiện lại khi quét lại).</summary>
        PackageGuard _packages;
        GameObject _packageBox;
        PackageWarning _packageSeen;
        /// <summary>Các phần dưới ô Mật khẩu kèm chỗ gốc: có hàng mã thì lùi xuống <see cref="LoginScreenSpec.Captcha.Shift"/>.</summary>
        readonly List<(RectTransform node, Vector2 home)> _belowCaptcha = new List<(RectTransform, Vector2)>();
        bool _captchaLaid;
        /// <summary>Máy đã ghi nhớ tài khoản thì bấm Đăng nhập gửi mã ghi nhớ thay mật khẩu (games/README.md#ghi-nhớ-đăng-nhập).</summary>
        readonly RememberedLogin _remembered = new RememberedLogin();
        /// <summary>Đang tự điền hai ô lúc mở màn: không tính là người chơi gõ.</summary>
        bool _filling;

        /// <summary>Ảnh mẫu (UiMock) đặt trước khi dựng: dùng bản không ảnh (<see cref="AuthChrome"/>) dù asset GameLogin có.</summary>
        internal bool Plain;

        protected override void Build(RectTransform root)
        {
            var art = Plain ? null : LoginArt.Load();
            if (art != null)
            {
                _usesArtwork = true;
                BuildArtwork(root, art);
                _netMode = NetModeSwitch.Build(root, App, () => _busy);
                Keyboard(Submit, _username, _password);
                WatchTyping();
                return;
            }
            AuthChrome.Build(root, App, Forgotten);
            RectTransform panel = _panel = AuthChrome.Panel(root, L.T("login.title"), LoginScreenSpec.PanelSize, LoginScreenSpec.PanelOffset, LoginScreenSpec.Title);
            _username = AuthChrome.Input(panel, "Username", L.T("login.field.username"), false, AccountSpec.UsernameMax, LoginScreenSpec.Username);
            _password = AuthChrome.Input(panel, "Password", L.T("auth.field.password"), true, AccountSpec.PasswordMax, LoginScreenSpec.Password);
            _remember = UiKit.Toggle("Remember", panel, L.T("login.remember"), AppPrefs.Remember);
            UiKit.Place((RectTransform)_remember.transform, LoginScreenSpec.Remember);
            _message = Message(panel);
            UiKit.Place(_message.rectTransform, LoginScreenSpec.Message);
            _submitButton = AuthChrome.Button(panel, "Login", L.T("login.button.login"), Submit, AuthChrome.Orange, LoginScreenSpec.LoginButton);
            Button register = AuthChrome.Button(panel, "ToRegister", L.T("login.button.register"), () => App.Show<RegisterScreen>(), AuthChrome.Green, LoginScreenSpec.RegisterButton);
            _agree = AuthChrome.Agree(panel, LoginScreenSpec.AgreeBox, LoginScreenSpec.AgreeText, true);
            BuildPlainCaptcha(panel);
            BelowCaptcha(_remember, _message, _submitButton, register, _agree);
            _netMode = NetModeSwitch.Build(root, App, () => _busy);
            Keyboard(Submit, _username, _password);
            WatchTyping();
        }

        /// <summary>Đăng nhập trên server khi nó đang là dịch vụ đăng nhập của app; null ở chế độ Offline hay khi app dùng dịch vụ khác
        /// (ảnh mẫu).</summary>
        RemoteAuthService Remote => ReferenceEquals(App.Auth, App.Services.RemoteAuth) ? App.Services.RemoteAuth : null;

        /// <summary>Người chơi sửa ô tên hay ô mật khẩu là thôi dùng mã ghi nhớ: bấm Đăng nhập gửi mật khẩu gõ trong ô.</summary>
        void WatchTyping()
        {
            _username.onValueChanged.AddListener(_ => Typed());
            _password.onValueChanged.AddListener(_ => Typed());
        }

        void Typed()
        {
            if (_filling || !_remembered.UseToken) return;
            _remembered.Typed();
            ShowRemembered();
        }

        /// <summary>Chữ gợi ý của ô Mật khẩu: máy đang ghi nhớ tài khoản thì là dấu che (không phải gõ lại), không thì chữ thường.</summary>
        void ShowRemembered() =>
            ((Text)_password.placeholder).text = _remembered.UseToken ? LoginScreenSpec.RememberedMask : L.T("auth.field.password");

        /// <summary>Điền ô Mật khẩu mà không tính là người chơi gõ (không rời chế độ mã ghi nhớ).</summary>
        void FillPassword(string password)
        {
            _filling = true;
            _password.text = password ?? "";
            _filling = false;
        }

        /// <summary>Dữ liệu ghi nhớ trên máy vừa bị xoá (nút "Xóa dữ liệu"): hai ô trống, thôi dùng mã ghi nhớ, ô Mật khẩu về chữ gợi ý
        /// thường.</summary>
        void Forgotten()
        {
            _username.text = _password.text = "";
            _remembered.Typed();
            ShowRemembered();
        }

        /// <summary>Ô mã xác nhận đang hiện mà chưa nhập: báo, trả true. Hỏi cả khi đăng nhập bằng mã ghi nhớ máy: server hỏi mã như với
        /// mật khẩu, chỉ lần tự nối lại kèm vé mới không cần (docs/rules/register-guard.md#mã-xác-nhận-khi-đăng-nhập).</summary>
        bool CaptchaMissing(uint captchaId, string captcha)
        {
            if (captchaId == 0 || captcha.Length > 0 || App.skipValidation) return false;
            Say(_message, L.T("register.error.captcha_empty"));
            return true;
        }

        /// <summary>Hàng mã xác nhận của bản không ảnh: ô nhập và nút của bộ dựng chung, ảnh trên nền trắng.</summary>
        void BuildPlainCaptcha(RectTransform panel)
        {
            Rect row = LoginScreenSpec.Captcha.Row;
            RectTransform node = UiKit.Place(UiKit.Node("Captcha", panel), row);
            InputField input = AuthChrome.Input(node, "Code", L.T("register.field.captcha"), false, 0, Rect.zero);
            Image frame = UiKit.Image("Picture", node, Color.white, UiKit.Rounded);
            Button refresh = AuthChrome.Button(node, "Refresh", L.T("register.button.captcha_refresh"), RefreshCaptcha, AuthChrome.Blue, new Rect(0, 0, 0, row.height));
            refresh.GetComponentInChildren<Text>().fontSize = LoginScreenSpec.Captcha.RefreshFont;
            _captchaRow = new CaptchaRowView(node, input, frame, refresh, CaptchaGeo(row.size), nameof(LoginScreen));
        }

        static CaptchaRowGeo CaptchaGeo(Vector2 row) => new CaptchaRowGeo(row, LoginScreenSpec.Captcha.PictureHeight, LoginScreenSpec.Captcha.FramePad,
            LoginScreenSpec.Captcha.Gap, LoginScreenSpec.Captcha.RefreshWidth, LoginScreenSpec.Captcha.MaxPictureWidth);

        /// <summary>Ghi chỗ gốc của các phần nằm dưới hàng mã và của khung, rồi ẩn hàng mã.</summary>
        void BelowCaptcha(params Component[] parts)
        {
            foreach (Component part in parts)
            {
                var node = (RectTransform)part.transform;
                _belowCaptcha.Add((node, node.anchoredPosition));
            }
            _panelSize = _panel.sizeDelta;
            _panelOffset = _panel.anchoredPosition;
            _captchaRow.Show(null);
        }

        void RefreshCaptcha() => _captcha?.Refresh();

        void OnCaptcha(CaptchaImage image) => ShowCaptcha(image);

        /// <summary>Ảnh mới thì thay ảnh, xoá ô nhập và hiện hàng mã; null (hay mã 0) thì ẩn hàng, kéo mọi thứ về chỗ cũ.</summary>
        void ShowCaptcha(CaptchaImage image)
        {
            _captchaRow.Show(image);
            bool shown = _captchaRow.Shown;
            if (shown) Keyboard(Submit, _username, _password, _captchaRow.Input);
            else Keyboard(Submit, _username, _password);
            if (shown == _captchaLaid) return;
            _captchaLaid = shown;
            var shift = new Vector2(0, shown ? LoginScreenSpec.Captcha.Shift : 0);
            _panel.sizeDelta = _panelSize + shift;
            _panel.anchoredPosition = _panelOffset - shift / 2;
            foreach ((RectTransform node, Vector2 home) in _belowCaptcha) node.anchoredPosition = home - shift;
            if (!_usesArtwork) UiKit.Place(_message.rectTransform, shown ? LoginScreenSpec.Captcha.PlainMessage : LoginScreenSpec.Message);
        }

        public override void OnShow()
        {
            _captcha = App.Services.LoginCaptcha;
            if (_captcha != null)
            {
                _captcha.Open();
                _captcha.Changed += OnCaptcha;
            }
            // Ảnh đã có sẵn lúc mở màn (của lần tự nối lại vừa bị chặn vì mã) thì hiện luôn; ảnh xin lúc mở tới sau qua OnCaptcha.
            ShowCaptcha(_captcha?.Current);
            NetModeSwitch.Refresh(_netMode, App);
            Tell(App.TakeNotice(out bool box), box);
            // App nguy hiểm: danh sách tới ngay sau Welcome, trước Thông báo; hộp cảnh báo hiện trước, Thông báo chờ tới khi đóng nó.
            _packages = App.Services.Packages;
            if (_packages != null) _packages.Changed += ShowPackageWarning;
            ShowPackageWarning();
            // Thông báo của trang quản trị: server gửi ngay sau Welcome, nên thường đã tới trước khi màn mở; tới sau thì hiện lúc tới.
            _notices = App.Services.LoginNotice;
            if (_notices != null)
            {
                _notices.Arrived += ShowLoginNotice;
                ShowLoginNotice();
            }
            // Ghi nhớ đăng nhập: máy có mã ghi nhớ của tài khoản thì ô Mật khẩu trống với dấu che; chỉ còn mật khẩu bản trước lưu thì điền
            // nó để đăng nhập một lần cuối (lần đó server cấp mã, mật khẩu đã lưu bị xoá). Server đang nối chưa có mã ghi nhớ (giao thức
            // cũ hơn 19) thì như bản trước: không dùng mã (mã để nguyên trên máy), điền mật khẩu đã lưu nếu có. Chưa nối xong thì chưa
            // biết: Submit xét lại khi kết nối đã mở.
            bool remember = AppPrefs.Remember;
            string lastUser = AppPrefs.LastUser;
            RemoteAuthService remote = Remote;
            bool hasToken = remember && remote != null && remote.Remembers(lastUser) && !remote.OlderServer;
            _filling = true;
            (_username.text, _password.text) = _remembered.Open(_username.text, remember, lastUser, hasToken,
                remember && !hasToken ? AppPrefs.LastPassword : "");
            _filling = false;
            ShowRemembered();
            Focus(string.IsNullOrEmpty(_username.text) ? _username : _password);
        }

        public override void OnHide()
        {
            if (_notices != null) _notices.Arrived -= ShowLoginNotice;
            _notices = null;
            if (_noticeBox != null) Object.Destroy(_noticeBox);
            _noticeBox = null;
            if (_packages != null) _packages.Changed -= ShowPackageWarning;
            _packages = null;
            if (_packageBox != null) Object.Destroy(_packageBox);
            _packageBox = null;
            if (_captcha != null)
            {
                _captcha.Changed -= OnCaptcha;
                _captcha.Close();
                _captcha = null;
            }
            ShowCaptcha(null);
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
            // Máy có app của nhóm không cho vào: hộp cảnh báo (không nút) che màn; phím Enter vẫn tới đây thì hiện lại hộp, không gửi.
            if (_packages != null && _packages.Blocked)
            {
                ShowPackageWarning();
                return;
            }
            if (!_agree.isOn && !App.skipValidation)
            {
                Say(_message, L.T("auth.agreement.required"));
                return;
            }
            RemoteAuthService remote = Remote;
            bool byToken = _remembered.UseToken && remote != null;
            uint captchaId = _captchaRow.Id;
            string captcha = _captchaRow.Answer;
            if (CaptchaMissing(captchaId, captcha))
            {
                Focus(_captchaRow.Input);
                return;
            }
            _busy = true;
            SetBusy(true);
            Say(_message, "");
            bool failed = false, captchaNeeded = false, entered = false;
            bool rememberBefore = AppPrefs.Remember;
            try
            {
                CrashReports.Step("login pressed");
                string username = _username.text, password = _password.text;
                bool remember = _remember.isOn;
                // Mật khẩu bản trước lưu cho tài khoản đang ghi nhớ (đọc trước khi ô tick được ghi xuống).
                string savedPassword = byToken ? AppPrefs.LastPassword : "";
                // Đặt trước khi gửi: mã ghi nhớ server cấp trong lúc đăng nhập có được ghi ra máy hay không là theo ô tick này.
                AppPrefs.Remember = remember;
                AuthResult r = byToken ? await remote.LoginRemembered(username, captchaId, captcha) : await App.Auth.Login(username, password, captchaId, captcha);
                if (byToken && !r.Ok && r.PasswordNeeded && remote.OlderServer)
                {
                    // Lúc mở màn chưa nối xong nên đã hiện dấu che, giờ mới biết server chưa có mã ghi nhớ: quay về mật khẩu như bản
                    // trước, mã trên máy để nguyên. Còn mật khẩu đã lưu thì điền và gửi luôn; không thì r mang câu "Hãy nhập mật khẩu".
                    byToken = false;
                    _remembered.Typed();
                    ShowRemembered();
                    if (savedPassword.Length > 0)
                    {
                        password = savedPassword;
                        FillPassword(password);
                        if (CaptchaMissing(captchaId, captcha))
                        {
                            failed = captchaNeeded = true;
                            return;
                        }
                        r = await App.Auth.Login(username, password, captchaId, captcha);
                    }
                }
                if (r.Verify != null) r = await VerifyEmail(r, username, password, byToken);
                if (r == null) return; // đóng hộp xác minh: ở lại màn Đăng nhập
                if (!r.Ok)
                {
                    // Mã ghi nhớ không còn dùng được: bỏ dấu che, chờ gõ mật khẩu.
                    if (r.PasswordNeeded)
                    {
                        _remembered.Typed();
                        ShowRemembered();
                    }
                    Tell(r.Error, false);
                    failed = true;
                    captchaNeeded = r.Captcha;
                    return;
                }
                entered = true;
                // Bỏ tick Ghi nhớ đăng nhập: máy thôi giữ mã (phiên này còn dùng nó để tự nối lại, hết phiên thì bỏ ở server). Vừa đăng
                // nhập tài khoản khác với tài khoản đang ghi nhớ: mã của tài khoản cũ bỏ ở máy và ở server trước khi tên mới ghi đè.
                string remembered = AppPrefs.LastUser;
                if (RememberedLogin.Forgets(remember, remembered, r.Session.Username)) remote?.StopRemembering(remembered);
                // Server có mã ghi nhớ (giao thức của lần đăng nhập này từ 19) thì không ghi mật khẩu ra máy, có được cấp mã hay không.
                (AppPrefs.LastUser, AppPrefs.LastPassword) = RememberedLogin.Keep(remember, r.Session.Username, password, remote != null && remote.TokenServer);
                // Màn này được giữ lại sau khi vào game: không để mật khẩu vừa gõ (hay vừa điền) nằm trong ô.
                FillPassword("");
                App.Session = r.Session;
                await App.EnterGame(); // vẫn bận tới khi vào game: không gửi Login hai lần, không đổi chế độ giữa chừng
            }
            finally
            {
                // Chưa đăng nhập được thì ô tick chưa có hiệu lực, như trước.
                if (!entered) AppPrefs.Remember = rememberBefore;
                _busy = false;
                SetBusy(false);
                // Sau SetBusy(false): ô còn khoá (không tương tác được) thì không nhận con trỏ.
                if (failed) Focus(captchaNeeded && _captchaRow.Shown ? _captchaRow.Input : _password);
            }
        }

        /// <summary>
        /// Server hỏi xác minh Gmail (<see cref="EmailVerifyDialog"/>): hiện hộp, xong thì đăng nhập lại bằng đúng tài khoản vừa gõ (hay
        /// bằng mã ghi nhớ, khi lần đầu là <paramref name="byToken"/>). Chỉ nhắc mà chọn Để sau thì vào luôn bằng lần đăng nhập vừa rồi (rớt
        /// mạng trong lúc chờ thì đăng nhập lại). Trả null khi bắt buộc mà đóng hộp.
        /// </summary>
        async System.Threading.Tasks.Task<AuthResult> VerifyEmail(AuthResult first, string username, string password, bool byToken)
        {
            RemoteAuthService auth = App.Services.RemoteAuth;
            if (auth == null) return first;
            UiWait.Hide();
            bool verified = await EmailVerifyDialog.Open(Root, first.Verify, auth.SendVerifyCode, auth.ConfirmVerifyCode).Result;
            // Hộp đã đóng (xong, Để sau, hay bỏ): lớp đăng nhập thôi giữ tài khoản, mật khẩu của lần đang chờ xác minh.
            auth.EndVerify();
            if (!verified && !first.Ok) return null;
            UiWait.Show(Root, L.T("login.busy"));
            if (!verified && auth.Connected) return first;
            // Mã vừa dùng đã hết: đăng nhập lại kèm vé server gửi ở lần vừa rồi (mã ghi nhớ hay mật khẩu đúng).
            return byToken ? await auth.LoginRemembered(username, withTicket: true) : await auth.LoginWithTicket(username, password);
        }

        /// <summary>Hộp thông báo của trang quản trị (một lần cho mỗi nội dung mỗi lần mở app, <see cref="LoginNoticeBoard"/>); tiêu đề
        /// trống thì hộp ghi "Thông báo".</summary>
        void ShowLoginNotice()
        {
            if (_packageBox != null) return;
            LoginNoticeText notice = _notices?.Take();
            if (notice == null) return;
            if (_noticeBox != null) Object.Destroy(_noticeBox);
            _noticeBox = UiKit.Notice(Root, notice.Text, title: notice.Title);
        }

        /// <summary>
        /// Hộp cảnh báo App nguy hiểm (<see cref="PackageGuard"/>): lời nhắn của các nhóm khớp. Mọi nhóm khớp cho vào game: nút OK, bấm
        /// xong thì tới Thông báo; cùng cảnh báo đã bấm OK thì quét lại không hiện nữa. Có nhóm không cho vào: không nút, không đóng được,
        /// chỉ mất khi quét lại (quay lại game sau khi gỡ app) không còn nhóm đó.
        /// </summary>
        void ShowPackageWarning()
        {
            PackageWarning warning = _packages?.Current;
            if (warning == null || (!warning.Blocked && warning.SameAs(_packageSeen)))
            {
                ClosePackageBox();
                return;
            }
            if (_packageBox != null && _packageBox.name == PackageBoxName(warning)) return;
            if (_packageBox != null) Object.Destroy(_packageBox);
            string title = L.T("login.package.title");
            if (warning.Blocked)
            {
                string text = warning.Messages.Count > 0 ? warning.Text + "\n\n" + L.T("login.package.blocked") : L.T("login.package.blocked");
                _packageBox = UiKit.Notice(Root, text, title: title, closable: false);
            }
            else
            {
                _packageBox = UiKit.Notice(Root, warning.Text, L.T("login.package.ok"), () =>
                {
                    _packageBox = null;
                    _packageSeen = warning;
                    ShowLoginNotice();
                }, title: title);
            }
            _packageBox.name = PackageBoxName(warning);
        }

        /// <summary>Tên đối tượng của hộp theo nội dung: cùng cảnh báo thì không dựng lại hộp.</summary>
        static string PackageBoxName(PackageWarning w) => "PackageWarning" + (w.Blocked ? "!" : "") + w.Text.GetHashCode();

        void ClosePackageBox()
        {
            if (_packageBox == null) return;
            Object.Destroy(_packageBox);
            _packageBox = null;
            ShowLoginNotice();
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
            _username.interactable = _password.interactable = _captchaRow.Input.interactable = _captchaRow.Refresh.interactable = !on;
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
