using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Text;

namespace Games.Core.Auth
{
    /// <summary>
    /// Đăng ký, đăng nhập, vào game, tạo nhân vật trên game server (bước 1 của docs/remake/client-server-plan.md). Server
    /// kiểm mọi luật (AccountRules bên client chỉ để báo sớm ở chế độ Offline) và trả câu báo lỗi hiện thẳng trên form.
    /// <list type="bullet">
    /// <item><see cref="Register"/>, <see cref="Login"/>: tự nối server nếu chưa nối hoặc đã rớt.</item>
    /// <item><see cref="Characters"/>: gửi EnterGame. Có nhân vật thì server vào game luôn và gửi CharacterInfo, Map…
    /// (các gói sau CharacterInfo do bản đồ, túi đồ… nhận ở các bước sau). Mỗi tài khoản một nhân vật.</item>
    /// <item><see cref="CreateCharacter"/>: gửi CreateCharacter; xong thì gọi <see cref="Characters"/> để vào game.</item>
    /// </list>
    /// Lỗi mạng ở <see cref="Characters"/> ném <see cref="IOException"/> với câu báo cho người chơi.
    /// <para>Ghi nhớ máy (games/README.md#ghi-nhớ-đăng-nhập, game-server/docs/rules/remember.md): server giao thức 19 trở lên và có
    /// <see cref="ILoginTokenStore"/> thì ngay sau lần đăng nhập đúng mật khẩu, lớp này xin một mã ghi nhớ riêng của máy (RememberDevice);
    /// có mã là <b>bỏ mật khẩu khỏi bộ nhớ</b>: <see cref="Relogin"/> khi tự nối lại và <see cref="LoginRemembered"/> ở màn Đăng nhập gửi
    /// LoginToken (tên và mã). Server từ chối mã (đã thu hồi, hết hạn) thì mã bị xoá và kết quả có <see cref="AuthResult.PasswordNeeded"/>:
    /// người chơi gõ lại mật khẩu. Mã không ghi log; ghi ra máy hay không là việc của <see cref="ILoginTokenStore"/>.</para>
    /// <para>Chưa có mã (server cũ hơn, không có nơi giữ mã, hay server không cấp): như trước, tài khoản và mật khẩu của lần đăng nhập
    /// được giữ trong bộ nhớ của phiên để <see cref="Relogin"/> (games/README.md#kết-nối-lại); không ghi log, <see cref="ForgetLogin"/> khi
    /// hết phiên. Ghi mật khẩu ra máy hay không là việc của màn Đăng nhập, theo <see cref="TokenServer"/>.</para>
    /// <para>Mã xác nhận khi đăng nhập (game-server/docs/rules/register-guard.md): <see cref="Login"/> và <see cref="LoginRemembered"/> kèm
    /// mã và đáp án của ô mã. Vé đăng nhập server cấp ở lần vào được trước đó của tài khoản ấy (LoginTicket; giữ trong bộ nhớ của lần chạy
    /// app, không ghi ra đâu, không ghi log, còn nguyên sau <see cref="ForgetLogin"/>) chỉ dùng khi tự nối lại (<see cref="Relogin"/>), khi
    /// đăng nhập lại sau hộp xác minh Gmail, và cho lần đăng nhập đầu ngay sau khi đăng ký; người chơi bấm Đăng nhập (kể cả bằng mã ghi nhớ
    /// máy, kể cả sau khi đăng xuất) thì nhập mã như thường. Server chặn vì mã thì kết quả có <see cref="AuthResult.Captcha"/> và
    /// <see cref="LoginCaptcha"/> đã có ảnh cho màn Đăng nhập.</para>
    /// </summary>
    public sealed class RemoteAuthService : IAuthService
    {
        readonly NetClient _net;
        readonly string _serverId;
        readonly ILoginTokenStore? _tokens;
        /// <summary>Tài khoản của phiên, và mật khẩu của nó khi phiên chưa có mã ghi nhớ (server cũ hơn giao thức 19, hay server không
        /// cấp mã); có mã thì <see cref="_loginPassword"/> là null.</summary>
        string? _loginUser, _loginPassword;
        /// <summary>Mã ghi nhớ của phiên và tài khoản của nó (cả khi máy không ghi nhớ: mã khi đó chỉ nằm ở đây).</summary>
        string? _token, _tokenUser;
        /// <summary>Gói S2C LoginToken gần nhất kể từ lần gửi đang chờ; rỗng là server bảo xoá mã.</summary>
        string? _tokenReply;
        /// <summary>EmailVerify của lần đăng nhập đang chạy, và tài khoản, mật khẩu của lần đăng nhập bị giữ lại vì phải xác minh (nối lại
        /// khi rớt mạng giữa chừng); chỉ giữ trong lúc hộp xác minh còn mở, <see cref="EndVerify"/> hay đăng nhập được là xoá.
        /// <see cref="_verifyByToken"/>: lần đó đăng nhập bằng mã ghi nhớ, không có mật khẩu.</summary>
        EmailVerifyAsk? _ask;
        string _verifyUser = "", _verifyPassword = "";
        bool _verifyByToken;
        /// <summary>Vé đăng nhập gần nhất và tài khoản của nó; <see cref="_ticketArrived"/>: vé vừa tới, chờ kết quả của lần đang gửi.</summary>
        string? _ticket, _ticketUser, _ticketArrived;
        /// <summary>Vé đang giữ tới từ lần Đăng ký được: lần đăng nhập bằng tay đầu tiên của tài khoản đó dùng được vé (khỏi nhập mã lần
        /// nữa ngay sau khi đăng ký). Đăng nhập được là hết.</summary>
        bool _ticketFromRegister;

