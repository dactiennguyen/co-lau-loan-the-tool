using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Net;
using Games.Core.Text;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// GameConnection với một server giả chạy trong test (TcpListener ở 127.0.0.1, cổng ngẫu nhiên): bắt tay, Ping/Pong,
    /// gói bị cắt nhỏ, Error/Kicked, server đóng. Test viết đồng bộ vì Unity Test Framework 1.1 chưa chạy test async.
    /// </summary>
    public partial class NetConnectionTests
    {
        static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

        /// <summary>Server giả: nhận một kết nối, chạy <paramref name="script"/> với luồng của nó.</summary>
        sealed class FakeServer : IDisposable
        {
            readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
            public readonly Task Done;
            public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
            public ServerUri Uri => ServerUri.Parse($"tcp://127.0.0.1:{Port}");

            /// <param name="connections">Số kết nối nhận lần lượt, mỗi kết nối chạy <paramref name="script"/> một lần.</param>
            public FakeServer(Func<NetworkStream, Task> script, int connections = 1)
            {
                _listener.Start();
                Done = Task.Run(async () =>
                {
                    for (int i = 0; i < connections; i++)
                    {
                        using (TcpClient c = await _listener.AcceptTcpClientAsync().ConfigureAwait(false))
                        using (NetworkStream s = c.GetStream())
                        {
                            await script(s).ConfigureAwait(false);
                        }
                    }
                });
            }

            public void Dispose() => _listener.Stop();
        }

        static async Task<Frame> ReadFrame(Stream s, FrameDecoder d, Queue<Frame> pending)
        {
            var buf = new byte[1024];
            while (pending.Count == 0)
            {
                int n = await s.ReadAsync(buf, 0, buf.Length).ConfigureAwait(false);
                if (n == 0) throw new IOException("client đóng");
                var got = new List<Frame>();
                d.Feed(buf, 0, n, got);
                foreach (Frame f in got) pending.Enqueue(f);
            }
            return pending.Dequeue();
        }

        static Task Write(Stream s, int opcode, byte[] payload)
        {
            byte[] b = FrameCodec.Encode(opcode, payload);
            return s.WriteAsync(b, 0, b.Length);
        }

        static byte[] Welcome(string name) => new PacketWriter().U16(Opcodes.ProtocolVersion).Str(name).ToArray();

        static T Run<T>(Task<T> t) => t.GetAwaiter().GetResult();
        static void Run(Task t) => t.GetAwaiter().GetResult();

        [Test]
        public void HandshakePingAndServerClose()
        {
            using (var server = new FakeServer(async s =>
            {
                var d = new FrameDecoder();
                var q = new Queue<Frame>();
                Frame hello = await ReadFrame(s, d, q);
                Assert.AreEqual(Opcodes.C2S.Hello, hello.Opcode);
                CollectionAssert.AreEqual(new byte[] { 0, Opcodes.ProtocolVersion }, hello.Payload);
                await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));

                Frame ping = await ReadFrame(s, d, q);
                Assert.AreEqual(Opcodes.C2S.Ping, ping.Opcode);
                // Pong gửi từng byte: client phải tự ghép lại.
                byte[] pong = FrameCodec.Encode(Opcodes.S2C.Pong, ping.Payload);
                foreach (byte b in pong)
                {
                    await s.WriteAsync(new[] { b }, 0, 1);
                    await s.FlushAsync();
                }
                await Write(s, Opcodes.S2C.Kicked, new PacketWriter().Str("Nhân vật đã vào game ở nơi khác").ToArray());
            }))
            using (var conn = new GameConnection())
            {
                string closedWith = null;
                conn.Closed += r => closedWith = r;
                Run(conn.ConnectAsync(server.Uri, Wait));
                Assert.AreEqual(ConnectionState.Connected, conn.State);
                Assert.AreEqual("Thử", conn.ServerName);
                Assert.AreEqual(Opcodes.ProtocolVersion, conn.ServerVersion);

                uint nonce = conn.Ping();
                Frame pongFrame = Run(conn.WaitForAsync(Opcodes.S2C.Pong, Wait));
                Assert.AreEqual(nonce, SessionMessages.Pong(pongFrame.Payload));

                Frame kicked = Run(conn.WaitForAsync(Opcodes.S2C.Kicked, Wait));
                Assert.AreEqual("Nhân vật đã vào game ở nơi khác", SessionMessages.Reason(kicked.Payload));
                Run(server.Done);
                SpinWait.SpinUntil(() => conn.State == ConnectionState.Closed, Wait);
                Assert.AreEqual(ConnectionState.Closed, conn.State);
                Assert.AreEqual("Nhân vật đã vào game ở nơi khác", conn.CloseReason);
                Assert.AreEqual(conn.CloseReason, closedWith);
                Assert.IsFalse(conn.Send(Opcodes.C2S.Ping, SessionMessages.Ping(1)));
            }
        }

        /// <summary>
        /// Server đóng kèm câu báo (gói Kicked hay Error, ví dụ tài khoản bị khoá) khác đứt mạng: <see cref="NetClient.ByServer"/> để màn Đăng nhập hiện
        /// hộp thông báo với nguyên câu của server thay cho dòng "Mất kết nối máy chủ: …".
        /// </summary>
        [Test]
        public void NetClientTellsAKickFromADrop()
        {
            const string locked = "Tài khoản đã bị khoá tới 14:30 05/12/2026. Lý do: thử";
            // together: Kicked chung một lần ghi với Welcome, tới trong lần đọc của bắt tay (CI 04/12 bắt được đúng cảnh này).
            foreach ((bool kick, bool together) in new[] { (true, false), (true, true), (false, false) })
            {
                using (var server = new FakeServer(async s =>
                {
                    await ReadFrame(s, new FrameDecoder(), new Queue<Frame>());
                    byte[] welcome = FrameCodec.Encode(Opcodes.S2C.Welcome, Welcome("Thử"));
                    byte[] kicked = FrameCodec.Encode(Opcodes.S2C.Kicked, new PacketWriter().Str(locked).ToArray());
                    if (together)
                    {
                        var both = new byte[welcome.Length + kicked.Length];
                        Buffer.BlockCopy(welcome, 0, both, 0, welcome.Length);
                        Buffer.BlockCopy(kicked, 0, both, welcome.Length, kicked.Length);
                        await s.WriteAsync(both, 0, both.Length);
                    }
                    else
                    {
                        await s.WriteAsync(welcome, 0, welcome.Length);
                        if (kick)
                        {
                            await s.FlushAsync();
                            await Task.Delay(50);
                            await s.WriteAsync(kicked, 0, kicked.Length);
                        }
                    }
                    await s.FlushAsync();
                }))
                using (var net = new NetClient(server.Uri))
                {
                    string closed = null;
                    net.Closed += r => closed = r;
                    Assert.IsTrue(Run(net.EnsureConnectedAsync()));
                    DateTime until = DateTime.UtcNow + Wait;
                    while (closed == null && DateTime.UtcNow < until)
                    {
                        net.Pump();
                        Thread.Sleep(5);
                    }
                    Assert.IsNotNull(closed, kick ? "bị đẩy" : "server đóng");
                    Assert.AreEqual(kick, net.Kicked, "gói Kicked");
                    Assert.AreEqual(kick, net.ByServer, together ? "Kicked chung lần đọc với Welcome" : "Kicked gói riêng");
                    // games/README.md#kết-nối-lại: bị đẩy ra thì không tự nối lại (đánh nhau với máy kia), server đóng im lặng thì có.
                    Assert.AreEqual(kick ? CloseCause.Server : CloseCause.Transport, net.LastCause);
                    if (kick) Assert.AreEqual(locked, closed);
                    net.Disconnect();
                    Assert.IsFalse(net.ByServer || net.Kicked, "đóng từ phía client thì xoá cờ");
                    Assert.AreEqual(CloseCause.Client, net.LastCause, "đăng xuất, đổi chế độ: không nối lại");
                }
            }
        }

        [Test]
        public void ASilentServerTimesOut()
        {
            var release = new TaskCompletionSource<bool>();
            using (var server = new FakeServer(async s =>
            {
                await ReadFrame(s, new FrameDecoder(), new Queue<Frame>());
                await release.Task.ConfigureAwait(false); // nhận Hello rồi im lặng
            }))
            using (var conn = new GameConnection())
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var e = Assert.Throws<TimeoutException>(() => Run(conn.ConnectAsync(server.Uri, TimeSpan.FromSeconds(1))));
                Assert.Less(watch.Elapsed.TotalSeconds, 4, "hết giờ đúng hạn, không treo");
                StringAssert.Contains("sau 1 s", e.Message);
                Assert.AreEqual(ConnectionState.Closed, conn.State);
                release.SetResult(true);
            }
        }

        [Test]
        public void ARequestThatTimesOutDoesNotAnswerTheNextOne()
        {
            var router = new PacketRouter();
            var requests = new NetRequests((op, payload) => true, router) { Timeout = TimeSpan.FromMilliseconds(50) };
            Task<Frame> first = requests.Request(Opcodes.C2S.Login, new byte[0], Opcodes.S2C.LoginResult);
            Assert.Throws<TimeoutException>(() => Run(first));
            requests.Sweep();
            requests.Timeout = TimeSpan.FromSeconds(5);
            Task<Frame> second = requests.Request(Opcodes.C2S.Login, new byte[0], Opcodes.S2C.LoginResult);
            int handlers = 0;
            router.Unhandled += _ => handlers++;
            router.Dispatch(new Frame(Opcodes.S2C.LoginResult, new byte[] { 0, 0, 0 }));
            Assert.IsTrue(second.IsCompleted);
            router.Dispatch(new Frame(Opcodes.S2C.LoginResult, new byte[] { 0, 0, 0 }));
            Assert.AreEqual(1, handlers, "không còn handler cũ nào giữ mã LoginResult");
        }

        /// <summary>
        /// Server trả Error thay cho Welcome vì lý do không phải số giao thức (bản game đã cũ, server đầy, quá nhiều kết nối): là lời từ
        /// chối của server, không chào lại bằng số cũ (lần chào lại mà lọt thì phiên lặng lẽ chạy bằng giao thức cũ).
        /// </summary>
        [Test]
        public void ErrorInsteadOfWelcomeIsARejection()
        {
            var hellos = new List<int>();
            using (var server = new FakeServer(async s =>
            {
                Frame hello = await ReadFrame(s, new FrameDecoder(), new Queue<Frame>());
                lock (hellos) hellos.Add(new PacketReader(hello.Payload).U16());
                await Write(s, Opcodes.S2C.Error, new PacketWriter().Str("Phiên bản game đã cũ, vui lòng cập nhật bản mới (server dùng giao thức 3)").ToArray());
            }))
            using (var conn = new GameConnection())
            {
                var e = Assert.Throws<ServerRejectedException>(() => Run(conn.ConnectAsync(server.Uri, Wait)));
                StringAssert.Contains("Phiên bản game đã cũ", e.Message);
                Assert.AreEqual(ConnectionState.Closed, conn.State);
                Assert.AreEqual(CloseCause.Server, conn.Cause);
                Run(server.Done);
                CollectionAssert.AreEqual(new[] { Opcodes.ProtocolVersion }, hellos, "chỉ chào một lần");
            }
        }

        /// <summary>
        /// Server cũ từ chối số giao thức, rồi lần chào lại bằng số cũ không tới nơi (không nối được): đó là lỗi mạng như mọi lần nối
        /// hỏng (tự nối lại còn thử tiếp), không phải lời từ chối của server.
        /// </summary>
        [Test]
        public void AFailedSecondGreetingIsANetworkFailure()
        {
            Assert.Less(Opcodes.MinServerProtocol, Opcodes.ProtocolVersion, "khi hai số bằng nhau thì bỏ test này cùng đoạn chào lại");
            const string refusal = ServerTextSpec.Session.UnsupportedProtocol + " (server dùng 18)";
            FakeServer server = null;
            server = new FakeServer(async s =>
            {
                await ReadFrame(s, new FrameDecoder(), new Queue<Frame>());
                // Thôi nghe trước khi trả lời: lần nối lại của client chắc chắn không tới nơi.
                server.Dispose();
                await Write(s, Opcodes.S2C.Error, new PacketWriter().Str(refusal).ToArray());
            });
            // Địa chỉ đọc trước khi server thôi nghe.
            ServerUri uri = server.Uri;
            using (server)
            using (var conn = new GameConnection())
            {
                Exception e = Assert.Catch(() => Run(conn.ConnectAsync(uri, Wait)));
                Assert.IsNotInstanceOf<ServerRejectedException>(e);
                Assert.AreEqual(ConnectionState.Closed, conn.State);
                Assert.AreEqual(CloseCause.Transport, conn.Cause);
                Run(server.Done);
            }
        }

        /// <summary>Như trên khi lần chào lại nối được mà server im lặng: hai lần chào dùng chung một hạn nối, hết hạn thì báo hết giờ
        /// nối.</summary>
        [Test]
        public void ASilentSecondGreetingTimesOutWithinOneBudget()
        {
            Assert.Less(Opcodes.MinServerProtocol, Opcodes.ProtocolVersion, "khi hai số bằng nhau thì bỏ test này cùng đoạn chào lại");
            const string refusal = ServerTextSpec.Session.UnsupportedProtocol + " (server dùng 18)";
            int greetings = 0;
            var release = new TaskCompletionSource<bool>();
            using (var server = new FakeServer(async s =>
            {
                await ReadFrame(s, new FrameDecoder(), new Queue<Frame>());
                if (Interlocked.Increment(ref greetings) == 1)
                {
                    await Write(s, Opcodes.S2C.Error, new PacketWriter().Str(refusal).ToArray());
                    return;
                }
                await release.Task.ConfigureAwait(false); // nhận Hello số cũ rồi im lặng
            }, 2))
            using (var conn = new GameConnection())
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                Assert.Throws<TimeoutException>(() => Run(conn.ConnectAsync(server.Uri, TimeSpan.FromSeconds(2))));
                Assert.Less(watch.Elapsed.TotalSeconds, 6, "một hạn nối cho cả hai lần chào, không treo");
                Assert.AreEqual(ConnectionState.Closed, conn.State);
                Assert.AreEqual(CloseCause.Transport, conn.Cause);
                Assert.AreEqual(2, Volatile.Read(ref greetings), "đã chào lại bằng số cũ");
                release.SetResult(true);
            }
        }

        /// <summary>
        /// Server chưa lên số giao thức của bản game (đang chạy <see cref="Opcodes.MinServerProtocol"/>): từ chối Hello số mới bằng Error
        /// rồi đóng; client nối lại, chào bằng số cũ và chơi tiếp với số đó (<see cref="GameConnection.ServerVersion"/>).
        /// </summary>
        [Test]
        public void AnOlderServerIsGreetedAgainWithItsProtocol()
        {
            Assert.Less(Opcodes.MinServerProtocol, Opcodes.ProtocolVersion, "khi hai số bằng nhau thì bỏ test này cùng đoạn chào lại");
            using (var server = new FakeServer(async s =>
            {
                var d = new FrameDecoder();
                var q = new Queue<Frame>();
                Frame hello = await ReadFrame(s, d, q);
                int version = new PacketReader(hello.Payload).U16();
                if (version > Opcodes.MinServerProtocol)
                {
                    // Câu accounts.unsupported_protocol của server, số ở cuối là số của server.
                    await Write(s, Opcodes.S2C.Error, new PacketWriter().Str(ServerTextSpec.Session.UnsupportedProtocol + " (server dùng 18)").ToArray());
                    return;
                }
                // Welcome nhắc lại đúng số client chào.
                await Write(s, Opcodes.S2C.Welcome, new PacketWriter().U16(version).Str("Cũ").ToArray());
                Frame ping = await ReadFrame(s, d, q);
                await Write(s, Opcodes.S2C.Pong, ping.Payload);
            }, 2))
            using (var conn = new GameConnection())
            {
                Run(conn.ConnectAsync(server.Uri, Wait));
                Assert.AreEqual(ConnectionState.Connected, conn.State);
                Assert.AreEqual(Opcodes.MinServerProtocol, conn.ServerVersion);
                Assert.AreEqual("Cũ", conn.ServerName);
                Assert.IsNull(conn.CloseReason, "lời từ chối của lần chào đầu không còn");
                uint nonce = conn.Ping();
                Frame pong = Run(conn.WaitForAsync(Opcodes.S2C.Pong, Wait));
                Assert.AreEqual(nonce, SessionMessages.Pong(pong.Payload));
                Run(server.Done);
            }
        }

        /// <summary>
        /// Client tự đóng chỉ chờ luồng ghi khi còn gói chưa ghi xong (<see cref="GameConnection.Unsent"/>): kết nối không còn gì chờ gửi
        /// thì đóng ngay, không giữ luồng chính.
        /// </summary>
        [Test]
        public void AnIdleConnectionHasNothingToFlushOnClose()
        {
            using (var server = new FakeServer(async s =>
            {
                var d = new FrameDecoder();
                var q = new Queue<Frame>();
                await ReadFrame(s, d, q);
                await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));
                Frame ping = await ReadFrame(s, d, q);
                await Write(s, Opcodes.S2C.Pong, ping.Payload);
                try { await ReadFrame(s, d, q); } catch (IOException) { }
            }))
            using (var conn = new GameConnection())
            {
                Run(conn.ConnectAsync(server.Uri, Wait));
                Assert.AreEqual(0, conn.Unsent);
                conn.Ping();
                Run(conn.WaitForAsync(Opcodes.S2C.Pong, Wait));
                Assert.IsTrue(SpinWait.SpinUntil(() => conn.Unsent == 0, Wait), "gói đã ghi xong thì không còn tính là đang chờ gửi");
                conn.Close();
                Assert.AreEqual(CloseCause.Client, conn.Cause);
                Assert.IsFalse(conn.Send(Opcodes.C2S.Ping, SessionMessages.Ping(2)));
                Assert.AreEqual(0, conn.Unsent, "gói không vào được hàng gửi thì không tính");
                Run(server.Done);
            }
        }

        /// <summary>Welcome mang số khác số client vừa chào: không chơi tiếp với số không rõ.</summary>
        [Test]
        public void WelcomeWithAnotherVersionIsAMismatch()
        {
            using (var server = new FakeServer(async s =>
            {
                await ReadFrame(s, new FrameDecoder(), new Queue<Frame>());
                await Write(s, Opcodes.S2C.Welcome, new PacketWriter().U16(Opcodes.ProtocolVersion + 1).Str("Lạ").ToArray());
            }))
            using (var conn = new GameConnection())
            {
                Assert.Throws<ServerRejectedException>(() => Run(conn.ConnectAsync(server.Uri, Wait)));
                Assert.AreEqual(ConnectionState.Closed, conn.State);
                Run(server.Done);
            }
        }

        [Test]
        public void PumpDeliversFramesInOrderOnTheCallingThread()
        {
            using (var server = new FakeServer(async s =>
            {
                await ReadFrame(s, new FrameDecoder(), new Queue<Frame>());
                await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));
                for (int i = 0; i < 50; i++) await Write(s, Opcodes.S2C.Notice, new PacketWriter().U32((uint)i).ToArray());
                await Task.Delay(200);
            }))
            using (var conn = new GameConnection())
            {
                Run(conn.ConnectAsync(server.Uri, Wait));
                var router = new PacketRouter();
                var got = new List<uint>();
                int thread = Environment.CurrentManagedThreadId;
                router.On(Opcodes.S2C.Notice, f =>
                {
                    Assert.AreEqual(thread, Environment.CurrentManagedThreadId);
                    got.Add(f.Reader().U32());
                });
                DateTime until = DateTime.UtcNow + Wait;
                while (got.Count < 50 && DateTime.UtcNow < until)
                {
                    conn.Pump(router);
                    Thread.Sleep(5);
                }
                Assert.AreEqual(50, got.Count);
                for (int i = 0; i < 50; i++) Assert.AreEqual((uint)i, got[i]);
                Run(server.Done);
            }
        }

        /// <summary>
        /// Luồng chính không lấy gói ra (Android tắt màn hình): hàng đầy thì đóng như đứt mạng (app tự nối lại) và bỏ cả hàng, không
        /// gom mãi hay bỏ lẻ gói; NetClient báo đóng ngay ở lần Pump sau.
        /// </summary>
        [Test]
        public void AFullInboxClosesAsATransportDrop()
        {
            const int cap = 16;
            var release = new TaskCompletionSource<bool>();
            using (var server = new FakeServer(async s =>
            {
                var d = new FrameDecoder();
                var q = new Queue<Frame>();
                await ReadFrame(s, d, q);
                await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));
                await ReadFrame(s, d, q); // bắt tay xong hẳn rồi mới dồn gói, để không gói nào tới chung lần đọc với Welcome
                try
                {
                    for (int i = 0; i < cap * 4; i++) await Write(s, Opcodes.S2C.Notice, new PacketWriter().U32((uint)i).ToArray());
                }
                catch (Exception)
                {
                    // client đã đóng giữa chừng
                }
                await release.Task.ConfigureAwait(false);
            }))
            using (var net = new NetClient(server.Uri, () => new GameConnection { MaxInbox = cap }))
            {
                string closed = null;
                net.Closed += r => closed = r;
                Assert.IsTrue(Run(net.EnsureConnectedAsync()));
                Assert.IsTrue(net.Send(Opcodes.C2S.Ping, SessionMessages.Ping(1)));
                Assert.IsTrue(SpinWait.SpinUntil(() => net.State == ConnectionState.Closed, Wait), "hàng đầy: đóng");
                int delivered = 0;
                net.Router.On(Opcodes.S2C.Notice, _ => delivered++);
                // State thành Closed trước khi GameConnection bắn Closed (luồng đọc): Pump tới khi NetClient báo đóng.
                Assert.IsTrue(SpinWait.SpinUntil(() =>
                {
                    net.Pump();
                    return closed != null;
                }, Wait), "báo đóng");
                Assert.AreEqual(0, delivered, "gói cũ bỏ cả hàng: app nối lại và nhận lại từ đầu");
                Assert.AreEqual(L.F("net.error.inbox_full", ("count", cap)), closed);
                Assert.AreEqual(CloseCause.Transport, net.LastCause, "tự nối lại như đứt mạng");
                release.SetResult(true);
            }
        }

        /// <summary>Giờ gửi Ping ghi trước khi gói đi: Pong về trước khi Ping() trả về vẫn ghép được, không để lại gói chờ mãi.</summary>
        [Test]
        public void PingRecordsTheSendTimeBeforeTheFrameLeaves()
        {
            GameConnection conn = null;
            int pendingWhenArrived = -1;
            var release = new TaskCompletionSource<bool>();
            using (var server = new FakeServer(async s =>
            {
                var d = new FrameDecoder();
                var q = new Queue<Frame>();
                await ReadFrame(s, d, q);
                await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));
                Frame ping = await ReadFrame(s, d, q);
                pendingWhenArrived = conn.Meter.Pending;
                await Write(s, Opcodes.S2C.Pong, ping.Payload);
                await release.Task.ConfigureAwait(false);
            }))
            using (conn = new GameConnection())
            {
                conn.Ping();
                Assert.AreEqual(0, conn.Meter.Pending, "chưa nối: không ghi giờ gửi");
                Run(conn.ConnectAsync(server.Uri, Wait));
                uint nonce = conn.Ping();
                Frame pong = Run(conn.WaitForAsync(Opcodes.S2C.Pong, Wait));
                Assert.AreEqual(nonce, SessionMessages.Pong(pong.Payload));
                Assert.AreEqual(1, pendingWhenArrived, "Ping tới server thì giờ gửi đã ghi");
                Assert.AreEqual(0, conn.Meter.Pending, "Pong ghép với giờ gửi");
                Assert.GreaterOrEqual(conn.Meter.LastRtt, 0);
                release.SetResult(true);
            }
        }

        /// <summary>App quay lại mà socket đã chết không báo lỗi (đổi mạng, NAT quên): gói thử không được trả lời thì đóng như
        /// đứt mạng, có trả lời thì giữ (games/README.md#kết-nối-lại).</summary>
        [Test]
        public void AnUnansweredProbeClosesAsATransportDrop()
        {
            foreach (bool answer in new[] { false, true })
            {
                var release = new TaskCompletionSource<bool>();
                using (var server = new FakeServer(async s =>
                {
                    var d = new FrameDecoder();
                    var q = new Queue<Frame>();
                    await ReadFrame(s, d, q);
                    await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));
                    if (answer)
                    {
                        Frame ping = await ReadFrame(s, d, q);
                        await Write(s, Opcodes.S2C.Pong, ping.Payload);
                    }
                    await release.Task.ConfigureAwait(false);
                }))
                using (var conn = new GameConnection())
                {
                    Run(conn.ConnectAsync(server.Uri, Wait));
                    conn.Probe(TimeSpan.FromMilliseconds(300));
                    Assert.IsTrue(conn.Watch.Probing || answer);
                    bool closed = SpinWait.SpinUntil(() => conn.State == ConnectionState.Closed, TimeSpan.FromSeconds(answer ? 1 : 5));
                    Assert.AreEqual(!answer, closed, answer ? "có Pong: còn sống" : "không trả lời: đóng");
                    if (!answer)
                    {
                        Assert.AreEqual(CloseCause.Transport, conn.Cause);
                        Assert.AreEqual(L.T("net.error.probe_expired"), conn.CloseReason);
                    }
                    release.SetResult(true);
                }
            }
        }

        /// <summary>Trong trận (ngoài bản đồ) mạng chết im: Ping chỉ gửi khi cái trước có trả lời nên không đếm đủ ba lần; im lặng quá hạn là đóng.</summary>
        [Test]
        public void SilenceOutsideTheMapClosesAsATransportDrop()
        {
            foreach (bool answer in new[] { false, true })
            {
                var release = new TaskCompletionSource<bool>();
                using (var server = new FakeServer(async s =>
                {
                    var d = new FrameDecoder();
                    var q = new Queue<Frame>();
                    await ReadFrame(s, d, q);
                    await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));
                    if (answer)
                    {
                        Frame ping = await ReadFrame(s, d, q);
                        await Write(s, Opcodes.S2C.Pong, ping.Payload);
                    }
                    await release.Task.ConfigureAwait(false);
                }))
                using (var conn = new GameConnection { AutoPing = true, SilenceTimeout = TimeSpan.FromMilliseconds(500) })
                {
                    Run(conn.ConnectAsync(server.Uri, Wait));
                    // Có Pong: Ping sau cách 2 s, nên 1,2 s đầu không có gì phải chờ.
                    bool closed = SpinWait.SpinUntil(() => conn.State == ConnectionState.Closed, TimeSpan.FromSeconds(answer ? 1.2 : 5));
                    Assert.AreEqual(!answer, closed);
                    if (!answer) Assert.AreEqual(CloseCause.Transport, conn.Cause);
                    release.SetResult(true);
                }
            }
        }

        /// <summary>Tự nối lại đăng nhập bằng đúng tài khoản, mật khẩu của lần đăng nhập trước (chỉ trong bộ nhớ); quên rồi thì không gửi gì.</summary>
        [Test]
        public void ReloginSendsTheSameCredentials()
        {
            byte[] first = null, second = null;
            using (var server = new FakeServer(async s =>
            {
                var d = new FrameDecoder();
                var q = new Queue<Frame>();
                await ReadFrame(s, d, q);
                await Write(s, Opcodes.S2C.Welcome, Welcome("Thử"));
                byte[] ok = AuthMessages.AuthResult(new AuthReply(true, "tester01", "Người Thử", null));
                Frame login = await ReadFrame(s, d, q);
                Assert.AreEqual(Opcodes.C2S.Login, login.Opcode);
                first = login.Payload;
                await Write(s, Opcodes.S2C.LoginResult, ok);
                login = await ReadFrame(s, d, q);
                second = login.Payload;
                await Write(s, Opcodes.S2C.LoginResult, ok);
                await Task.Delay(200);
            }))
            using (var net = new NetClient(server.Uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                Assert.IsFalse(auth.CanRelogin);
                Assert.IsFalse(NetKit.Run(net, () => auth.Relogin()).Ok, "chưa đăng nhập: không có gì để dùng lại");
                Assert.IsTrue(NetKit.Run(net, () => auth.Login("tester01", "matkhau-12345")).Ok);
                Assert.IsTrue(auth.CanRelogin);
                AuthResult again = NetKit.Run(net, () => auth.Relogin());
                Assert.IsTrue(again.Ok, again.Error);
                CollectionAssert.AreEqual(AuthMessages.Login("tester01", "matkhau-12345"), first);
                CollectionAssert.AreEqual(first, second);
                auth.ForgetLogin();
                Assert.IsFalse(auth.CanRelogin, "đăng xuất, về màn Đăng nhập: quên mật khẩu");
            }
        }

        /// <summary>Chưa xác minh Gmail: đăng nhập lỗi kèm EmailVerify; mở app Gmail làm rớt mạng thì gửi mã tự đăng nhập lại trước.</summary>
        [Test]
        public void VerifyingLogsInAgainAfterADrop()
        {
            byte[] ask = new PacketWriter().U8(1).Str("nguyenvanan@gmail.com").U8(6).U8(0).U16(0).ToArray();
            byte[] refused = AuthMessages.AuthResult(new AuthReply(false, null, null, "Hãy cập nhật bản game"));
            byte[] answer = new PacketWriter().U8(EmailVerifyAnswer.Code).U8(1).Str("Đã xác minh Gmail").U16(0).ToArray();
            var got = new List<int>();
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            // Hai kết nối: lần đầu đứt lúc đang chờ trả lời mã; lần sau đăng nhập lại rồi nhận mã.
            Task server = Task.Run(async () =>
            {
                for (int i = 0; i < 2; i++)
                    using (TcpClient c = await listener.AcceptTcpClientAsync().ConfigureAwait(false))
                    using (NetworkStream s = c.GetStream())
                    {
                        var d = new FrameDecoder();
                        var q = new Queue<Frame>();
                        await ReadFrame(s, d, q).ConfigureAwait(false);
                        await Write(s, Opcodes.S2C.Welcome, Welcome("Thử")).ConfigureAwait(false);
                        got.Add((await ReadFrame(s, d, q).ConfigureAwait(false)).Opcode);
                        await Write(s, Opcodes.S2C.EmailVerify, ask).ConfigureAwait(false);
                        await Write(s, Opcodes.S2C.LoginResult, refused).ConfigureAwait(false);
                        if (i == 0)
                        {
                            await ReadFrame(s, d, q).ConfigureAwait(false); // nhận gói mã rồi đứt, không trả lời
                            continue;
                        }
                        got.Add((await ReadFrame(s, d, q).ConfigureAwait(false)).Opcode);
                        await Write(s, Opcodes.S2C.EmailVerifyResult, answer).ConfigureAwait(false);
                        await Task.Delay(200).ConfigureAwait(false);
                    }
            });
            using (var net = new NetClient(ServerUri.Parse($"tcp://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}")))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult r = NetKit.Run(net, () => auth.Login("tester01", "matkhau-12345"));
                Assert.IsFalse(r.Ok);
                Assert.IsTrue(r.Verify != null && r.Verify.Required);
                StringAssert.DoesNotContain("cập nhật", r.Error, "câu của server là cho bản cũ");
                Assert.IsFalse(auth.CanRelogin, "chưa vào được thì không có phiên để nối lại");
                // Không chờ client biết đã đứt: gửi mã ngay, lần đầu hỏng thì tự nối lại và gửi lại.
                EmailVerifyAnswer a = NetKit.Run(net, () => auth.ConfirmVerifyCode("012345"));
                Assert.IsTrue(a.Ok && a.Step == EmailVerifyAnswer.Code, a.Text);
                CollectionAssert.AreEqual(new[] { Opcodes.C2S.Login, Opcodes.C2S.Login, Opcodes.C2S.EmailVerifyCode }, got);
            }
            listener.Stop();
        }

        [Test]
        public void NothingListeningFailsQuickly()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            using (var conn = new GameConnection())
            {
                Assert.Catch<Exception>(() => Run(conn.ConnectAsync(ServerUri.Parse($"tcp://127.0.0.1:{port}"), Wait)));
                Assert.AreEqual(ConnectionState.Closed, conn.State);
                StringAssert.Contains("Không kết nối được", conn.CloseReason);
            }
        }
    }
}
