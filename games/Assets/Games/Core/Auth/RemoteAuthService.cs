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
    /// <para>Tài khoản và mật khẩu của lần đăng nhập (hay đăng ký) được giữ trong bộ nhớ của phiên để <see cref="Relogin"/> khi tự nối
    /// lại (games/README.md#kết-nối-lại); không ghi ra đâu, không ghi log, <see cref="ForgetLogin"/> khi hết phiên.</para>
    /// </summary>
    public sealed class RemoteAuthService : IAuthService
    {
        readonly NetClient _net;
        readonly string _serverId;
        string? _loginUser, _loginPassword;
        /// <summary>EmailVerify của lần đăng nhập đang chạy, và tài khoản, mật khẩu đang chờ xác minh (nối lại khi rớt mạng giữa chừng).</summary>
        EmailVerifyAsk? _ask;
        string _verifyUser = "", _verifyPassword = "";

        public RemoteAuthService(NetClient net, string serverId)
        {
            _net = net ?? throw new ArgumentNullException(nameof(net));
            _serverId = serverId ?? "";
            _net.Router.On(Opcodes.S2C.EmailVerify, f => _ask = EmailVerifyAsk.Read(f.Payload));
        }

        /// <summary>Khối nhân vật lúc vào game gần nhất (null khi chưa vào).</summary>
        public CharacterBlock? Entered { get; private set; }

        public bool Connected => _net.Connected;

        /// <summary>Đã có tài khoản, mật khẩu của phiên này để <see cref="Relogin"/>.</summary>
        public bool CanRelogin => _loginUser != null;

        public Task<AuthResult> Register(RegisterForm form)
        {
            byte[] payload = AuthMessages.Register(form.Username, form.Password, form.Confirm, form.FullName, form.BirthDate, form.Email);
            return Authenticate(Opcodes.C2S.Register, payload, Opcodes.S2C.RegisterResult, form.Username, form.Password);
        }

        public Task<AuthResult> Login(string username, string password) =>
            Authenticate(Opcodes.C2S.Login, AuthMessages.Login(username, password), Opcodes.S2C.LoginResult, username, password);

        /// <summary>Đăng nhập lại bằng tài khoản, mật khẩu của lần đăng nhập gần nhất (tự nối lại). Chưa có thì trả lỗi
        /// <c>auth.error.lost_relogin</c>, không gửi gì.</summary>
        public Task<AuthResult> Relogin()
        {
            if (_loginUser == null || _loginPassword == null) return Task.FromResult(AuthResult.Fail(L.T("auth.error.lost_relogin")));
            return Login(_loginUser, _loginPassword);
        }

        /// <summary>Hết phiên (đăng xuất, về màn Đăng nhập): bỏ tài khoản, mật khẩu đang giữ.</summary>
        public void ForgetLogin()
        {
            _loginUser = _loginPassword = null;
            _verifyUser = _verifyPassword = "";
        }

        /// <summary>Gửi mã xác minh tới Gmail lúc đăng ký của tài khoản vừa đăng nhập (<see cref="AuthResult.Verify"/> khác null).</summary>
        public Task<EmailVerifyAnswer> SendVerifyCode() => Verify(Opcodes.C2S.EmailVerifySend, Array.Empty<byte>());

        /// <summary>Nhập mã. Được thì <see cref="Login"/> lại là vào được.</summary>
        public Task<EmailVerifyAnswer> ConfirmVerifyCode(string code) => Verify(Opcodes.C2S.EmailVerifyCode, EmailVerifyMessages.Code(code));

        /// <summary>Mở app Gmail lấy mã hay làm rớt mạng: đăng nhập lại trước (server chỉ nhận lệnh của kết nối vừa đăng nhập đúng). Lúc đó
        /// server không hỏi nữa (quản trị viên đã xác minh, hay đã tắt) thì coi như xong.</summary>
        async Task<EmailVerifyAnswer> Verify(int opcode, byte[] payload)
        {
            for (bool again = false; ; again = true)
            {
                if (!_net.Connected)
                {
                    AuthResult r = await Login(_verifyUser, _verifyPassword);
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

        async Task<AuthResult> Authenticate(int opcode, byte[] payload, int reply, string username, string password)
        {
            if (!await _net.EnsureConnectedAsync()) return AuthResult.Fail(Unreachable());
            _ask = null;
            Frame f;
            try
            {
                f = await _net.Requests.Request(opcode, payload, reply);
            }
            catch (Exception e) when (e is IOException || e is TimeoutException)
            {
                Lost(e);
                return AuthResult.Fail(e.Message);
            }
            AuthReply r = AuthMessages.AuthResult(f.Payload);
            EmailVerifyAsk? ask = _ask;
            if (ask != null)
            {
                _verifyUser = username;
                _verifyPassword = password;
            }
            // Câu lỗi của server là cho bản cũ chưa có hộp xác minh ("hãy cập nhật"): bản này báo câu của mình.
            if (!r.Ok) return new AuthResult { Error = ask != null ? L.T("login.verify.needed") : r.Error, Verify = ask };
            Entered = null;
            _loginUser = username;
            _loginPassword = password;
            AuthResult ok = AuthResult.Success(new Session { Username = r.Username!, FullName = r.FullName!, Token = "", StartedAt = DateTime.UtcNow });
            ok.Verify = ask;
            return ok;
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