        /// <param name="tokens">nơi giữ mã ghi nhớ của máy; null: không dùng mã ghi nhớ, giữ mật khẩu trong bộ nhớ của phiên như với server
        /// cũ.</param>
        public RemoteAuthService(NetClient net, string serverId, ILoginTokenStore? tokens = null)
        {
            _net = net ?? throw new ArgumentNullException(nameof(net));
            _serverId = serverId ?? "";
            _tokens = tokens;
            _net.Router.On(Opcodes.S2C.EmailVerify, f => _ask = EmailVerifyAsk.Read(f.Payload));
            _net.Router.On(Opcodes.S2C.LoginTicket, f => _ticketArrived = CaptchaMessages.Ticket(f.Payload));
            _net.Router.On(Opcodes.S2C.LoginToken, f => _tokenReply = LoginTokenMessages.Token(f.Payload));
            RegisterCaptcha = new RemoteCaptcha(net, CaptchaPurpose.Register);
            LoginCaptcha = new RemoteCaptcha(net, CaptchaPurpose.Login);
        }

        /// <summary>Ô mã xác nhận của màn Đăng ký trên kết nối này.</summary>
        public RemoteCaptcha RegisterCaptcha { get; }

        /// <summary>Ô mã xác nhận của màn Đăng nhập trên kết nối này.</summary>
        public RemoteCaptcha LoginCaptcha { get; }

        /// <summary>Kết nối mở chưa lâu hơn chừng này mili giây thì RegisterGuard server gửi liền sau Welcome có thể còn chưa tới
        /// (<see cref="CaptchaAfterRefusal"/>).</summary>
        public int WelcomeGuardMs { get; set; } = 3000;

        /// <summary>Khối nhân vật lúc vào game gần nhất (null khi chưa vào).</summary>
        public CharacterBlock? Entered { get; private set; }

        public bool Connected => _net.Connected;

        /// <summary>Mã máy đã băm gửi kèm RememberDevice (<c>DeviceMachine.HashId</c>), để server thay mã cũ của cùng máy; rỗng khi không
        /// đọc được.</summary>
        public string DeviceId { get; set; } = "";

        /// <summary>Kết nối đang mở dùng được mã ghi nhớ: có nơi giữ mã và server chào bằng giao thức có các gói đó.</summary>
        bool TokensOn => _tokens != null && _net.Connected && _net.ServerVersion >= Opcodes.LoginTokenProtocol;

        /// <summary>
        /// Kết nối đang mở chào bằng giao thức chưa có mã ghi nhớ: không gói ghi nhớ máy nào dùng được, màn Đăng nhập hỏi mật khẩu như
        /// bản trước và mã máy đang giữ để nguyên chờ server lên lại. False khi chưa nối (chưa biết).
        /// </summary>
        public bool OlderServer => _net.Connected && _net.ServerVersion < Opcodes.LoginTokenProtocol;

        /// <summary>
        /// Lần đăng nhập được gần nhất chạy trên kết nối chào bằng giao thức có mã ghi nhớ. Khi đó máy không bao giờ ghi mật khẩu ra đĩa,
        /// kể cả khi server không cấp mã (mật khẩu chỉ ở trong bộ nhớ của phiên); chỉ với server cũ hơn mới ghi như bản trước.
        /// </summary>
        public bool TokenServer { get; private set; }

        /// <summary>Đã có tài khoản và mã ghi nhớ (hay mật khẩu, khi phiên chưa có mã) của phiên này để <see cref="Relogin"/>.</summary>
        public bool CanRelogin => _loginUser != null && (_loginPassword != null || SessionToken(_loginUser) != null);

