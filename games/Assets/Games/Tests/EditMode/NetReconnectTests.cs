using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.Battle;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Players;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Đứt mạng giữa trận rồi tự nối lại trên server thật (<c>GAME_SERVER_URI</c> + cổng quản trị), qua một cổng trung gian cắt được
    /// mạng. Các bước nối lại là bản rút gọn của <c>GameApp.AppReconnectSteps</c> (GameApp không chạy ngoài Unity).
    /// games/README.md#kết-nối-lại
    /// </summary>
    public class NetReconnectTests
    {
        enum Link { Open, Silent, Refused }

        /// <summary>Cổng trung gian: <see cref="Link.Silent"/> giữ socket mà nuốt hết dữ liệu hai chiều (máy mất sóng, hai đầu đều chưa biết);
        /// <see cref="Link.Refused"/> thì kết nối mới bị đóng ngay.</summary>
        sealed class Relay : IDisposable
        {
            readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
            readonly ConcurrentBag<TcpClient> _sockets = new ConcurrentBag<TcpClient>();
            readonly ServerUri _server;
            volatile Link _link = Link.Open;
            int _refused;

            public Relay(ServerUri server)
            {
                _server = server;
                _listener.Start();
                _ = Accept();
            }

            public ServerUri Uri => ServerUri.Parse("tcp://127.0.0.1:" + ((IPEndPoint)_listener.LocalEndpoint).Port);
            public Link Link { get => _link; set => _link = value; }
            public int RefusedCount => Volatile.Read(ref _refused);

            async Task Accept()
            {
                try
                {
                    while (true)
                    {
                        TcpClient client = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
                        if (_link != Link.Open)
                        {
                            Interlocked.Increment(ref _refused);
                            client.Close();
                            continue;
                        }
                        var server = new TcpClient { NoDelay = true };
                        client.NoDelay = true;
                        await server.ConnectAsync(_server.Host, _server.Port).ConfigureAwait(false);
                        _sockets.Add(client);
                        _sockets.Add(server);
                        var cut = new bool[1];
                        _ = Copy(client, server, cut);
                        _ = Copy(server, client, cut);
                    }
                }
                catch (Exception e) when (e is ObjectDisposedException || e is SocketException || e is InvalidOperationException)
                {
                }
            }

            /// <summary>Đường đã mất dữ liệu một lần thì mất luôn, kể cả khi mạng có lại.</summary>
            async Task Copy(TcpClient from, TcpClient to, bool[] cut)
            {
                var buffer = new byte[16 * 1024];
                try
                {
                    NetworkStream input = from.GetStream(), output = to.GetStream();
                    int n;
                    while ((n = await input.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                    {
                        if (_link != Link.Open) Volatile.Write(ref cut[0], true);
                        if (!Volatile.Read(ref cut[0])) await output.WriteAsync(buffer, 0, n).ConfigureAwait(false);
                    }
                    if (!Volatile.Read(ref cut[0])) to.Close();
                }
                catch (Exception e) when (e is ObjectDisposedException || e is System.IO.IOException || e is InvalidOperationException)
                {
                    if (!Volatile.Read(ref cut[0])) to.Close();
                }
            }

            public void Dispose()
            {
                _listener.Stop();
                foreach (TcpClient c in _sockets) c.Close();
            }
        }

        sealed class Steps : IReconnectSteps
        {
            readonly NetClient _net;
            readonly RemoteAuthService _auth;
            Session _session;

            public Steps(NetClient net, RemoteAuthService auth)
            {
                _net = net;
                _auth = auth;
            }

            ReconnectStepResult Failed(string message) => ReconnectStepResult.Failed(_net.Connected, _net.LastCause, message);

            public async Task<ReconnectStepResult> Connect() =>
                await _net.EnsureConnectedAsync() ? ReconnectStepResult.Ok : Failed(_net.LastError);

            public async Task<ReconnectStepResult> Login()
            {
                AuthResult r = await _auth.Relogin();
                _session = r.Session;
                return r.Ok ? ReconnectStepResult.Ok : Failed(r.Error);
            }

            public async Task<ReconnectStepResult> Enter()
            {
                try
                {
                    return (await _auth.Characters(_session)).Count > 0 ? ReconnectStepResult.Ok : Failed("không có nhân vật");
                }
                catch (Exception e) when (e is System.IO.IOException || e is TimeoutException)
                {
                    return Failed(e.Message);
                }
            }
        }

        [Test]
        public void A_fight_cut_by_a_dead_network_comes_back_on_the_map_with_auto_running()
        {
            ServerUri server = NetKit.LiveUri();
            string user = NetAutoTests.Prepare(15, null);
            var clock = Stopwatch.StartNew();
            using (var relay = new Relay(server))
            using (var net = new NetClient(relay.Uri, () => new GameConnection { AutoPing = true, SilenceTimeout = TimeSpan.FromSeconds(2) }))
            {
                var world = new RemoteWorld(net);
                var ch = new RemoteCharacter(net);
                var players = new RemotePlayers(net);
                var battle = new RemoteBattleSession(net, () => ch.Info);
                var auto = new RemoteAuto(net);
                var auth = new RemoteAuthService(net, "s1");
                var io = new FakeAutoTransport { OnSend = auto.Send };
                var farm = new AutoFarmController(io, new AutoPlayConfig());
                auto.Status += st => farm.OnStatus(st, clock.ElapsedMilliseconds);
                bool started = false, closed = false;
                battle.Started += (_, __) => started = true;
                net.Closed += _ => closed = true;

                AuthResult login = NetKit.Run(net, () => auth.Login(user, NetAutoTests.Pass));
                Assert.IsTrue(login.Ok, login.Error);
                NetKit.Run(net, () => auth.Characters(login.Session));
                NetKit.Until(net, () => world.MapPayload != null && world.Mobs.Count > 0 && ch.Info != null && ch.Arrived, "vào game");
                int map = MapPacket.Read(world.MapPayload).id;
                net.InWorld = true;

                io.Send(AutoMessages.OpenWindow());
                NetKit.Until(net, () => farm.Clock.Known, "giờ tự động");
                MobInfo mob = NetBattleTests.WalkToNearestMob(net, world);
                farm.Begin(new AutoSettings { Mobs = new List<int> { (int)mob.MobId } }, map, players.Zone);
                NetKit.Until(net, () => farm.Phase == AutoFarmPhase.Seeking, "server cho chạy tự động");
                Assert.IsTrue(battle.Challenge(mob.Spawn));
                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    return started;
                }, "vào trận");
                net.InWorld = false;

                // Mất sóng: socket hai đầu còn nguyên, không gói nào qua. Server vẫn giữ nhân vật ở kết nối cũ.
                relay.Link = Link.Silent;
                NetKit.Until(net, () => closed, "client tự thấy mạng đã chết");
                Assert.AreEqual(CloseCause.Transport, net.LastCause);

                AutoResume resume = farm.Suspend(clock.ElapsedMilliseconds);
                Assert.IsNotNull(resume);
                battle.Clear();
                world.Reset();
                ch.Reset();
                players.Reset();
                auto.Reset();
                Assert.IsFalse(ch.Arrived);

                // Mạng chết qua nhiều lần thử hơn ba lần trước đây, rồi có lại.
                relay.Link = Link.Refused;
                const int lost = 6;
                var reconnector = new Reconnector(new Steps(net, auth)) { RetryDelay = TimeSpan.FromMilliseconds(200) };
                reconnector.AttemptStarted += i =>
                {
                    if (i > lost) relay.Link = Link.Open;
                };
                ReconnectResult r = NetKit.Run(net, () => reconnector.Run(CancellationToken.None), 60);
                TestContext.Out.WriteLine($"{r.End} sau {r.Attempts} lần, {relay.RefusedCount} lần bị từ chối: {r.Message}");
                Assert.AreEqual(ReconnectEnd.Entered, r.End, r.Message);
                Assert.Greater(r.Attempts, lost);

                NetKit.Until(net, () => world.MapPayload != null && ch.Arrived && players.Map >= 0, "bản đồ, khu, đồ đang mặc sau khi nối lại");
                int back = MapPacket.Read(world.MapPayload).id;
                Assert.AreEqual(map, back);
                Assert.AreEqual(back, players.Map);
                net.InWorld = true;
                Assert.IsTrue(farm.Restore(resume, back, players.Zone));
                NetKit.Until(net, () => farm.Phase != AutoFarmPhase.Waiting, "server trả lời chạy lại tự động");
                Assert.AreEqual(AutoFarmPhase.Seeking, farm.Phase, string.Join("; ", io.Toasts));
                Assert.IsTrue(farm.Running.Mobs.SequenceEqual(new[] { (int)mob.MobId }));
            }
        }
    }
}
