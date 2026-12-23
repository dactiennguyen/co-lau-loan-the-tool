using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Đồ dùng chung cho test mạng (tên kết thúc bằng Tests để project dotnet/NetTests biên dịch cùng).</summary>
    static class NetKit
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

        /// <summary>
        /// Đăng nhập cổng quản trị của game-server (game-server/docs/rules/admin.md#bảo-mật): POST /auth/login lấy access
        /// token (JWT, 15 phút), gửi kèm mỗi request dạng <c>Authorization: Bearer</c>. Cổng không nhận HTTP Basic nữa.
        /// </summary>
        public static AuthenticationHeaderValue AdminBearer(string adminUri, string user, string password)
        {
            static string Str(string v) => "\"" + v.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) })
            {
                string json = "{\"username\":" + Str(user) + ",\"password\":" + Str(password) + "}";
                HttpResponseMessage r = http.PostAsync(adminUri.TrimEnd('/') + "/api/v1/admin/auth/login",
                    new StringContent(json, Encoding.UTF8, "application/json")).GetAwaiter().GetResult();
                string body = r.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                Assert.IsTrue(r.IsSuccessStatusCode, $"POST /auth/login {(int)r.StatusCode}: {body}");
                Match m = Regex.Match(body, "\"accessToken\"\\s*:\\s*\"([^\"]+)\"");
                Assert.IsTrue(m.Success, "POST /auth/login không trả accessToken");
                return new AuthenticationHeaderValue("Bearer", m.Groups[1].Value);
            }
        }

        public static T Run<T>(NetClient net, Func<Task<T>> start, int seconds = 15)
        {
            Task<T> task = null;
            Pump(net, () => task ??= start(), () => task.IsCompleted, seconds);
            return task.GetAwaiter().GetResult();
        }

        /// <summary>Pump tới khi <paramref name="done"/> đúng (gói server đã tới); hết giờ thì test hỏng.</summary>
        public static void Until(NetClient net, Func<bool> done, string what, int seconds = 10) => Pump(net, null, done, seconds, what);

        /// <summary>Như <see cref="Until(NetClient, Func{bool}, string, int)"/>, gọi <paramref name="start"/> trước, ngay trong vòng pump: việc
        /// không trả Task mà tự chạy tiếp sau <c>await</c> (fire-and-forget) phải bắt đầu ở đây, không thì phần chạy tiếp của nó rơi
        /// vào SynchronizationContext của Unity và không bao giờ chạy trong lúc test đang chờ.</summary>
        public static void Until(NetClient net, Action start, Func<bool> done, string what, int seconds = 10) => Pump(net, start, done, seconds, what);

        static void Pump(NetClient net, Action start, Func<bool> done, int seconds, string what = "server")
        {
            SynchronizationContext old = SynchronizationContext.Current;
            var ctx = new PumpContext();
            SynchronizationContext.SetSynchronizationContext(ctx);
            try
            {
                start?.Invoke();
                DateTime until = DateTime.UtcNow.AddSeconds(seconds);
                while (!done())
                {
                    if (DateTime.UtcNow > until) Assert.Fail($"Quá giờ chờ {what}");
                    ctx.Drain();
                    net.Pump();
                    Thread.Sleep(2);
                }
                ctx.Drain();
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(old);
            }
        }

        public static ServerUri LiveUri()
        {
            string text = Environment.GetEnvironmentVariable("GAME_SERVER_URI");
            if (string.IsNullOrEmpty(text)) Assert.Ignore("Chưa đặt GAME_SERVER_URI: bỏ qua phần nối server thật");
            return ServerUri.Parse(text);
        }

        public static string NewUser() => "t" + Guid.NewGuid().ToString("N").Substring(0, 12);

        /// <summary>Đăng ký tài khoản mới, tạo nhân vật rồi vào game.</summary>
        public static CharacterRecord NewCharacterInGame(NetClient net, RemoteAuthService auth)
        {
            string user = NewUser();
            const string pass = "matkhau-12345";
            AuthResult reg = Run(net, () => auth.Register(new RegisterForm
            {
                Username = user, Password = pass, Confirm = pass, FullName = "Nguyễn Văn An", BirthDate = new DateTime(2000, 1, 31), Email = user + "@gmail.com",
            }));
            Assert.IsTrue(reg.Ok, reg.Error);
            Assert.IsEmpty(Run(net, () => auth.Characters(reg.Session)));
            var c = new CharacterRecord
            {
                name = "Hiep" + user.Substring(1, 6).ToUpperInvariant(), serverId = "s1",
                appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
            };
            Assert.IsNull(Run(net, () => auth.CreateCharacter(reg.Session, c)));
            var list = Run(net, () => auth.Characters(reg.Session));
            Assert.AreEqual(1, list.Count);
            return list[0];
        }
    }
}