        /// <summary>Phiên đang chơi tự nối lại bằng mã ghi nhớ, không giữ mật khẩu.</summary>
        public bool UsesToken => _loginUser != null && SessionToken(_loginUser) != null;

        /// <summary>Máy đang giữ mã ghi nhớ của tài khoản này: màn Đăng nhập đăng nhập được bằng <see cref="LoginRemembered"/>, không cần
        /// mật khẩu.</summary>
        public bool Remembers(string? username) => AccountRules.Normalize(username).Length > 0 && TokenFor(username) != null;

        public Task<AuthResult> Register(RegisterForm form)
        {
            byte[] payload = AuthMessages.Register(form.Username, form.Password, form.Confirm, form.FullName, form.BirthDate, form.Email,
                form.CaptchaId, form.Captcha);
            return Authenticate(Opcodes.C2S.Register, payload, Opcodes.S2C.RegisterResult, form.Username, form.Password, LoginExtra.None);
        }

        /// <summary>
        /// Đăng nhập (người chơi bấm Đăng nhập). Ô mã đang hiện thì kèm mã và đáp án; không thì chỉ kèm vé khi vé tới từ lần đăng ký vừa rồi
        /// của tài khoản này. Không có cả hai mà ảnh mã đang trên đường về thì chờ nó (tối đa <see cref="RemoteCaptcha.WaitMs"/>): ảnh tới là
        /// phải nhập mã, không gửi một Login chắc chắn bị trả lại.
        /// </summary>
        public Task<AuthResult> Login(string username, string password, uint captchaId = 0, string? captcha = null) =>
            PasswordLogin(username, password, captchaId, captcha, false);

        /// <summary>Đăng nhập bằng mật khẩu kèm vé của tài khoản này (đăng nhập lại sau hộp xác minh Gmail: mã vừa nhập đã dùng).</summary>
        public Task<AuthResult> LoginWithTicket(string username, string password) => PasswordLogin(username, password, 0, null, true);

        async Task<AuthResult> PasswordLogin(string username, string password, uint captchaId, string? captcha, bool withTicket)
        {
            if (!await _net.EnsureConnectedAsync()) return AuthResult.Fail(Unreachable());
            string? ticket = captchaId == 0 ? TicketFor(username, withTicket) : null;
            AuthResult? missing = await CaptchaMissing(captchaId, ticket);
            if (missing != null) return missing;
            return await Authenticate(Opcodes.C2S.Login, AuthMessages.Login(username, password, captchaId, captcha, ticket), Opcodes.S2C.LoginResult,
                username, password, Extra(captchaId, ticket));
        }

        /// <summary>Không có mã, không có vé mà ảnh mã đang trên đường về: chờ nó; ảnh tới thì trả "Nhập mã" (không gửi gói chắc chắn bị trả
        /// lại), không thì null.</summary>
        async Task<AuthResult?> CaptchaMissing(uint captchaId, string? ticket)
        {
            if (captchaId != 0 || ticket != null) return null;
            await LoginCaptcha.Settled();
            return LoginCaptcha.Current != null ? CaptchaNeeded(L.T("register.error.captcha_empty")) : null;
        }

        static LoginExtra Extra(uint captchaId, string? ticket) =>
            captchaId != 0 ? LoginExtra.Answer : ticket != null ? LoginExtra.Ticket : LoginExtra.None;

        /// <summary>Gói Login gửi kèm gì ở hai ô thêm.</summary>
        enum LoginExtra
        {
            None,
            Ticket,
            Answer,
        }

        static AuthResult CaptchaNeeded(string error) => new AuthResult { Error = error, Captcha = true };

        static AuthResult NeedsPassword() => new AuthResult { Error = L.T("login.device.expired"), PasswordNeeded = true };

        /// <summary>Server chưa có mã ghi nhớ: mã của máy không hỏng, chỉ là lần này phải gõ mật khẩu.</summary>
        static AuthResult NeedsPasswordOnOlderServer() => new AuthResult { Error = L.T("auth.error.password_empty"), PasswordNeeded = true };

        /// <summary>Vé của tài khoản này khi được dùng: <paramref name="withTicket"/> (tự nối lại, đăng nhập lại sau hộp xác minh), hay vé tới
        /// từ lần đăng ký vừa rồi; null khi không.</summary>
        string? TicketFor(string? username, bool withTicket) =>
            _ticket != null && SameAccount(_ticketUser, username) && (withTicket || _ticketFromRegister) ? _ticket : null;

        /// <summary>Mã ghi nhớ của phiên cho tài khoản này; null khi không có.</summary>
        string? SessionToken(string? username) => _token != null && SameAccount(_tokenUser, username) ? _token : null;

