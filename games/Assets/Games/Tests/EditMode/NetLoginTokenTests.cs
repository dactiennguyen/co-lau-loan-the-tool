using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Text;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Ghi nhớ máy (giao thức 19, game-server/docs/rules/remember.md, games/README.md#ghi-nhớ-đăng-nhập): sau lần đăng nhập đúng mật
    /// khẩu <see cref="RemoteAuthService"/> xin mã ghi nhớ và không giữ mật khẩu; tự nối lại và "Ghi nhớ đăng nhập" gửi mã; server từ
    /// chối thì mã bị xoá và phải gõ mật khẩu; server giao thức 18 thì chào lại bằng 18 và chạy như trước.
    /// </summary>
    public partial class NetConnectionTests
    {
        const string DeviceToken = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";
        const string NewerToken = "f0f1f2f3f4f5f6f7f8f9fafbfcfdfeff000102030405060708090a0b0c0d0e0f";
        const string DeviceHash = "0123456789abcdef0123456789abcdef";
        const string OlderServerText = ServerTextSpec.Session.UnsupportedProtocol + " (server dùng 18)";
        /// <summary>Tài khoản máy đang ghi nhớ trước khi <see cref="User"/> đăng nhập.</summary>
        const string OtherUser = "tester02";

        /// <summary>
        /// Nơi giữ mã như PlayerPrefs của máy (<c>PrefsLoginTokens</c>): một chỗ cho một tài khoản, chỉ ghi khi đang bật "Ghi nhớ đăng
        /// nhập"; ghi mã mới là mã đang nằm đó bị thay (bật) hay bị bỏ (không bật).
        /// </summary>
        sealed class OneAccountStore : ILoginTokenStore
        {
            public bool Remember = true;
            public string Account = "", Held = "";

            public string Find(string username) =>
                AccountRules.Normalize(username).Length > 0 && AccountRules.Normalize(username) == AccountRules.Normalize(Account) && Held.Length > 0 ? Held : null;

            public (string Username, string Token)? Save(string username, string token)
            {
                (string Username, string Token)? dropped = null;
                if (Held.Length > 0 && Held != token) dropped = (Account, Held);
                if (!Remember)
                {
                    Held = "";
                    return dropped;
                }
                Account = username;
                Held = token;
                return dropped;
            }

            public void Remove(string username)
            {
                if (AccountRules.Normalize(username) == AccountRules.Normalize(Account)) Held = "";
            }
        }

        /// <summary>Server giả nhận lần lượt nhiều kết nối, mỗi kết nối một kịch bản (nối lại, chào lại bằng giao thức cũ).</summary>
        sealed class FakeHost : IDisposable
        {
            readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
            public readonly Task Done;
            public ServerUri Uri => ServerUri.Parse($"tcp://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}");

            public FakeHost(params Func<NetworkStreamReader, Task>[] scripts)
            {
                _listener.Start();
                Done = Task.Run(async () =>
                {
                    foreach (Func<NetworkStreamReader, Task> script in scripts)
                        using (TcpClient c = await _listener.AcceptTcpClientAsync().ConfigureAwait(false))
                        using (NetworkStream s = c.GetStream())
                            await script(new NetworkStreamReader(s)).ConfigureAwait(false);
                });
            }

            public void Dispose() => _listener.Stop();
        }

        /// <summary>Nhận Hello với đúng giao thức <paramref name="version"/>, trả Welcome nhắc lại số đó.</summary>
        static async Task Greet(NetworkStreamReader c, int version = Opcodes.ProtocolVersion)
        {
            Frame hello = await c.Next();
            Assert.AreEqual(Opcodes.C2S.Hello, hello.Opcode);
            CollectionAssert.AreEqual(SessionMessages.Hello(version), hello.Payload, "giao thức trong Hello");
            await c.Send(Opcodes.S2C.Welcome, new PacketWriter().U16(version).Str("Thử").ToArray());
        }

        /// <summary>Nhận Login bằng mật khẩu, trả LoginResult được; rồi nhận RememberDevice, trả mã <paramref name="token"/>.</summary>
        static async Task PasswordThenToken(NetworkStreamReader c, string token)
        {
            CollectionAssert.AreEqual(AuthMessages.Login(User, Pass), await c.NextLogin());
            await c.Send(Opcodes.S2C.LoginResult, LoginOk);
            await RememberReply(c, token);
        }

        static async Task RememberReply(NetworkStreamReader c, string token)
        {
            Frame f = await c.Next();
            Assert.AreEqual(Opcodes.C2S.RememberDevice, f.Opcode, "xin mã ngay sau LoginResult");
            CollectionAssert.AreEqual(LoginTokenMessages.Remember(DeviceHash), f.Payload);
            await c.Send(Opcodes.S2C.LoginToken, LoginTokenMessages.Token(token));
        }

        static async Task<byte[]> NextOf(NetworkStreamReader c, int opcode, string why)
        {
            Frame f = await c.Next();
            Assert.AreEqual(opcode, f.Opcode, why);
            return f.Payload;
        }

        /// <summary>Chờ client đóng kết nối; client gửi thêm gói nào trước đó là sai.</summary>
        static async Task UntilClosed(NetworkStreamReader c)
        {
            Frame extra;
            try
            {
                extra = await c.Next();
            }
            catch (IOException)
            {
                return;
            }
            Assert.Fail($"client gửi thêm gói {extra.Opcode}");
        }

        static RemoteAuthService TokenAuth(NetClient net, ILoginTokenStore store) => new RemoteAuthService(net, "s1", store) { DeviceId = DeviceHash };

        /// <summary>Mật khẩu lớp đăng nhập đang giữ trong bộ nhớ (null: không giữ).</summary>
        static string HeldPassword(RemoteAuthService auth) =>
            (string)typeof(RemoteAuthService).GetField("_loginPassword", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(auth);

        /// <summary>Mật khẩu lớp đăng nhập giữ riêng cho hộp xác minh Gmail (rỗng: không giữ).</summary>
        static string VerifyPassword(RemoteAuthService auth) =>
            (string)typeof(RemoteAuthService).GetField("_verifyPassword", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(auth);

        static byte[] VerifyAsk(bool required) => new PacketWriter().U8(required ? 1 : 0).Str("ng•••@gmail.com").U8(6).U8(0).U16(0).ToArray();

        static void PingAndFinish(NetClient net, FakeHost host)
        {
            net.Send(Opcodes.C2S.Ping, SessionMessages.Ping(1));
            Run(host.Done);
        }

        [Test]
        public void A_password_login_buys_a_token_and_the_reconnect_sends_only_the_token()
        {
            byte[] relogin = null;
            using (var host = new FakeHost(
                async c =>
                {
                    await Greet(c);
                    await PasswordThenToken(c, DeviceToken);
                    await UntilClosed(c);
                },
                async c =>
                {
                    await Greet(c);
                    relogin = await NextOf(c, Opcodes.C2S.LoginToken, "nối lại: gửi mã ghi nhớ, không gửi Login");
                    await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                    await UntilClosed(c);
                }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsFalse(auth.Remembers(User));
                Assert.IsFalse(auth.CanRelogin);

                AuthResult r = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.IsTrue(r.Ok, r.Error);
                Assert.AreEqual(Opcodes.ProtocolVersion, net.ServerVersion);
                Assert.AreEqual(DeviceToken, store.Find(User), "mã đưa cho nơi giữ mã của máy");
                Assert.IsNull(HeldPassword(auth), "đăng nhập xong không còn giữ mật khẩu");
                Assert.IsTrue(auth.CanRelogin && auth.UsesToken && auth.Remembers(User));
                Assert.IsTrue(auth.TokenServer);
                Assert.IsFalse(auth.OlderServer);

                net.Disconnect();
                AuthResult again = NetKit.Run(net, () => auth.Relogin());
                Assert.IsTrue(again.Ok, again.Error);
                Assert.AreEqual(User, again.Session.Username);
                CollectionAssert.AreEqual(LoginTokenMessages.Login(User, DeviceToken), relogin);
                Assert.IsTrue(auth.CanRelogin && auth.UsesToken);
                net.Disconnect();
                Run(host.Done);
            }
        }

        [Test]
        public void A_refused_token_is_dropped_and_the_player_is_asked_for_the_password()
        {
            using (var host = new FakeHost(
                async c =>
                {
                    await Greet(c);
                    await PasswordThenToken(c, DeviceToken);
                    await UntilClosed(c);
                },
                async c =>
                {
                    await Greet(c);
                    CollectionAssert.AreEqual(LoginTokenMessages.Login(User, DeviceToken), await NextOf(c, Opcodes.C2S.LoginToken, "nối lại bằng mã"));
                    // Mã đã bị thu hồi (đổi mật khẩu ở máy khác): LoginToken rỗng rồi LoginResult lỗi.
                    await c.Send(Opcodes.S2C.LoginToken, LoginTokenMessages.Token(""));
                    await c.Send(Opcodes.S2C.LoginResult, LoginRefused("Ghi nhớ đăng nhập trên máy này đã hết hạn, hãy nhập lại mật khẩu"));
                    await c.NextIsPing("mã đã xoá: không gửi lại mã, không gửi mật khẩu");
                }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                net.Disconnect();

                AuthResult r = NetKit.Run(net, () => auth.Relogin());
                Assert.IsFalse(r.Ok);
                Assert.IsTrue(r.PasswordNeeded);
                Assert.IsFalse(r.Captcha);
                Assert.AreEqual(L.T("login.device.expired"), r.Error);
                Assert.IsNull(store.Find(User), "mã bị xoá khỏi máy");
                Assert.IsFalse(auth.Remembers(User));
                Assert.IsFalse(auth.CanRelogin, "không còn gì để tự nối lại");
                Assert.IsFalse(auth.UsesToken);

                // Hết mã: hai đường đăng nhập lại đều dừng ở client.
                Assert.IsFalse(NetKit.Run(net, () => auth.Relogin()).Ok);
                AuthResult remembered = NetKit.Run(net, () => auth.LoginRemembered(User));
                Assert.IsTrue(!remembered.Ok && remembered.PasswordNeeded);
                PingAndFinish(net, host);
            }
        }

        [Test]
        public void A_remembered_device_logs_in_from_the_login_screen_without_a_password()
        {
            byte[] ask = new PacketWriter().U8(1).Str("ng•••@gmail.com").U8(6).U8(0).U16(0).ToArray();
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                CollectionAssert.AreEqual(LoginTokenMessages.Login(User, DeviceToken), await NextOf(c, Opcodes.C2S.LoginToken, "mở app: mã đã ghi nhớ"));
                // Tài khoản phải xác minh Gmail: bị giữ lại như đăng nhập bằng mật khẩu, mã ghi nhớ vẫn còn.
                await c.Send(Opcodes.S2C.EmailVerify, ask);
                await c.Send(Opcodes.S2C.LoginResult, LoginRefused("Hãy cập nhật bản game"));
                await NextOf(c, Opcodes.C2S.LoginToken, "xác minh xong: đăng nhập lại bằng mã");
                await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                await c.NextIsPing("vào bằng mã thì không xin mã nữa");
            }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                store.Save(User, DeviceToken);
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(auth.Remembers(User), "mã của lần chạy app trước");
                Assert.IsFalse(auth.Remembers("nguoikhac01"));
                Assert.IsFalse(auth.Remembers(""));

                AuthResult held = NetKit.Run(net, () => auth.LoginRemembered(User));
                Assert.IsFalse(held.Ok);
                Assert.IsTrue(held.Verify != null && held.Verify.Required);
                Assert.IsFalse(held.PasswordNeeded);
                Assert.AreEqual(DeviceToken, store.Find(User), "bị giữ lại vì Gmail: mã không bị xoá");

                AuthResult r = NetKit.Run(net, () => auth.LoginRemembered(User));
                Assert.IsTrue(r.Ok, r.Error);
                Assert.IsNull(HeldPassword(auth));
                Assert.IsTrue(auth.CanRelogin && auth.UsesToken);
                PingAndFinish(net, host);
            }
        }

        [Test]
        public void An_older_server_is_greeted_again_with_its_protocol_and_keeps_the_password_path()
        {
            using (var host = new FakeHost(
                async c =>
                {
                    Frame hello = await c.Next();
                    CollectionAssert.AreEqual(SessionMessages.Hello(Opcodes.ProtocolVersion), hello.Payload);
                    await c.Send(Opcodes.S2C.Error, new PacketWriter().Str(OlderServerText).ToArray());
                },
                async c =>
                {
                    await Greet(c, Opcodes.MinServerProtocol);
                    CollectionAssert.AreEqual(AuthMessages.Login(User, Pass), await c.NextLogin());
                    await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                    // Không có RememberDevice: gói kế tiếp là Login của lần đăng nhập lại, vẫn bằng mật khẩu.
                    CollectionAssert.AreEqual(AuthMessages.Login(User, Pass), await c.NextLogin());
                    await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                    await c.NextIsPing("server 18: không gói ghi nhớ máy nào được gửi");
                }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                RemoteAuthService auth = TokenAuth(net, store);
                AuthResult r = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.IsTrue(r.Ok, r.Error);
                Assert.AreEqual(Opcodes.MinServerProtocol, net.ServerVersion, "chào lại bằng giao thức cũ nhất còn chơi được");
                Assert.IsNull(store.Find(User));
                Assert.IsFalse(auth.UsesToken);
                Assert.AreEqual(Pass, HeldPassword(auth), "server cũ: giữ mật khẩu trong bộ nhớ của phiên như trước");
                Assert.IsTrue(auth.CanRelogin);
                Assert.IsTrue(auth.OlderServer);
                Assert.IsFalse(auth.TokenServer);
                Assert.AreEqual((User, Pass), RememberedLogin.Keep(true, User, Pass, auth.TokenServer), "server cũ: Ghi nhớ đăng nhập lưu mật khẩu như trước");
                Assert.IsTrue(NetKit.Run(net, () => auth.Relogin()).Ok);

                // Máy còn mã của lần trước (server vừa bị lùi bản): không gửi được, hỏi mật khẩu, không xoá mã, không báo mã hết hạn.
                auth.ForgetLogin();
                store.Save(User, DeviceToken);
                Assert.IsTrue(auth.Remembers(User) && auth.OlderServer, "màn Đăng nhập: có mã nhưng server này không dùng được, hỏi mật khẩu");
                AuthResult remembered = NetKit.Run(net, () => auth.LoginRemembered(User));
                Assert.IsTrue(!remembered.Ok && remembered.PasswordNeeded);
                Assert.AreEqual(L.T("auth.error.password_empty"), remembered.Error, "mã không hỏng: chỉ là phải gõ mật khẩu");
                Assert.AreEqual(DeviceToken, store.Find(User));
                auth.ForgetDevice(User);
                Assert.IsNull(store.Find(User), "bỏ ghi nhớ: xoá ở máy, không gửi ForgetDevice cho server 18");
                PingAndFinish(net, host);
            }
        }

        /// <summary>Server giao thức 19 mà không cấp mã (lỗi database, mật khẩu vừa đổi ở nơi khác): phiên vẫn tự nối lại được bằng mật khẩu
        /// còn trong bộ nhớ, nhưng mật khẩu không được ghi ra máy; lần nối lại được cấp mã thì bỏ mật khẩu.</summary>
        [Test]
        public void Without_a_granted_token_the_password_stays_in_memory_only_until_one_is_granted()
        {
            using (var host = new FakeHost(
                async c =>
                {
                    await Greet(c);
                    await PasswordThenToken(c, "");
                    await UntilClosed(c);
                },
                async c =>
                {
                    await Greet(c);
                    // Nối lại: không có mã nên gửi lại mật khẩu, rồi xin mã lần nữa.
                    await PasswordThenToken(c, DeviceToken);
                    await c.NextIsPing("đã có mã: không gửi gì khác");
                }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                RemoteAuthService auth = TokenAuth(net, store);
                AuthResult r = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.IsTrue(r.Ok, r.Error);
                Assert.IsNull(store.Find(User), "server không cấp mã");
                Assert.IsFalse(auth.UsesToken);
                Assert.AreEqual(Pass, HeldPassword(auth), "chưa có mã: giữ mật khẩu trong bộ nhớ của phiên");
                Assert.IsTrue(auth.CanRelogin, "rớt mạng vẫn tự nối lại được");
                Assert.IsTrue(auth.TokenServer);
                Assert.AreEqual((User, ""), RememberedLogin.Keep(true, User, Pass, auth.TokenServer),
                    "giao thức 19: không ghi mật khẩu ra máy dù không có mã");

                net.Disconnect();
                AuthResult again = NetKit.Run(net, () => auth.Relogin());
                Assert.IsTrue(again.Ok, again.Error);
                Assert.AreEqual(DeviceToken, store.Find(User));
                Assert.IsNull(HeldPassword(auth), "có mã là bỏ mật khẩu");
                Assert.IsTrue(auth.CanRelogin && auth.UsesToken);
                PingAndFinish(net, host);
            }
        }

        /// <summary>Phiên chưa có mã tự nối lại bằng mật khẩu, mật khẩu được nhận rồi rớt mạng đúng lúc xin mã: lần đó hỏng, nhưng phiên
        /// vẫn giữ tài khoản và mật khẩu để lần thử sau nối lại được (không bị đưa về màn Đăng nhập giữa lúc còn đang thử).</summary>
        [Test]
        public void A_drop_while_asking_for_a_token_on_a_relogin_keeps_the_session_able_to_retry()
        {
            using (var host = new FakeHost(
                async c =>
                {
                    await Greet(c);
                    await PasswordThenToken(c, "");
                    await UntilClosed(c);
                },
                async c =>
                {
                    await Greet(c);
                    CollectionAssert.AreEqual(AuthMessages.Login(User, Pass), await c.NextLogin());
                    await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                    // Nhận RememberDevice rồi đóng mà không trả lời.
                    await NextOf(c, Opcodes.C2S.RememberDevice, "xin mã ngay sau LoginResult");
                },
                async c =>
                {
                    await Greet(c);
                    await PasswordThenToken(c, DeviceToken);
                    await c.NextIsPing("đã có mã: không gửi gì khác");
                }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                Assert.AreEqual(Pass, HeldPassword(auth));

                net.Disconnect();
                AuthResult dropped = NetKit.Run(net, () => auth.Relogin());
                Assert.IsFalse(dropped.Ok, "rớt mạng lúc xin mã");
                Assert.IsTrue(auth.CanRelogin, "phiên còn thứ để thử lại");
                Assert.AreEqual(Pass, HeldPassword(auth));

                AuthResult again = NetKit.Run(net, () => auth.Relogin());
                Assert.IsTrue(again.Ok, again.Error);
                Assert.AreEqual(DeviceToken, store.Find(User));
                Assert.IsNull(HeldPassword(auth), "có mã là bỏ mật khẩu");
                PingAndFinish(net, host);
            }
        }

        /// <summary>Tick "Ghi nhớ đăng nhập" rồi đăng nhập tài khoản khác: mã của tài khoản đang ghi nhớ bị ghi đè trên máy, phải bỏ ở server.</summary>
        [Test]
        public void Remembering_another_account_revokes_the_token_it_replaces()
        {
            byte[] forget = null;
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                await PasswordThenToken(c, DeviceToken);
                forget = await NextOf(c, Opcodes.C2S.ForgetDevice, "mã của tài khoản đang ghi nhớ bị ghi đè");
                await c.NextIsPing("không gửi gì khác");
            }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new OneAccountStore { Account = OtherUser, Held = NewerToken };
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                Assert.AreEqual(DeviceToken, store.Find(User));
                Assert.IsNull(store.Find(OtherUser));
                Assert.IsFalse(RememberedLogin.Forgets(true, store.Account, User), "máy đã nhớ tài khoản vừa vào: màn Đăng nhập không phải bỏ gì nữa");
                PingAndFinish(net, host);
                CollectionAssert.AreEqual(LoginTokenMessages.Forget(OtherUser, NewerToken), forget);
            }
        }

        /// <summary>Bỏ tick rồi đăng nhập tài khoản khác: mã đang ghi nhớ bị xoá khỏi máy lúc mã mới về, vẫn phải bỏ ở server.</summary>
        [Test]
        public void Logging_in_as_another_account_without_remember_revokes_the_remembered_token()
        {
            var forgets = new List<byte[]>();
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                await PasswordThenToken(c, DeviceToken);
                forgets.Add(await NextOf(c, Opcodes.C2S.ForgetDevice, "mã đang ghi nhớ bị bỏ khỏi máy"));
                forgets.Add(await NextOf(c, Opcodes.C2S.ForgetDevice, "hết phiên: mã chỉ của phiên"));
                await c.NextIsPing("không gửi gì khác");
            }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new OneAccountStore { Remember = false, Account = OtherUser, Held = NewerToken };
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                Assert.IsNull(store.Find(OtherUser), "máy không còn mã của tài khoản cũ");
                Assert.IsNull(store.Find(User), "không tick: mã mới chỉ sống trong phiên");
                Assert.IsTrue(auth.UsesToken);
                // Màn Đăng nhập sau khi vào được: thôi ghi nhớ tài khoản cũ (mã của nó đã được bỏ ở trên, không gửi lần nữa).
                Assert.IsTrue(RememberedLogin.Forgets(false, store.Account, User));
                auth.StopRemembering(store.Account);
                auth.ForgetLogin();
                PingAndFinish(net, host);
                CollectionAssert.AreEqual(LoginTokenMessages.Forget(OtherUser, NewerToken), forgets[0]);
                CollectionAssert.AreEqual(LoginTokenMessages.Forget(User, DeviceToken), forgets[1]);
            }
        }

        /// <summary>Đăng nhập tài khoản khác mà server không cấp mã: mã đang ghi nhớ còn nguyên trên máy, màn Đăng nhập bỏ nó (ở máy và ở
        /// server) trước khi ghi tên tài khoản mới lên.</summary>
        [Test]
        public void Another_account_without_a_new_token_still_forgets_the_remembered_one()
        {
            byte[] forget = null;
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                await PasswordThenToken(c, "");
                forget = await NextOf(c, Opcodes.C2S.ForgetDevice, "mã của tài khoản cũ");
                await c.NextIsPing("không gửi gì khác");
            }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new OneAccountStore { Account = OtherUser, Held = NewerToken };
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                Assert.AreEqual(NewerToken, store.Find(OtherUser), "chưa có mã mới nào ghi đè");
                Assert.IsTrue(RememberedLogin.Forgets(true, store.Account, User));
                auth.StopRemembering(store.Account);
                Assert.IsNull(store.Find(OtherUser));
                PingAndFinish(net, host);
                CollectionAssert.AreEqual(LoginTokenMessages.Forget(OtherUser, NewerToken), forget);
            }
        }

        /// <summary>Xác minh Gmail chỉ nhắc: server gửi EmailVerify rồi vẫn cho vào bằng mã ghi nhớ; lời nhắc tới được màn Đăng nhập, và hộp
        /// nhắc rớt mạng thì đăng nhập lại bằng mã của phiên (không giữ riêng mật khẩu nào).</summary>
        [Test]
        public void A_token_login_passes_on_the_optional_Gmail_reminder()
        {
            byte[] answer = new PacketWriter().U8(EmailVerifyAnswer.Code).U8(1).Str("Đã xác minh Gmail").U16(0).ToArray();
            using (var host = new FakeHost(
                async c =>
                {
                    await Greet(c);
                    await NextOf(c, Opcodes.C2S.LoginToken, "mở app: mã đã ghi nhớ");
                    await c.Send(Opcodes.S2C.EmailVerify, VerifyAsk(false));
                    await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                    await UntilClosed(c);
                },
                async c =>
                {
                    await Greet(c);
                    CollectionAssert.AreEqual(LoginTokenMessages.Login(User, DeviceToken),
                        await NextOf(c, Opcodes.C2S.LoginToken, "hộp nhắc rớt mạng: đăng nhập lại bằng mã của phiên"));
                    await c.Send(Opcodes.S2C.EmailVerify, VerifyAsk(false));
                    await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                    await NextOf(c, Opcodes.C2S.EmailVerifyCode, "rồi mới gửi mã xác minh");
                    await c.Send(Opcodes.S2C.EmailVerifyResult, answer);
                    await c.NextIsPing("không gửi gì khác");
                }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                store.Save(User, DeviceToken);
                RemoteAuthService auth = TokenAuth(net, store);
                AuthResult r = NetKit.Run(net, () => auth.LoginRemembered(User));
                Assert.IsTrue(r.Ok, r.Error);
                Assert.IsTrue(r.Verify != null && !r.Verify.Required, "lời nhắc xác minh đi kèm kết quả đăng nhập được");
                Assert.AreEqual("", VerifyPassword(auth));

                net.Disconnect();
                EmailVerifyAnswer a = NetKit.Run(net, () => auth.ConfirmVerifyCode("012345"));
                Assert.IsTrue(a.Ok && a.Step == EmailVerifyAnswer.Code, a.Text);
                PingAndFinish(net, host);
            }
        }

        /// <summary>Mật khẩu giữ riêng cho hộp xác minh Gmail chỉ nằm trong bộ nhớ khi một lần đăng nhập đang bị giữ lại vì phải xác minh:
        /// đóng hộp hay đăng nhập được (kể cả khi server chỉ nhắc) là xoá.</summary>
        [Test]
        public void Verify_credentials_are_held_only_while_a_required_verification_is_open()
        {
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                for (int i = 0; i < 2; i++)
                {
                    await c.NextLogin();
                    await c.Send(Opcodes.S2C.EmailVerify, VerifyAsk(true));
                    await c.Send(Opcodes.S2C.LoginResult, LoginRefused("Hãy cập nhật bản game"));
                }
                await c.NextLogin();
                await c.Send(Opcodes.S2C.EmailVerify, VerifyAsk(false));
                await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                await RememberReply(c, DeviceToken);
                await c.NextIsPing("không gửi gì khác");
            }))
            using (var net = new NetClient(host.Uri))
            {
                RemoteAuthService auth = TokenAuth(net, new MemoryLoginTokenStore());
                AuthResult held = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.IsTrue(!held.Ok && held.Verify != null && held.Verify.Required);
                Assert.AreEqual(Pass, VerifyPassword(auth), "hộp xác minh còn mở: giữ để đăng nhập lại khi rớt mạng");
                auth.EndVerify();
                Assert.AreEqual("", VerifyPassword(auth), "đóng hộp: không giữ nữa");

                Assert.IsFalse(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                Assert.AreEqual(Pass, VerifyPassword(auth));
                AuthResult r = NetKit.Run(net, () => auth.Login(User, Pass));
                Assert.IsTrue(r.Ok, r.Error);
                Assert.IsTrue(r.Verify != null && !r.Verify.Required, "chỉ nhắc");
                Assert.AreEqual("", VerifyPassword(auth), "đăng nhập được: không giữ riêng mật khẩu cho hộp nhắc");
                Assert.IsNull(HeldPassword(auth), "và phiên đã có mã");
                PingAndFinish(net, host);
            }
        }

        [Test]
        public void Changing_the_password_in_game_trades_the_dead_token_for_a_new_one()
        {
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                await PasswordThenToken(c, DeviceToken);
                // Đổi mật khẩu xong (server đã xoá mọi mã): máy xin mã mới, không gửi ForgetDevice cho mã đã chết.
                await RememberReply(c, NewerToken);
                await c.NextIsPing("không gửi gì khác");
            }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                bool dropped = false;
                NetKit.Until(net, () =>
                {
                    auth.PasswordChanged("matkhau-moi-678");
                    dropped = store.Find(User) == null;
                }, () => store.Find(User) == NewerToken, "mã mới");
                Assert.IsTrue(dropped, "mã cũ bỏ ngay");
                Assert.IsNull(HeldPassword(auth), "mật khẩu mới cũng không được giữ");
                Assert.IsTrue(auth.CanRelogin && auth.UsesToken);
                PingAndFinish(net, host);
            }
        }

        [Test]
        public void Forgetting_the_device_tells_the_server_and_clears_the_store()
        {
            var forgets = new List<byte[]>();
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                await PasswordThenToken(c, DeviceToken);
                forgets.Add(await NextOf(c, Opcodes.C2S.ForgetDevice, "bỏ ghi nhớ"));
                // Đăng nhập lại bằng mật khẩu, lần này máy không ghi nhớ: hết phiên thì báo server xoá mã của phiên.
                await PasswordThenToken(c, NewerToken);
                forgets.Add(await NextOf(c, Opcodes.C2S.ForgetDevice, "hết phiên, mã không được ghi nhớ"));
                await c.NextIsPing("không gửi gì khác");
            }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                auth.ForgetDevice(User);
                Assert.IsNull(store.Find(User));
                Assert.IsFalse(auth.CanRelogin || auth.UsesToken || auth.Remembers(User));

                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                // Bỏ tick Ghi nhớ đăng nhập: máy thôi giữ mã, phiên vẫn tự nối lại được bằng nó.
                auth.StopRemembering(User);
                Assert.IsNull(store.Find(User));
                Assert.IsTrue(auth.CanRelogin && auth.UsesToken);
                // Hết phiên: mã còn ghi nhớ thì giữ, mã chỉ của phiên thì bỏ ở server.
                auth.ForgetLogin();
                Assert.IsFalse(auth.CanRelogin);
                auth.ForgetLogin();
                PingAndFinish(net, host);
                CollectionAssert.AreEqual(LoginTokenMessages.Forget(User, DeviceToken), forgets[0]);
                CollectionAssert.AreEqual(LoginTokenMessages.Forget(User, NewerToken), forgets[1]);
            }
        }

        /// <summary>Đăng xuất: ForgetDevice xếp hàng ngay trước khi đóng kết nối vẫn phải tới server (<see cref="GameConnection.CloseFlushTimeout"/>).</summary>
        [Test]
        public void Logging_out_delivers_the_forget_before_the_connection_closes()
        {
            byte[] forget = null;
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                await PasswordThenToken(c, DeviceToken);
                forget = await NextOf(c, Opcodes.C2S.ForgetDevice, "gói gửi ngay trước khi đóng");
                await UntilClosed(c);
            }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                auth.StopRemembering(User);
                // Như GameApp.Logout: hết phiên rồi đóng kết nối liền.
                auth.ForgetLogin();
                net.Disconnect();
                Run(host.Done);
                CollectionAssert.AreEqual(LoginTokenMessages.Forget(User, DeviceToken), forget);
            }
        }

        [Test]
        public void A_remembered_token_survives_the_end_of_the_session()
        {
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                await PasswordThenToken(c, DeviceToken);
                await c.NextIsPing("đăng xuất khi máy ghi nhớ: không gửi ForgetDevice");
            }))
            using (var net = new NetClient(host.Uri))
            {
                var store = new MemoryLoginTokenStore();
                RemoteAuthService auth = TokenAuth(net, store);
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                auth.ForgetLogin();
                Assert.IsFalse(auth.CanRelogin, "hết phiên");
                Assert.AreEqual(DeviceToken, store.Find(User));
                Assert.IsTrue(auth.Remembers(User), "màn Đăng nhập vẫn vào được bằng mã");
                PingAndFinish(net, host);
            }
        }

        [Test]
        public void Without_a_token_store_nothing_changes()
        {
            using (var host = new FakeHost(async c =>
            {
                await Greet(c);
                CollectionAssert.AreEqual(AuthMessages.Login(User, Pass), await c.NextLogin());
                await c.Send(Opcodes.S2C.LoginResult, LoginOk);
                await c.NextIsPing("không có nơi giữ mã: không xin mã");
            }))
            using (var net = new NetClient(host.Uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                Assert.IsTrue(NetKit.Run(net, () => auth.Login(User, Pass)).Ok);
                Assert.AreEqual(Pass, HeldPassword(auth));
                Assert.IsTrue(auth.CanRelogin && !auth.UsesToken && !auth.Remembers(User));
                AuthResult remembered = NetKit.Run(net, () => auth.LoginRemembered(User));
                Assert.IsTrue(!remembered.Ok && remembered.PasswordNeeded);
                PingAndFinish(net, host);
            }
        }

        /// <summary>Trên server thật: đăng nhập bằng mật khẩu lấy mã, kết nối mới vào bằng mã, bỏ ghi nhớ thì mã hết dùng.</summary>
        [Test]
        public void Live_a_device_token_logs_in_until_it_is_forgotten()
        {
            ServerUri uri = NetKit.LiveUri();
            string user = NetKit.NewUser();
            var store = new MemoryLoginTokenStore();
            using (var net = new NetClient(uri))
            {
                RemoteAuthService auth = TokenAuth(net, store);
                AuthResult reg = NetKit.Run(net, () => auth.Register(new RegisterForm
                {
                    Username = user, Password = Pass, Confirm = Pass, FullName = "Nguyễn Văn An", BirthDate = new DateTime(2000, 1, 31), Email = user + "@gmail.com",
                }));
                Assert.IsTrue(reg.Ok, reg.Error);
                Assert.IsNull(store.Find(user), "đăng ký chưa xin mã: màn Đăng nhập đăng nhập lại rồi mới xin");
                AuthResult r = NetKit.Run(net, () => auth.Login(user, Pass));
                Assert.IsTrue(r.Ok, r.Error);
                Assert.AreEqual(Opcodes.ProtocolVersion, net.ServerVersion);
                Assert.AreEqual(64, (store.Find(user) ?? "").Length, "server cấp mã 64 chữ số hex");
                Assert.IsNull(HeldPassword(auth));
            }
            string token = store.Find(user);
            using (var net = new NetClient(uri))
            {
                RemoteAuthService auth = TokenAuth(net, store);
                AuthResult r = NetKit.Run(net, () => auth.LoginRemembered(user));
                Assert.IsTrue(r.Ok, r.Error);
                Assert.AreEqual(user, r.Session.Username);
                Assert.IsEmpty(NetKit.Run(net, () => auth.Characters(r.Session)), "đã đăng nhập: hỏi được nhân vật");
                Assert.AreEqual(token, store.Find(user), "mã dùng lại nhiều lần");

                // Bỏ ghi nhớ trên chính kết nối này rồi thử lại mã cũ: server đã xoá.
                auth.ForgetDevice(user);
                Assert.IsNull(store.Find(user));
                var copy = new MemoryLoginTokenStore();
                copy.Save(user, token);
                RemoteAuthService thief = TokenAuth(net, copy);
                AuthResult refused = NetKit.Run(net, () => thief.LoginRemembered(user));
                Assert.IsTrue(!refused.Ok && refused.PasswordNeeded, refused.Error);
                Assert.IsNull(copy.Find(user));
            }
        }
    }
}
