using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Games.Core.Common;
using Games.Core.Net;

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
    /// </summary>
    public sealed class RemoteAuthService : IAuthService
    {
        readonly NetClient _net;
        readonly string _serverId;

        public RemoteAuthService(NetClient net, string serverId)
        {
            _net = net ?? throw new ArgumentNullException(nameof(net));
            _serverId = serverId ?? "";
        }

        /// <summary>Khối nhân vật lúc vào game gần nhất (null khi chưa vào).</summary>
        public CharacterBlock? Entered { get; private set; }

        public Task<AuthResult> Register(RegisterForm form)
        {
            byte[] payload = AuthMessages.Register(form.Username, form.Password, form.Confirm, form.FullName, form.BirthDate, form.Email);
            return Authenticate(Opcodes.C2S.Register, payload, Opcodes.S2C.RegisterResult);
        }

        public Task<AuthResult> Login(string username, string password) =>
            Authenticate(Opcodes.C2S.Login, AuthMessages.Login(username, password), Opcodes.S2C.LoginResult);

        async Task<AuthResult> Authenticate(int opcode, byte[] payload, int reply)
        {
            if (!await _net.EnsureConnectedAsync()) return AuthResult.Fail(Unreachable());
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
            if (!r.Ok) return AuthResult.Fail(r.Error);
            Entered = null;
            return AuthResult.Success(new Session { Username = r.Username!, FullName = r.FullName!, Token = "", StartedAt = DateTime.UtcNow });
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
            if (!_net.Connected) return "Mất kết nối máy chủ, hãy đăng nhập lại";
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
            if (e is TimeoutException) _net.Disconnect(e.Message, notify: true);
        }

        void Ensure()
        {
            if (!_net.Connected) throw new IOException("Mất kết nối máy chủ, hãy đăng nhập lại");
        }

        /// <summary>Chữ lỗi nối của game (luồng khởi động <c>com.mh.c.sqd</c>); không hiện địa chỉ server cho người chơi.</summary>
        public const string UnreachableText = "Không thể kết nối tới máy chủ.\nVui lòng kiểm tra kết nối mạng rồi thử lại.";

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