        /// <summary>Mã ghi nhớ của tài khoản: của phiên, không thì mã máy đã ghi nhớ.</summary>
        string? TokenFor(string? username)
        {
            string? token = SessionToken(username) ?? _tokens?.Find(username);
            return string.IsNullOrEmpty(token) ? null : token;
        }

        static bool SameAccount(string? a, string? b) => AccountRules.Normalize(a) == AccountRules.Normalize(b);

        /// <summary>
        /// Đăng nhập bằng mã ghi nhớ của máy cho tài khoản này (màn Đăng nhập khi người chơi không gõ lại mật khẩu, và tự nối lại): gửi
        /// LoginToken, không gửi mật khẩu. Mã xác nhận như <see cref="Login"/>: kèm mã và đáp án của ô mã; <paramref name="withTicket"/> (tự
        /// nối lại, đăng nhập lại sau hộp xác minh) thì kèm vé của tài khoản nếu có. Không có mã ghi nhớ, server cũ hơn giao thức 19
        /// (<see cref="OlderServer"/>: mã giữ nguyên, câu báo là "Hãy nhập mật khẩu" chứ không phải mã hết hạn), hay server từ chối mã (đã thu
        /// hồi, hết hạn: mã bị xoá khỏi máy) thì kết quả có <see cref="AuthResult.PasswordNeeded"/>. Lỗi khác (tài khoản khoá, lỗi máy chủ,
        /// chặn vì mã xác nhận) thì giữ mã.
        /// </summary>
        public async Task<AuthResult> LoginRemembered(string username, uint captchaId = 0, string? captcha = null, bool withTicket = false)
        {
            if (!await _net.EnsureConnectedAsync()) return AuthResult.Fail(Unreachable());
            string? token = TokenFor(username);
            if (token == null) return NeedsPassword();
            if (OlderServer) return NeedsPasswordOnOlderServer();
            if (!TokensOn) return NeedsPassword();
            string? ticket = captchaId == 0 ? TicketFor(username, withTicket) : null;
            AuthResult? missing = await CaptchaMissing(captchaId, ticket);
            if (missing != null) return missing;
            LoginExtra extra = Extra(captchaId, ticket);
            _ask = null;
            _tokenReply = null;
            _ticketArrived = null;
            bool welcomeGuardDone = LoginCaptcha.GuardOn || _net.OpenForMs >= WelcomeGuardMs;
            LoginCaptcha.BeginAttempt();
            Frame f;
            try
            {
                f = await _net.Requests.Request(Opcodes.C2S.LoginToken, LoginTokenMessages.Login(username, token, captchaId, captcha, ticket),
                    Opcodes.S2C.LoginResult);
            }
            catch (Exception e) when (e is IOException || e is TimeoutException)
            {
                LoginCaptcha.EndAttempt();
                Lost(e);
                return AuthResult.Fail(e.Message);
            }
            AuthReply r = AuthMessages.AuthResult(f.Payload);
            EmailVerifyAsk? ask = _ask;
            KeepTicket(r, username, false);
            if (!r.Ok)
            {
                AuthResult failed;
                // LoginToken rỗng tới trước LoginResult: server không còn nhận mã này.
                if (_tokenReply != null && _tokenReply.Length == 0)
                {
                    DropToken(username);
                    failed = NeedsPassword();
                }
                else if (ask == null) failed = AuthResult.Fail(r.Error);
                else
                {
                    _verifyUser = username;
                    _verifyPassword = "";
                    _verifyByToken = true;
                    failed = new AuthResult { Error = L.T("login.verify.needed"), Verify = ask };
                }
                await CaptchaAfterRefusal(failed, extra, welcomeGuardDone);
                return failed;
            }
            LoginCaptcha.EndAttempt();
            LoginCaptcha.Used();
            Entered = null;
            EndVerify();
            _loginUser = username;
            _loginPassword = null;
            _token = token;
            _tokenUser = username;
            TokenServer = true;
            AuthResult ok = AuthResult.Success(new Session { Username = r.Username!, FullName = r.FullName!, Token = "", StartedAt = DateTime.UtcNow });
            // Xác minh Gmail chỉ nhắc: server gửi EmailVerify rồi vẫn cho vào, màn Đăng nhập hiện hộp nhắc như khi đăng nhập bằng mật khẩu.
            ok.Verify = ask;
            return ok;
        }

