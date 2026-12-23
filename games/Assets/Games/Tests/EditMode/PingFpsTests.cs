using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Ping và FPS như game gốc (captures/evidence-ping-0212/README.md): com.mh.x.sqo, com.mh.x.sqn.a, libGDX FPS.</summary>
    public class PingFpsTests
    {
        [Test]
        public void NoProbeShowsMinusOne()
        {
            var m = new PingMeter();
            Assert.AreEqual(-1, m.Current(5000));
            Assert.AreEqual(-1, m.Received(5000), "trả lời khi không có gì đang chờ thì bỏ qua");
            Assert.AreEqual(-1, m.LastRtt);
        }

        [Test]
        public void FirstProbeShowsElapsedOnlyAfterOneSecond()
        {
            var m = new PingMeter();
            m.Sent(1000);
            Assert.AreEqual(-1, m.Current(1999));
            Assert.AreEqual(1000, m.Current(2000));
            Assert.AreEqual(1300, m.Received(2300));
            Assert.AreEqual(1300, m.Current(9000), "không có gói chờ: giữ lần đo gần nhất");
        }

        [Test]
        public void LateReplyClimbsAboveLastSample()
        {
            var m = new PingMeter();
            m.Sent(0);
            m.Received(40);
            m.Sent(10_000);
            Assert.AreEqual(40, m.Current(10_020), "chưa quá lần đo trước thì giữ số cũ");
            Assert.AreEqual(500, m.Current(10_500), "trả lời trễ: số tăng theo thời gian đã chờ");
            Assert.AreEqual(600, m.Received(10_600));
            Assert.AreEqual(600, m.Current(20_000));
        }

        [Test]
        public void RepliesTakeOldestSendFirst()
        {
            var m = new PingMeter();
            m.Sent(0);
            m.Sent(100);
            Assert.AreEqual(150, m.Received(150));
            Assert.AreEqual(100, m.Received(200));
            Assert.AreEqual(0, m.Pending);
        }

        [Test]
        public void NinthProbeDropsOldest()
        {
            var m = new PingMeter();
            for (int i = 0; i <= PingMeter.MaxPending; i++) m.Sent(i * 10);
            Assert.AreEqual(PingMeter.MaxPending, m.Pending);
            Assert.AreEqual(1000 - 10, m.Received(1000), "giờ gửi 0 đã bị bỏ, lấy giờ 10");
        }

        [Test]
        public void ReplyBeforeSendClampsToZero()
        {
            var m = new PingMeter();
            m.Sent(500);
            Assert.AreEqual(0, m.Received(400));
        }

        [Test]
        public void ProbeGateWaitsForReplyAndTwoSeconds()
        {
            var m = new PingMeter();
            Assert.IsTrue(m.CanProbe(0), "lần đầu gửi ngay");
            m.Sent(0);
            Assert.IsFalse(m.CanProbe(5000), "đang chờ trả lời thì không gửi thêm");
            m.Received(30);
            Assert.IsFalse(m.CanProbe(1999));
            Assert.IsTrue(m.CanProbe(2000));
            Assert.AreEqual(2000, m.SinceLastSent(2000));
        }

        [Test]
        public void TextFormat()
        {
            Assert.AreEqual("FPS: 0 | Ping: --", FpsPingText.Initial);
            Assert.AreEqual("FPS: 0 | Ping: --", FpsPingText.Format(-3, -1));
            Assert.AreEqual("FPS: 50 | Ping: 0ms", FpsPingText.Format(50, 0));
            Assert.AreEqual("FPS: 120 | Ping: 29ms", FpsPingText.Format(120, 29));
            Assert.AreEqual("FPS: 60 | Ping: 9999ms", FpsPingText.Format(60, 123456));
            Assert.AreEqual("FPS: 60 | Ping: 35ms | 21:35", FpsPingText.Format(60, 35, "21:35"));
        }

        [Test]
        public void FrameCounterLikeLibGdx()
        {
            var c = new FrameCounter();
            for (int i = 0; i < 30; i++) c.Tick(i / 30.0);
            Assert.AreEqual(0, c.Fps, "chưa qua hơn 1 s thì vẫn 0");
            c.Tick(1.0);
            Assert.AreEqual(0, c.Fps, "đúng 1 s chưa chốt (phải hơn 1 s)");
            c.Tick(1.01);
            Assert.AreEqual(31, c.Fps, "số khung đã đếm trong cửa sổ");
            for (int i = 1; i <= 45; i++) c.Tick(1.01 + i * 0.02);
            Assert.AreEqual(31, c.Fps, "chưa qua hơn 1 s từ lần chốt");
            c.Tick(2.2);
            Assert.AreEqual(46, c.Fps);
        }

        [Test]
        public void AutoPingProbesAfterHandshakeAndMeasures()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var pings = new List<long>();
            var clock = Stopwatch.StartNew();
            Task server = Task.Run(async () =>
            {
                using (TcpClient c = await listener.AcceptTcpClientAsync().ConfigureAwait(false))
                using (NetworkStream s = c.GetStream())
                {
                    var d = new FrameDecoder();
                    var q = new Queue<Frame>();
                    Assert.AreEqual(Opcodes.C2S.Hello, (await Read(s, d, q)).Opcode);
                    await Write(s, Opcodes.S2C.Welcome, new PacketWriter().U16(Opcodes.ProtocolVersion).Str("Thử").ToArray());
                    for (int i = 0; i < 2; i++)
                    {
                        Frame ping = await Read(s, d, q);
                        Assert.AreEqual(Opcodes.C2S.Ping, ping.Opcode);
                        lock (pings) pings.Add(clock.ElapsedMilliseconds);
                        await Task.Delay(120).ConfigureAwait(false);
                        await Write(s, Opcodes.S2C.Pong, ping.Payload);
                    }
                    await Task.Delay(300).ConfigureAwait(false);
                }
            });
            try
            {
                using (var conn = new GameConnection { AutoPing = true })
                {
                    Assert.AreEqual(-1, conn.CurrentPing(), "chưa nối");
                    conn.ConnectAsync(ServerUri.Parse($"tcp://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}"), TimeSpan.FromSeconds(5))
                        .GetAwaiter().GetResult();
                    Assert.IsTrue(SpinWait.SpinUntil(() => conn.Meter.LastRtt >= 0, 3000), "Ping đầu gửi ngay sau bắt tay");
                    Assert.GreaterOrEqual(conn.CurrentPing(), 100);
                    Assert.Less(conn.CurrentPing(), 2000);
                    server.Wait(TimeSpan.FromSeconds(8));
                    Assert.AreEqual(TaskStatus.RanToCompletion, server.Status, server.Exception?.ToString());
                    lock (pings)
                    {
                        Assert.AreEqual(2, pings.Count);
                        Assert.GreaterOrEqual(pings[1] - pings[0], PingMeter.ProbeGapMs - 50, "ngoài bản đồ: Ping sau cách Ping trước ít nhất 2 s");
                    }
                }
            }
            finally
            {
                listener.Stop();
            }
        }

        [Test]
        public void InWorldWaitsThirtySecondsBetweenPings()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int pings = 0;
            Task server = Task.Run(async () =>
            {
                using (TcpClient c = await listener.AcceptTcpClientAsync().ConfigureAwait(false))
                using (NetworkStream s = c.GetStream())
                {
                    var d = new FrameDecoder();
                    var q = new Queue<Frame>();
                    await Read(s, d, q);
                    await Write(s, Opcodes.S2C.Welcome, new PacketWriter().U16(Opcodes.ProtocolVersion).Str("Thử").ToArray());
                    try
                    {
                        while (true)
                        {
                            Frame f = await Read(s, d, q);
                            if (f.Opcode == Opcodes.C2S.Ping)
                            {
                                Interlocked.Increment(ref pings);
                                await Write(s, Opcodes.S2C.Pong, f.Payload);
                            }
                        }
                    }
                    catch (IOException)
                    {
                    }
                }
            });
            try
            {
                using (var conn = new GameConnection { AutoPing = true, InWorld = true })
                {
                    conn.ConnectAsync(ServerUri.Parse($"tcp://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}"), TimeSpan.FromSeconds(5))
                        .GetAwaiter().GetResult();
                    Assert.IsTrue(SpinWait.SpinUntil(() => Volatile.Read(ref pings) == 1, 3000), "Ping đầu vẫn gửi ngay");
                    Thread.Sleep(2600);
                    Assert.AreEqual(1, Volatile.Read(ref pings), "trên bản đồ không gửi mỗi 2 s");
                }
            }
            finally
            {
                listener.Stop();
            }
        }

        static async Task<Frame> Read(Stream s, FrameDecoder d, Queue<Frame> pending)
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
    }
}
