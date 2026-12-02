using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// <see cref="RemoteAuthService"/> trên game server thật (bước 1): đăng ký, đăng nhập, vào game, tạo nhân vật. Các ca
    /// nối server chỉ chạy khi có <c>GAME_SERVER_URI</c> (như <see cref="NetLiveTests"/>); server cần
    /// <c>GAME_REGISTERS_PER_IP=0</c> để đăng ký nhiều lần.
    /// </summary>
    public class NetAuthTests
    {
        /// <summary>Chạy như trong Unity: tiếp nối của <c>await</c> và handler gói cùng chạy trên luồng test.</summary>
        sealed class PumpContext : SynchronizationContext
        {
            readonly ConcurrentQueue<(SendOrPostCallback, object)> _queue = new ConcurrentQueue<(SendOrPostCallback, object)>();
            public override void Post(SendOrPostCallback d, object state) => _queue.Enqueue((d, state));
            public void Drain()
            {
                while (_queue.TryDequeue(out var item)) item.Item1(item.Item2);
            }
        }

        static T Run<T>(NetClient net, Func<Task<T>> start, int seconds = 15)
        {
            SynchronizationContext old = SynchronizationContext.Current;
            var ctx = new PumpContext();
            SynchronizationContext.SetSynchronizationContext(ctx);
            try
            {
                Task<T> task = start();
                DateTime until = DateTime.UtcNow.AddSeconds(seconds);
                while (!task.IsCompleted)
                {
                    if (DateTime.UtcNow > until) Assert.Fail("Quá giờ chờ server");
                    ctx.Drain();
                    net.Pump();
                    Thread.Sleep(2);
                }
                ctx.Drain();
                return task.GetAwaiter().GetResult();
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(old);
            }
        }

        static ServerUri LiveUri()
        {
            string text = Environment.GetEnvironmentVariable("GAME_SERVER_URI");
            if (string.IsNullOrEmpty(text)) Assert.Ignore("Chưa đặt GAME_SERVER_URI: bỏ qua đăng nhập trên server thật");
            return ServerUri.Parse(text);
        }

        static string NewUser() => "t" + Guid.NewGuid().ToString("N").Substring(0, 12);

        [Test]
        public void An_unreachable_server_is_reported_on_the_form()
        {
            // Cổng 1 trên máy: không ai nghe, bị từ chối ngay.
            using (var net = new NetClient(ServerUri.Parse("tcp://127.0.0.1:1")) { ConnectTimeout = TimeSpan.FromSeconds(3) })
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult r = Run(net, () => auth.Login("tester01", "matkhau-12345"));
                Assert.IsFalse(r.Ok);
                StringAssert.StartsWith("Không kết nối được máy chủ", r.Error);
            }
        }

        [Test]
        public void Register_create_a_character_then_enter_the_game()
        {
            ServerUri uri = LiveUri();
            string user = NewUser();
            const string pass = "matkhau-12345";
            using (var net = new NetClient(uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult reg = Run(net, () => auth.Register(new RegisterForm
                {
                    Username = user,
                    Password = pass,
                    Confirm = pass,
                    FullName = "Nguyễn Văn An",
                    BirthDate = new DateTime(2000, 1, 31),
                    Email = user + "@gmail.com",
                }));
                Assert.IsTrue(reg.Ok, reg.Error);
                Assert.AreEqual(user, reg.Session.Username);

                List<CharacterRecord> none = Run(net, () => auth.Characters(reg.Session));
                Assert.IsEmpty(none, "tài khoản mới chưa có nhân vật");

                string name = "Hiệp " + user.Substring(1, 6).ToUpperInvariant().Replace('0', 'O');
                var look = new Appearance { gender = 1, face = 3, hair = 2, skin = 3, hairTint = 14, element = 2 };
                var c = new CharacterRecord { name = "  " + name + " ", serverId = "s1", appearance = look };
                string error = Run(net, () => auth.CreateCharacter(reg.Session, c));
                Assert.IsNull(error);
                Assert.AreEqual(name, c.name, "server bỏ khoảng trắng hai đầu");
                Assert.AreEqual(4, c.element, "hệ thứ 3 là Thủy (4)");

                string again = Run(net, () => auth.CreateCharacter(reg.Session, new CharacterRecord { name = "Khac " + name.Substring(5), serverId = "s1", appearance = look }));
                Assert.AreEqual("Tài khoản đã có nhân vật", again);

                List<CharacterRecord> list = Run(net, () => auth.Characters(reg.Session));
                Assert.AreEqual(1, list.Count);
                Assert.AreEqual(name, list[0].name);
                Assert.AreEqual(1, list[0].level);
                Assert.AreEqual("s1", list[0].serverId);
                CollectionAssert.AreEqual(RemoteAuthService.Choices(look), RemoteAuthService.Choices(list[0].appearance));
            }

            // Kết nối mới: sai mật khẩu báo trên form, đúng thì vào thẳng nhân vật đã tạo.
            using (var net = new NetClient(uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult bad = Run(net, () => auth.Login(user, "sai-mat-khau-1"));
                Assert.IsFalse(bad.Ok);
                Assert.AreEqual("Sai tên tài khoản hoặc mật khẩu", bad.Error);
                AuthResult ok = Run(net, () => auth.Login(user, pass));
                Assert.IsTrue(ok.Ok, ok.Error);
                List<CharacterRecord> list = Run(net, () => auth.Characters(ok.Session));
                Assert.AreEqual(1, list.Count);
                Assert.AreEqual(auth.Entered.Name, list[0].name);
            }
        }

        [Test]
        public void Server_rules_come_back_as_form_errors()
        {
            ServerUri uri = LiveUri();
            using (var net = new NetClient(uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult r = Run(net, () => auth.Register(new RegisterForm
                {
                    Username = "ab",
                    Password = "matkhau-12345",
                    Confirm = "matkhau-12345",
                    FullName = "Nguyễn Văn An",
                    BirthDate = new DateTime(2000, 1, 31),
                    Email = "nguyenvanan@gmail.com",
                }));
                Assert.IsFalse(r.Ok);
                Assert.AreEqual("Tên tài khoản từ 6 đến 50 ký tự!", r.Error);
                Assert.IsTrue(net.Connected, "lỗi luật không đóng kết nối");
            }
        }
    }
}