        /// <summary>Đăng nhập lại bằng mã ghi nhớ của phiên (phiên chưa có mã: tài khoản, mật khẩu của lần đăng nhập gần nhất) khi tự nối
        /// lại. Chưa có thì trả lỗi <c>auth.error.lost_relogin</c>, không gửi gì.</summary>
        public Task<AuthResult> Relogin()
        {
            if (_loginUser != null && SessionToken(_loginUser) != null) return LoginRemembered(_loginUser, withTicket: true);
            if (_loginUser == null || _loginPassword == null) return Task.FromResult(AuthResult.Fail(L.T("auth.error.lost_relogin")));
            return PasswordLogin(_loginUser, _loginPassword, 0, null, true);
        }

        /// <summary>
        /// Tài khoản của phiên này vừa đổi mật khẩu trong game. Server đã xoá mọi mã ghi nhớ của tài khoản: bỏ mã đang giữ và xin mã mới
        /// cho máy này (kết nối vừa gõ đúng mật khẩu nên được cấp); mật khẩu mới chỉ giữ trong bộ nhớ tới khi mã mới về. Với server cũ:
        /// <see cref="Relogin"/> dùng mật khẩu mới.
        /// </summary>
        public void PasswordChanged(string password)
        {
            if (_loginUser == null) return;
            if (!TokensOn)
            {
                if (_loginPassword != null) _loginPassword = password;
                return;
            }
            string user = _loginUser;
            DropToken(user);
            // Phiên không còn mã: giữ mật khẩu mới để tự nối lại tới khi mã mới về (RememberDevice bỏ nó), server không cấp thì giữ tiếp.
            _loginPassword = password;
            _ = RememberDevice(user);
        }

        /// <summary>Hết phiên (đăng xuất, về màn Đăng nhập): bỏ tài khoản, mật khẩu đang giữ. Mã ghi nhớ mà máy không ghi lại (không bật
        /// "Ghi nhớ đăng nhập") thì hết phiên là bỏ, báo server xoá khi còn nối. Vé đăng nhập thì giữ, nhưng đăng xuất rồi bấm Đăng nhập lại
        /// vẫn phải nhập mã (vé chỉ dùng khi tự nối lại, xem <see cref="Login"/>).</summary>
        public void ForgetLogin()
        {
            if (_token != null && _tokenUser != null && _tokens?.Find(_tokenUser) != _token) SendForget(_tokenUser, _token);
            _token = _tokenUser = null;
            _loginUser = _loginPassword = null;
            EndVerify();
        }

        /// <summary>Hộp xác minh Gmail đã đóng (xác minh xong, Để sau, hay bỏ), hay đã đăng nhập được: thôi giữ tài khoản, mật khẩu của
        /// lần đăng nhập đang chờ xác minh.</summary>
        public void EndVerify()
        {
            _verifyUser = _verifyPassword = "";
            _verifyByToken = false;
        }

        /// <summary>Bỏ ghi nhớ tài khoản này trên máy (bỏ tick "Ghi nhớ đăng nhập", xoá tài khoản đã ghi nhớ): xoá mã ở máy, báo server
        /// xoá mã đó khi đang nối. Phiên đang chơi (nếu có) không còn tự nối lại được bằng mã này.</summary>
        public void ForgetDevice(string? username)
        {
            string? token = TokenFor(username);
            if (token != null) SendForget(username, token);
            DropToken(username);
        }

        /// <summary>
        /// Vừa đăng nhập xong mà không bật "Ghi nhớ đăng nhập": máy thôi ghi nhớ tài khoản <paramref name="remembered"/> (tài khoản đang
        /// được ghi nhớ trước lần đăng nhập này). Là tài khoản của phiên thì mã còn dùng để tự nối lại trong phiên, hết phiên
        /// <see cref="ForgetLogin"/> mới bỏ ở server; là tài khoản khác thì bỏ hẳn như <see cref="ForgetDevice"/>.
        /// </summary>
        public void StopRemembering(string? remembered)
        {
            if (_loginUser != null && SameAccount(remembered, _loginUser)) _tokens?.Remove(remembered);
            else ForgetDevice(remembered);
        }

        void SendForget(string? username, string token)
        {
            if (_net.Connected && _net.ServerVersion >= Opcodes.LoginTokenProtocol)
                _net.Send(Opcodes.C2S.ForgetDevice, LoginTokenMessages.Forget(username, token));
        }

        /// <summary>Bỏ mã của tài khoản này ở phiên và ở nơi giữ mã.</summary>
        void DropToken(string? username)
        {
            if (SameAccount(_tokenUser, username)) _token = _tokenUser = null;
            _tokens?.Remove(username);
        }

