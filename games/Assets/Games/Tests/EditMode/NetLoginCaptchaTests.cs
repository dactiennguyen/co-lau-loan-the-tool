using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Net;
using Games.Core.Text;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Mã xác nhận khi đăng nhập (game-server/docs/rules/register-guard.md): byte hai của RegisterGuard, C2S Captcha <c>u8 1</c>, đuôi
    /// <c>u8 1</c> của S2C Captcha, hai ô thêm của C2S Login (mã + đáp án, hay 0 + vé), S2C LoginTicket; và luồng Login bị chặn vì mã.
    /// </summary>
    public partial class NetConnectionTests
    {
        const string User = "tester01", Pass = "matkhau-12345", TicketText = "0123456789abcdef0123456789abcdef";
        const string OldClientText = "Cần nhập mã xác nhận để đăng nhập. Bản game cũ chưa có ô mã: hãy cập nhật bản mới.";
        const string WrongPasswordText = "Sai tên tài khoản hoặc mật khẩu";

        static readonly byte[] LoginGuard = CaptchaMessages.Guard(false, true);
        static readonly byte[] LoginOk = AuthMessages.AuthResult(new AuthReply(true, User, "Người Thử", null));

        static byte[] LoginRefused(string text) => AuthMessages.AuthResult(new AuthReply(false, null, null, text));

        static byte[] LoginImage(uint id) =>
            CaptchaMessages.Write(new CaptchaImage { Id = id, Length = 5, Png = id == 0 ? Array.Empty<byte>() : TinyPng, Purpose = CaptchaPurpose.Login });

        /// <summary>Server giả đã bắt tay xong; <paramref name="guard"/> khác null thì gửi RegisterGuard ngay sau Welcome.</summary>
        static FakeServer GreetingServer(byte[] guard, Func<NetworkStreamReader, Task> script) => new FakeServer(async s =>
        {
            var reader = new NetworkStreamReader(s);
            Assert.AreEqual(Opcodes.C2S.Hello, (await reader.Next()).Opcode);
            await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));
            if (guard != null) await Write(s, Opcodes.S2C.RegisterGuard, guard);
            await script(reader);
        });

        /// <summary>Luồng của một kết nối tới server giả: đọc từng gói client gửi, viết gói trả lời.</summary>
        sealed class NetworkStreamReader
        {
            readonly Stream _stream;
            readonly FrameDecoder _decoder = new FrameDecoder();
            readonly Queue<Frame> _pending = new Queue<Frame>();

            public NetworkStreamReader(Stream stream) => _stream = stream;

            public Task<Frame> Next() => ReadFrame(_stream, _decoder, _pending);

            public Task Send(int opcode, byte[] payload) => Write(_stream, opcode, payload);

            public async Task<byte[]> NextLogin()
            {
                Frame f = await Next();
                Assert.AreEqual(Opcodes.C2S.Login, f.Opcode);
                return f.Payload;
            }

            public async Task NextImageRequest(string why)
            {
                Frame f = await Next();
                Assert.AreEqual(Opcodes.C2S.Captcha, f.Opcode, why);
                CollectionAssert.AreEqual(new byte[] { 1 }, f.Payload, "ảnh cho đăng nhập: u8 1");
            }

            /// <summary>Gói kế tiếp phải là Ping test tự gửi: client không gửi gì khác trước đó.</summary>
            public async Task NextIsPing(string why) => Assert.AreEqual(Opcodes.C2S.Ping, (await Next()).Opcode, why);
        }

        static byte[] Tail(byte[] whole, byte[] head)
        {
            CollectionAssert.AreEqual(head, new List<byte>(whole).GetRange(0, head.Length), "đầu gói như gói cũ");
            return new List<byte>(whole).GetRange(head.Length, whole.Length - head.Length).ToArray();
        }

        static void Finish(NetClient net, FakeServer server)
        {
            net.Send(Opcodes.C2S.Ping, SessionMessages.Ping(1));
            Run(server.Done);
        }

        [Test]
        public void Register_guard_reads_one_or_two_bytes()
        {
            CaptchaGuard old = CaptchaMessages.ReadGuard(new byte[] { 1 });
            Assert.AreEqual((true, false), (old.Register, old.Login), "thiếu byte hai: mã đăng nhập tắt");
            CaptchaGuard loginOnly = CaptchaMessages.ReadGuard(new byte[] { 0, 1 });
            Assert.AreEqual((false, true), (loginOnly.Register, loginOnly.Login));
            CaptchaGuard both = CaptchaMessages.ReadGuard(new byte[] { 1, 1, 9 });
            Assert.AreEqual((true, true), (both.Register, both.Login), "byte thêm của server mới hơn bỏ qua");
            Assert.IsFalse(CaptchaMessages.ReadGuard(new byte[] { 1, 0 }).Login);
            Assert.IsTrue(both.For(CaptchaPurpose.Login) && both.For(CaptchaPurpose.Register));
            CollectionAssert.AreEqual(new byte[] { 0, 1 }, LoginGuard);
        }

        [Test]
        public void Captcha_purpose_rides_on_one_byte_each_way()
        {
            Assert.IsEmpty(CaptchaMessages.Request(CaptchaPurpose.Register), "ảnh cho đăng ký: rỗng như cũ");
            CollectionAssert.AreEqual(new byte[] { 1 }, CaptchaMessages.Request(CaptchaPurpose.Login));

            byte[] register = { 0, 0, 1, 2, 5, 0, 0, 0, 3, 0x89, 0x50, 0x4E };
            Assert.AreEqual(CaptchaPurpose.Register, CaptchaMessages.Read(register).Purpose);
            var login = new List<byte>(register) { 1 }.ToArray();
            CaptchaImage c = CaptchaMessages.Read(login);
            Assert.AreEqual((CaptchaPurpose.Login, 258u, 5), (c.Purpose, c.Id, c.Length));
            CollectionAssert.AreEqual(TinyPng, c.Png);
            CollectionAssert.AreEqual(login, CaptchaMessages.Write(c));
            CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 0, 5, 0, 0, 0, 0, 1 }, LoginImage(0), "mã 0 cho đăng nhập");

            Assert.AreEqual(TicketText, CaptchaMessages.Ticket(CaptchaMessages.Ticket(TicketText)));
            CollectionAssert.AreEqual(new byte[] { 0, 2, (byte)'a', (byte)'b' }, CaptchaMessages.Ticket("ab"));
        }

        [Test]
        public void Login_adds_the_two_fields_only_for_a_captcha_or_a_ticket()
        {
            byte[] plain = AuthMessages.Login(User, Pass);
            CollectionAssert.AreEqual(new PacketWriter().Str(User).Str(Pass).ToArray(), plain, "không mã, không vé: gói như cũ");
            CollectionAssert.AreEqual(plain, AuthMessages.Login(User, Pass, 0, "ABCDE", ""), "mã 0 và vé rỗng: không thêm gì");

            byte[] answered = Tail(AuthMessages.Login(User, Pass, 0x01020304, "K7XPM"), plain);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 0, 5, (byte)'K', (byte)'7', (byte)'X', (byte)'P', (byte)'M' }, answered);

            byte[] ticket = Tail(AuthMessages.Login(User, Pass, ticket: "ab"), plain);
            CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 0, 0, 2, (byte)'a', (byte)'b' }, ticket, "mã 0: đáp án là vé");

            CollectionAssert.AreEqual(AuthMessages.Login(User, Pass, 7, "K7XPM"), AuthMessages.Login(User, Pass, 7, "K7XPM", "ab"), "có ô mã thì gửi mã, không gửi vé");
        }

        [Test]
        public void Login_image_is_asked_with_its_byte_and_kept_apart_from_register()
        {
            using (FakeServer server = GreetingServer(LoginGuard, async c =>
            {
                await c.NextImageRequest("màn Đăng nhập đang mở, RegisterGuard có mã đăng nhập bật: xin ảnh");
                await c.Send(Opcodes.S2C.Captcha, LoginImage(9));
                await c.Send(Opcodes.S2C.Captcha, CaptchaMessages.Write(new CaptchaImage { Id = 5, Length = 5, Png = TinyPng }));
                await c.NextImageRequest("nút đổi mã");
                await c.Send(Opcodes.S2C.Captcha, LoginImage(0));
                await c.NextIsPing("mã đăng ký tắt: không có C2S Captcha rỗng");
            }))
            using (var net = new NetClient(server.Uri))
            {
                var register = new RemoteCaptcha(net, CaptchaPurpose.Register);
                var login = new RemoteCaptcha(net, CaptchaPurpose.Login);
                var seen = new List<uint>();
                var registerSeen = new List<uint>();
                login.Changed += c => seen.Add(c?.Id ?? 0);
                register.Changed += c => registerSeen.Add(c?.Id ?? 0);

                login.Open();
                SpinWait.SpinUntil(() => { net.Pump(); return false; }, TimeSpan.FromMilliseconds(150));
                Assert.AreEqual(ConnectionState.Idle, net.State, "mở màn Đăng nhập không tự nối");

                Assert.IsTrue(Run(net.EnsureConnectedAsync()));
                Assert.IsTrue(PumpUntil(net, () => registerSeen.Count == 1), "ảnh đăng ký tới sau ảnh đăng nhập");
                Assert.IsTrue(login.GuardOn);
                Assert.IsFalse(register.GuardOn, "byte đầu 0: mã đăng ký tắt");
                CollectionAssert.AreEqual(new uint[] { 9 }, seen, "ảnh không có byte cuối là của đăng ký");
                CollectionAssert.AreEqual(new uint[] { 5 }, registerSeen, "ảnh có byte cuối 1 không tới ô mã đăng ký");
                Assert.AreEqual(CaptchaPurpose.Login, login.Current.Purpose);

                Assert.IsFalse(register.Refresh());
                Assert.IsTrue(login.Refresh());
                Assert.IsFalse(login.Refresh(), "đang chờ ảnh: không gửi thêm");
                Assert.IsTrue(PumpUntil(net, () => seen.Count == 2));
                CollectionAssert.AreEqual(new uint[] { 9, 0 }, seen, "mã 0: ẩn ô mã");
                Assert.IsNull(login.Current);
                Finish(net, server);
            }
        }

        [Test]
        public void Login_image_is_never_asked_when_the_guard_has_one_byte()
        {
            using (FakeServer server = GreetingServer(CaptchaMessages.Guard(true), async c =>
            {
                CollectionAssert.AreEqual(AuthMessages.Login(User, Pass), await c.NextLogin(), "server chưa có mã đăng nhập: gói Login như cũ");
                await c.Send(Opcodes.S2C.LoginResult, LoginRefused(WrongPasswordText));
                await c.NextIsPing("không có C2S Captcha u8 1");
            }))
            using (var net = new NetClient(server.Uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                Assert.IsTrue(Run(net.EnsureConnectedAsync()));
                auth.LoginCaptcha.Open();
                AuthResult r = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.AreEqual((false, WrongPasswordText, false), (r.Ok, r.Error, r.Captcha));
                Assert.IsFalse(auth.LoginCaptcha.GuardOn);
                Assert.IsFalse(auth.LoginCaptcha.Refresh());
                Finish(net, server);
            }
        }

        /// <summary>Kết nối mở từ trước khi bật: Login thường bị trả lại, RegisterGuard tới trước LoginResult. Client xin ảnh, báo câu của mình;
        /// lần sau gửi mã + đáp án, nhận vé; vé chỉ đi kèm lần tự nối lại của tài khoản đó, đăng xuất rồi bấm Đăng nhập lại thì không.</summary>
        [Test]
        public void Bounced_plain_login_asks_the_image_then_logs_in_and_keeps_the_ticket()
        {
            byte[] plain = AuthMessages.Login(User, Pass);
            using (FakeServer server = GreetingServer(null, async c =>
            {
                CollectionAssert.AreEqual(plain, await c.NextLogin(), "chưa có ảnh, chưa có vé: Login như cũ");
                await c.Send(Opcodes.S2C.RegisterGuard, LoginGuard);
                await c.Send(Opcodes.S2C.LoginResult, LoginRefused(OldClientText));
                await c.NextImageRequest("RegisterGuard tới lúc Login đang chờ: xin ảnh ngay");
                await c.Send(Opcodes.S2C.Captcha, LoginImage(7));

                CollectionAssert.AreEqual(AuthMessages.Login(User, Pass, 7, "K7XPM"), await c.NextLogin());
                await c.Send(Opcodes.S2C.LoginTicket, CaptchaMessages.Ticket(TicketText));
                await c.Send(Opcodes.S2C.LoginResult, LoginOk);

                byte[] withTicket = AuthMessages.Login(User, Pass, ticket: TicketText);
                CollectionAssert.AreEqual(withTicket, await c.NextLogin(), "tự nối lại: kèm vé");
                await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                CollectionAssert.AreEqual(AuthMessages.Login(" TESTER01", Pass), await c.NextLogin(), "đăng xuất rồi bấm Đăng nhập lại: không kèm vé");
                await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                CollectionAssert.AreEqual(AuthMessages.Login("nguoikhac", Pass), await c.NextLogin(), "tài khoản khác: không kèm vé");
                await c.Send(Opcodes.S2C.LoginResult, LoginRefused(WrongPasswordText));
                await c.NextIsPing("không gói nào khác");
            }))
            using (var net = new NetClient(server.Uri))
            {
                // Kết nối đã mở lâu: không còn RegisterGuard sau Welcome nào đang trên đường.
                var auth = new RemoteAuthService(net, "s1") { WelcomeGuardMs = 0 };
                var seen = new List<uint>();
                auth.LoginCaptcha.Changed += c => seen.Add(c?.Id ?? 0);
                auth.LoginCaptcha.Open();

                AuthResult bounced = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.IsFalse(bounced.Ok);
                Assert.AreEqual(L.T("register.error.captcha_empty"), bounced.Error, "không báo câu cho bản game cũ");
                Assert.IsTrue(bounced.Captcha);
                Assert.AreEqual(7u, auth.LoginCaptcha.Current.Id);
                Assert.IsFalse(auth.CanRelogin);

                AuthResult ok = NetKit.Run(net, () => auth.Login(User, Pass, 7, "K7XPM"));
                Assert.IsTrue(ok.Ok, ok.Error);
                Assert.IsFalse(ok.Captcha);
                Assert.IsNull(auth.LoginCaptcha.Current, "mã đã dùng: ẩn ô mã");
                CollectionAssert.AreEqual(new uint[] { 7, 0 }, seen);

                Assert.IsTrue(NetKit.Run(net, () => auth.Relogin()).Ok);
                auth.ForgetLogin();
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(" TESTER01", Pass)).Ok);
                Assert.IsFalse(NetKit.Run(net, () => auth.Login("nguoikhac", Pass)).Ok);
                Finish(net, server);
            }
        }

        /// <summary>Kết nối vừa mở, RegisterGuard sau Welcome tới trong lúc chờ LoginResult của một lần sai mật khẩu: không phải bị chặn vì
        /// mã, giữ câu của server. Lần sai này làm IP chạm ngưỡng nên ảnh xin lúc gói tới vẫn hiện ô mã.</summary>
        [Test]
        public void Wrong_password_with_the_welcome_guard_in_flight_keeps_the_server_text()
        {
            using (FakeServer server = GreetingServer(null, async c =>
            {
                await c.NextLogin();
                await c.Send(Opcodes.S2C.RegisterGuard, LoginGuard);
                await c.Send(Opcodes.S2C.LoginResult, LoginRefused(WrongPasswordText));
                await c.NextImageRequest("RegisterGuard có mã đăng nhập bật: xin ảnh");
                await c.Send(Opcodes.S2C.Captcha, LoginImage(5));
                await c.NextIsPing("không gói nào khác");
            }))
            using (var net = new NetClient(server.Uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                auth.LoginCaptcha.Open();
                AuthResult r = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.AreEqual((false, WrongPasswordText), (r.Ok, r.Error));
                Assert.IsTrue(PumpUntil(net, () => auth.LoginCaptcha.Current != null), "ô mã hiện cho lần sau");
                Assert.AreEqual(5u, auth.LoginCaptcha.Current.Id);
                Finish(net, server);
            }
        }

        /// <summary>Kết nối vừa mở, bấm Đăng nhập ngay: RegisterGuard sau Welcome có thể tới trước hay sau lúc gửi Login. Bị chặn vì mã thì
        /// server gửi thêm một RegisterGuard trước LoginResult; đằng nào client cũng xin ảnh và báo câu của mình.</summary>
        [Test]
        public void Bounce_right_after_connecting_is_told_apart_by_the_second_guard()
        {
            using (FakeServer server = GreetingServer(LoginGuard, async c =>
            {
                for (bool bounced = false; ;)
                {
                    Frame f = await c.Next();
                    if (f.Opcode == Opcodes.C2S.Login)
                    {
                        CollectionAssert.AreEqual(AuthMessages.Login(User, Pass), f.Payload);
                        await c.Send(Opcodes.S2C.RegisterGuard, LoginGuard);
                        await c.Send(Opcodes.S2C.LoginResult, LoginRefused(OldClientText));
                        bounced = true;
                        continue;
                    }
                    Assert.AreEqual(Opcodes.C2S.Captcha, f.Opcode);
                    // Ảnh xin trước khi Login tới: lúc đó chưa phải nhập (mã 0).
                    await c.Send(Opcodes.S2C.Captcha, LoginImage(bounced ? 7u : 0u));
                    if (bounced) break;
                }
                await c.NextIsPing("không gói nào khác");
            }))
            using (var net = new NetClient(server.Uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                auth.LoginCaptcha.Open();
                AuthResult r = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.AreEqual((false, L.T("register.error.captcha_empty"), true), (r.Ok, r.Error, r.Captcha));
                Assert.AreEqual(7u, auth.LoginCaptcha.Current.Id);
                Finish(net, server);
            }
        }

        /// <summary>Kết nối đã biết mã đăng nhập bật, ảnh trước đó mã 0 (chưa phải nhập): Login thường mà bị chặn thì RegisterGuard tới lần
        /// nữa. Ảnh không lấy được (mã 0) thì không báo câu "bản game cũ" mà bảo thử lại.</summary>
        [Test]
        public void Bounce_on_a_told_connection_never_shows_the_old_client_text()
        {
            using (FakeServer server = GreetingServer(LoginGuard, async c =>
            {
                await c.NextImageRequest("mở màn");
                await c.Send(Opcodes.S2C.Captcha, LoginImage(0));
                CollectionAssert.AreEqual(AuthMessages.Login(User, Pass), await c.NextLogin());
                await c.Send(Opcodes.S2C.RegisterGuard, LoginGuard);
                await c.Send(Opcodes.S2C.LoginResult, LoginRefused(OldClientText));
                await c.NextImageRequest("RegisterGuard lần hai: xin ảnh ngay");
                await c.Send(Opcodes.S2C.Captcha, LoginImage(0));
                await c.NextIsPing("không gói nào khác");
            }))
            using (var net = new NetClient(server.Uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                int changes = 0;
                auth.LoginCaptcha.Changed += _ => changes++;
                Assert.IsTrue(Run(net.EnsureConnectedAsync()));
                Assert.IsTrue(PumpUntil(net, () => auth.LoginCaptcha.GuardOn));
                auth.LoginCaptcha.Open();
                Assert.IsTrue(PumpUntil(net, () => changes == 1), "ảnh đầu: mã 0");
                AuthResult r = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.AreEqual((false, L.T("login.captcha.unavailable"), false), (r.Ok, r.Error, r.Captcha));
                Finish(net, server);
            }
        }

        /// <summary>Bấm Đăng nhập lúc ảnh đang trên đường về: chờ ảnh, không gửi Login chắc chắn bị trả lại. Sau đó sai mã: server gửi ảnh
        /// mới trước LoginResult, câu lỗi của server giữ nguyên.</summary>
        [Test]
        public void Login_waits_for_the_image_in_flight_instead_of_bouncing()
        {
            using (FakeServer server = GreetingServer(LoginGuard, async c =>
            {
                await c.NextImageRequest("mở màn");
                await Task.Delay(200);
                await c.Send(Opcodes.S2C.Captcha, LoginImage(3));
                CollectionAssert.AreEqual(AuthMessages.Login(User, Pass, 3, "ABCDE"), await c.NextLogin(), "gói Login đầu tiên đã kèm mã");
                await c.Send(Opcodes.S2C.Captcha, LoginImage(4));
                await c.Send(Opcodes.S2C.LoginResult, LoginRefused("Mã xác nhận không đúng."));
                await c.NextIsPing("không gói nào khác");
            }))
            using (var net = new NetClient(server.Uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                Assert.IsTrue(Run(net.EnsureConnectedAsync()));
                Assert.IsTrue(PumpUntil(net, () => auth.LoginCaptcha.GuardOn));
                auth.LoginCaptcha.Open();
                Assert.IsTrue(auth.LoginCaptcha.Waiting);

                AuthResult held = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.AreEqual((false, L.T("register.error.captcha_empty"), true), (held.Ok, held.Error, held.Captcha));
                Assert.AreEqual(3u, auth.LoginCaptcha.Current.Id);

                AuthResult wrong = NetKit.Run(net, () => auth.Login(User, Pass, 3, "ABCDE"));
                Assert.AreEqual((false, "Mã xác nhận không đúng.", true), (wrong.Ok, wrong.Error, wrong.Captcha));
                Assert.AreEqual(4u, auth.LoginCaptcha.Current.Id, "ảnh mới thay ảnh đã dùng");
                Finish(net, server);
            }
        }

        /// <summary>
        /// "Ghi nhớ đăng nhập" (mã ghi nhớ máy) cũng nhập mã: ô mã chưa nhập thì không gửi gì; bấm Đăng nhập thì LoginToken kèm mã + đáp án,
        /// vào được thì giữ vé; tự nối lại thì LoginToken kèm vé (vào thẳng); đăng xuất rồi bấm Đăng nhập lại thì không kèm vé, server
        /// hỏi mã và gửi ảnh mới.
        /// </summary>
        [Test]
        public void Remembered_login_sends_the_code_and_only_a_reconnect_sends_the_ticket()
        {
            using (FakeServer server = GreetingServer(LoginGuard, async c =>
            {
                await c.NextImageRequest("mở màn");
                await c.Send(Opcodes.S2C.Captcha, LoginImage(5));
                CollectionAssert.AreEqual(LoginTokenMessages.Login(User, DeviceToken, 5, "K7XPM"),
                    await NextOf(c, Opcodes.C2S.LoginToken, "bấm Đăng nhập: mã ghi nhớ + mã xác nhận"));
                await c.Send(Opcodes.S2C.LoginTicket, CaptchaMessages.Ticket(TicketText));
                await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                CollectionAssert.AreEqual(LoginTokenMessages.Login(User, DeviceToken, ticket: TicketText),
                    await NextOf(c, Opcodes.C2S.LoginToken, "tự nối lại: kèm vé"));
                await c.Send(Opcodes.S2C.LoginTicket, CaptchaMessages.Ticket(TicketText));
                await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                CollectionAssert.AreEqual(LoginTokenMessages.Login(User, DeviceToken),
                    await NextOf(c, Opcodes.C2S.LoginToken, "đăng xuất rồi bấm Đăng nhập: không kèm vé"));
                await c.Send(Opcodes.S2C.Captcha, LoginImage(6));
                await c.Send(Opcodes.S2C.LoginResult, LoginRefused("Nhập mã xác nhận trong ảnh."));
                await c.NextIsPing("không gói nào khác");
            }))
            using (var net = new NetClient(server.Uri))
            {
                var store = new MemoryLoginTokenStore();
                store.Save(User, DeviceToken);
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(Run(net.EnsureConnectedAsync()));
                Assert.IsTrue(PumpUntil(net, () => auth.LoginCaptcha.GuardOn));
                auth.LoginCaptcha.Open();

                AuthResult empty = NetKit.Run(net, () => auth.LoginRemembered(User));
                Assert.AreEqual((false, L.T("register.error.captcha_empty"), true), (empty.Ok, empty.Error, empty.Captcha), "chưa nhập mã: không gửi");
                Assert.AreEqual(5u, auth.LoginCaptcha.Current.Id);

                AuthResult ok = NetKit.Run(net, () => auth.LoginRemembered(User, 5, "K7XPM"));
                Assert.IsTrue(ok.Ok, ok.Error);
                Assert.IsNull(auth.LoginCaptcha.Current, "mã đã dùng: ẩn ô mã");

                Assert.IsTrue(NetKit.Run(net, () => auth.Relogin()).Ok);
                auth.ForgetLogin();
                AuthResult again = NetKit.Run(net, () => auth.LoginRemembered(User));
                Assert.AreEqual((false, "Nhập mã xác nhận trong ảnh.", true, false), (again.Ok, again.Error, again.Captcha, again.PasswordNeeded));
                Assert.AreEqual(6u, auth.LoginCaptcha.Current.Id);
                Assert.AreEqual(DeviceToken, store.Find(User), "bị hỏi mã: mã ghi nhớ còn nguyên");
                Finish(net, server);
            }
        }

        /// <summary>Đăng ký xong server cấp vé luôn; tự nối lại mà vé hết dùng được thì server gửi ảnh trước LoginResult: ảnh giữ lại cho màn
        /// Đăng nhập (mở màn không xin thêm), kết quả báo phải nhập mã.</summary>
        [Test]
        public void Register_ticket_is_used_and_a_dead_ticket_leaves_the_image_for_the_login_screen()
        {
            using (FakeServer server = GreetingServer(LoginGuard, async c =>
            {
                Assert.AreEqual(Opcodes.C2S.Register, (await c.Next()).Opcode);
                await c.Send(Opcodes.S2C.LoginTicket, CaptchaMessages.Ticket(TicketText));
                await c.Send(Opcodes.S2C.RegisterResult, LoginOk);
                CollectionAssert.AreEqual(AuthMessages.Login(User, Pass, ticket: TicketText), await c.NextLogin(), "vé của lần đăng ký");
                await c.Send(Opcodes.S2C.Captcha, LoginImage(11));
                await c.Send(Opcodes.S2C.LoginResult, LoginRefused("Nhập mã xác nhận trong ảnh."));
                await c.NextIsPing("màn Đăng nhập mở sau đó dùng ảnh đã có, không xin thêm");
            }))
            using (var net = new NetClient(server.Uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                var form = new RegisterForm { Username = User, Password = Pass, Confirm = Pass, FullName = "Người Thử", BirthDate = new DateTime(2000, 1, 31), Email = "thu@gmail.com" };
                Assert.IsTrue(NetKit.Run(net, () => auth.Register(form)).Ok);
                AuthResult r = NetKit.Run(net, () => auth.Relogin());
                Assert.AreEqual((false, "Nhập mã xác nhận trong ảnh.", true), (r.Ok, r.Error, r.Captcha));
                Assert.AreEqual(11u, auth.LoginCaptcha.Current.Id, "màn Đăng nhập chưa mở vẫn giữ ảnh của lần Login vừa bị chặn");
                auth.LoginCaptcha.Open();
                Assert.IsFalse(auth.LoginCaptcha.Waiting);
                Finish(net, server);
            }
        }
    }
}