        /// <summary>
        /// Xin mã ghi nhớ cho máy này trên kết nối vừa chứng minh mật khẩu (RememberDevice → LoginToken). Được thì giữ làm mã của phiên,
        /// bỏ mật khẩu phiên đang giữ, và đưa mã cho nơi giữ mã; mã nào nơi giữ thôi giữ vì lần ghi này (mã trước của tài khoản, mã của
        /// tài khoản khác đang được ghi nhớ) thì báo server xoá. Server không cấp (rỗng) thì phiên tự nối lại bằng mật khẩu còn trong bộ
        /// nhớ. Trả lý do khi mất kết nối giữa chừng, null khi server đã trả lời.
        /// </summary>
        async Task<string?> RememberDevice(string username)
        {
            string token;
            try
            {
                Frame f = await _net.Requests.Request(Opcodes.C2S.RememberDevice, LoginTokenMessages.Remember(DeviceId), Opcodes.S2C.LoginToken);
                token = LoginTokenMessages.Token(f.Payload);
            }
            catch (FormatException)
            {
                return null;
            }
            catch (Exception e) when (e is IOException || e is TimeoutException)
            {
                Lost(e);
                return e.Message;
            }
            if (token.Length == 0 || _tokens == null) return null;
            _token = token;
            _tokenUser = username;
            if (SameAccount(_loginUser, username)) _loginPassword = null;
            (string Username, string Token)? dropped = _tokens.Save(username, token);
            if (dropped != null && dropped.Value.Token != token) SendForget(dropped.Value.Username, dropped.Value.Token);
            return null;
        }

        /// <summary>Gửi mã xác minh tới Gmail lúc đăng ký của tài khoản vừa đăng nhập (<see cref="AuthResult.Verify"/> khác null).</summary>
        public Task<EmailVerifyAnswer> SendVerifyCode() => Verify(Opcodes.C2S.EmailVerifySend, Array.Empty<byte>());

        /// <summary>Nhập mã. Được thì <see cref="Login"/> lại là vào được.</summary>
        public Task<EmailVerifyAnswer> ConfirmVerifyCode(string code) => Verify(Opcodes.C2S.EmailVerifyCode, EmailVerifyMessages.Code(code));

        /// <summary>Mở app Gmail lấy mã hay làm rớt mạng: đăng nhập lại trước (server chỉ nhận lệnh của kết nối vừa đăng nhập đúng). Lúc đó
        /// server không hỏi nữa (quản trị viên đã xác minh, hay đã tắt) thì coi như xong.</summary>
        /// <remarks>Đăng nhập lại bằng gì: lần đăng nhập bị giữ lại vì phải xác minh thì bằng tài khoản đang chờ (<see cref="_verifyUser"/>);
        /// chỉ nhắc (đã đăng nhập được, không giữ riêng gì) thì như tự nối lại (<see cref="Relogin"/>).</remarks>
        async Task<EmailVerifyAnswer> Verify(int opcode, byte[] payload)
        {
            for (bool again = false; ; again = true)
            {
                if (!_net.Connected)
                {
                    AuthResult r = await (_verifyUser.Length == 0 ? Relogin()
                        : _verifyByToken ? LoginRemembered(_verifyUser, withTicket: true) : LoginWithTicket(_verifyUser, _verifyPassword));
                    if (r.Verify == null)
                        return r.Ok ? new EmailVerifyAnswer { Step = EmailVerifyAnswer.Code, Ok = true } : EmailVerifyAnswer.Fail(r.Error);
                    // Lần gửi trước đã tới server rồi mới đứt: không gửi thêm thư.
                    if (again && opcode == Opcodes.C2S.EmailVerifySend && r.Verify.Wait > 0)
                        return new EmailVerifyAnswer { Step = EmailVerifyAnswer.Send, Ok = true, Text = L.T("login.verify.has_code"), Wait = r.Verify.Wait };
                }
                try
                {
                    return EmailVerifyAnswer.Read((await _net.Requests.Request(opcode, payload, Opcodes.S2C.EmailVerifyResult)).Payload);
                }
                catch (Exception e) when (e is IOException || e is TimeoutException)
                {
                    Lost(e);
                    // Vừa từ app Gmail quay lại, kết nối cũ đã chết mà chưa biết: nối lại và gửi lại một lần.
                    if (again || _net.Connected) return EmailVerifyAnswer.Fail(e.Message);
                }
            }
        }

        async Task<AuthResult> Authenticate(int opcode, byte[] payload, int reply, string username, string password, LoginExtra extra)
        {
            if (!await _net.EnsureConnectedAsync()) return AuthResult.Fail(Unreachable());
            // Số giao thức của chính kết nối mang lần đăng nhập này (hỏi sau khi có kết quả thì kết nối có thể đã đóng).
            bool tokenServer = _net.ServerVersion >= Opcodes.LoginTokenProtocol;
            _ask = null;
            _ticketArrived = null;
            bool login = opcode == Opcodes.C2S.Login;
            // RegisterGuard sau Welcome của kết nối này đã tới, hay kết nối mở đủ lâu để chắc là không có: gói tới trong lúc chờ LoginResult
            // chỉ có thể là "Login bị chặn vì mã".
            bool welcomeGuardDone = login && (LoginCaptcha.GuardOn || _net.OpenForMs >= WelcomeGuardMs);
            if (login) LoginCaptcha.BeginAttempt();
            Frame f;
            try
            {
                f = await _net.Requests.Request(opcode, payload, reply);
            }
            catch (Exception e) when (e is IOException || e is TimeoutException)
            {
                if (login) LoginCaptcha.EndAttempt();
                Lost(e);
                return AuthResult.Fail(e.Message);
            }
            AuthReply r = AuthMessages.AuthResult(f.Payload);
            EmailVerifyAsk? ask = _ask;
            // Chỉ giữ tài khoản, mật khẩu cho hộp xác minh khi lần này bị giữ lại vì phải xác minh; đăng nhập được (kể cả khi server chỉ
            // nhắc) thì không giữ riêng gì nữa.
            if (r.Ok) EndVerify();
            else if (ask != null)
            {
                _verifyUser = username;
                _verifyPassword = password;
                _verifyByToken = false;
            }
            KeepTicket(r, username, opcode == Opcodes.C2S.Register);
            if (!r.Ok)
            {
                // Câu lỗi của server là cho bản cũ chưa có hộp xác minh ("hãy cập nhật"): bản này báo câu của mình.
                var failed = new AuthResult { Error = ask != null ? L.T("login.verify.needed") : r.Error, Verify = ask };
                if (login) await CaptchaAfterRefusal(failed, extra, welcomeGuardDone);
                return failed;
            }
            if (login)
            {
                LoginCaptcha.EndAttempt();
                LoginCaptcha.Used();
            }
            Entered = null;
            // Phiên đang chơi đăng nhập lại chính tài khoản của nó (tự nối lại bằng mật khẩu), không phải lần đăng nhập mới.
            bool relogin = _loginUser != null && SameAccount(_loginUser, username);
            _loginUser = username;
            TokenServer = tokenServer;
            // Mã của lần đăng nhập trước (nếu có) không còn là của phiên này.
            _token = _tokenUser = null;
            bool tokens = TokensOn;
            // Giữ mật khẩu trong bộ nhớ của phiên để tự nối lại; RememberDevice bỏ nó ngay khi server cấp mã ghi nhớ. Server cũ hơn giao
            // thức 19, không có nơi giữ mã, hay server không cấp mã (trả rỗng) thì giữ suốt phiên như trước. Đăng ký trên server có mã ghi
            // nhớ thì không giữ: màn Đăng nhập đăng nhập lại rồi mới vào game, lúc đó mới xin mã.
            _loginPassword = tokens && !login ? null : password;
            if (tokens && login)
            {
                string? lost = await RememberDevice(username);
                if (lost != null)
                {
                    // Rớt mạng lúc xin mã. Lần đăng nhập mới thì coi như chưa đăng nhập. Phiên đang tự nối lại thì giữ tài khoản và
                    // mật khẩu (server vừa nhận mật khẩu này): đó là thứ duy nhất phiên có để thử nối lại lần nữa.
                    if (!relogin) _loginUser = _loginPassword = null;
                    return AuthResult.Fail(lost);
                }
            }
            AuthResult ok = AuthResult.Success(new Session { Username = r.Username!, FullName = r.FullName!, Token = "", StartedAt = DateTime.UtcNow });
            ok.Verify = ask;
            return ok;
        }

        /// <summary>Vé vừa tới trong lần gửi này (nếu có) thành vé đang giữ. Đăng nhập được thì vé của lần đăng ký trước hết dùng được cho
        /// lần bấm Đăng nhập sau.</summary>
        void KeepTicket(AuthReply r, string username, bool register)
        {
            if (_ticketArrived != null)
            {
                _ticket = _ticketArrived;
                _ticketUser = r.Ok ? r.Username : username;
                _ticketArrived = null;
                _ticketFromRegister = register && r.Ok;
            }
            else if (r.Ok) _ticketFromRegister = false;
        }

        /// <summary>
        /// Login vừa bị từ chối: xem có phải vì mã xác nhận. Gói không kèm mã hay vé mà bị chặn vì mã thì server gửi RegisterGuard (mã đăng
        /// nhập bật) ngay trước LoginResult và câu lỗi là câu cho bản game chưa có ô mã: <see cref="LoginCaptcha"/> đã xin ảnh lúc gói đó
        /// tới, chờ ảnh rồi báo câu của mình. Kết nối vừa mở mà RegisterGuard sau Welcome chưa tới (<paramref name="welcomeGuardDone"/>
        /// false) thì gói đầu tiên tới trong lúc chờ là gói sau Welcome, không nói gì về Login này (có thể chỉ sai mật khẩu): phải có gói
        /// thứ hai mới là bị chặn vì mã.
        /// </summary>

        async Task CaptchaAfterRefusal(AuthResult failed, LoginExtra extra, bool welcomeGuardDone)
        {
            int guards = LoginCaptcha.AttemptGuards;
            if (extra == LoginExtra.None && guards > (welcomeGuardDone ? 0 : 1))
            {
                await LoginCaptcha.Settled();
                failed.Error = LoginCaptcha.Current != null ? L.T("register.error.captcha_empty") : L.T("login.captcha.unavailable");
            }
            LoginCaptcha.EndAttempt();
            failed.Captcha = failed.Verify == null && LoginCaptcha.Current != null;
        }

        public async Task<List<CharacterRecord>> Characters(Session session)
        {
            Ensure();
            PendingReply info = _net.Requests.Expect(Opcodes.S2C.CharacterInfo);
            Frame enter;
            try
            {
                enter = await _net.Requests.Request(Opcodes.C2S.EnterGame, Array.Empty<byte>(), Opcodes.S2C.EnterResult);
            }
            catch (TimeoutException e)
            {
                info.Cancel();
                Lost(e);
                throw new IOException(e.Message, e);
            }
            catch
            {
                info.Cancel();
                throw;
            }
            if (!AuthMessages.EnterResult(enter.Payload))
            {
                info.Cancel();
                return new List<CharacterRecord>();
            }
            Frame head;
            try
            {
                head = await info.Task;
            }
            catch (TimeoutException e)
            {
                Lost(e);
                throw new IOException(e.Message, e);
            }
            Entered = AuthMessages.CharacterInfoHead(head.Payload);
            return new List<CharacterRecord> { ToRecord(Entered, _serverId) };
        }

        public async Task<string?> CreateCharacter(Session session, CharacterRecord character)
        {
            if (!_net.Connected) return L.T("auth.error.lost_relogin");
            byte[] payload = AuthMessages.CreateCharacter(character.name, Choices(character.appearance));
            Frame f;
            try
            {
                f = await _net.Requests.Request(Opcodes.C2S.CreateCharacter, payload, Opcodes.S2C.CreateResult);
            }
            catch (Exception e) when (e is IOException || e is TimeoutException)
            {
                Lost(e);
                return e.Message;
            }
            (CharacterBlock? created, string? error) = AuthMessages.CreateResult(f.Payload);
            if (created == null) return error;
            CharacterRecord server = ToRecord(created, character.serverId);
            character.name = server.name;
            character.level = server.level;
            character.element = server.element;
            return null;
        }

        /// <summary>Hết giờ thì không biết server đã làm chưa (gói trả lời đến muộn sẽ lệch với lần sau): đóng kết nối,
        /// lần đăng nhập sau nối lại.</summary>
        void Lost(Exception e)
        {
            // Server im lặng quá hạn: coi như đứt mạng (tự nối lại được), không phải server từ chối.
            if (e is TimeoutException) _net.Disconnect(e.Message, notify: true, CloseCause.Transport);
        }

        void Ensure()
        {
            if (!_net.Connected) throw new IOException(L.T("auth.error.lost_relogin"));
        }

        /// <summary>Chữ lỗi nối của game (luồng khởi động <c>com.mh.c.sqd</c>); không hiện địa chỉ server cho người chơi.</summary>
        public static string UnreachableText => L.T("auth.error.unreachable");

        static string Unreachable() => UnreachableText;

        /// <summary>Lựa chọn ngoại hình theo thứ tự gói: giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ.</summary>
        public static byte[] Choices(Appearance? a)
        {
            a = a ?? new Appearance();
            int[] v = { a.gender, a.face, a.hair, a.skin, a.hairTint, a.element };
            var b = new byte[CharacterBlock.Choices];
            for (int i = 0; i < b.Length; i++) b[i] = (byte)Math.Max(0, Math.Min(255, v[i]));
            return b;
        }

        public static CharacterRecord ToRecord(CharacterBlock c, string serverId)
        {
            byte[] a = c.Appearance;
            return new CharacterRecord
            {
                name = c.Name,
                level = c.Level,
                element = c.Element,
                serverId = serverId,
                appearance = new Appearance { gender = a[0], face = a[1], hair = a[2], skin = a[3], hairTint = a[4], element = a[5] },
            };
        }
    }
}
