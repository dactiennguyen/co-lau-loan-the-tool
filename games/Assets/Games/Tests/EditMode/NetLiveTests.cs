using System;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Kết nối thử tới game server thật: chỉ chạy khi có biến môi trường <c>GAME_SERVER_URI</c> (ví dụ
    /// <c>tcp://127.0.0.1:7777</c> sau <c>docker compose up</c>; CI chạy trong job "Net" của .github/workflows/game.yml).
    /// </summary>
    public class NetLiveTests
    {
        [Test]
        public void HelloWelcomePingPong()
        {
            string text = Environment.GetEnvironmentVariable("GAME_SERVER_URI");
            if (string.IsNullOrEmpty(text)) Assert.Ignore("Chưa đặt GAME_SERVER_URI: bỏ qua kết nối thử server thật");
            ServerUri uri = ServerUri.Parse(text);
            using (var conn = new GameConnection())
            {
                conn.ConnectAsync(uri, TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
                Assert.AreEqual(ConnectionState.Connected, conn.State);
                Assert.AreEqual(Opcodes.ProtocolVersion, conn.ServerVersion);
                Assert.IsFalse(string.IsNullOrEmpty(conn.ServerName));
                for (int i = 0; i < 3; i++)
                {
                    uint nonce = conn.Ping();
                    Frame pong = conn.WaitForAsync(Opcodes.S2C.Pong, TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
                    Assert.AreEqual(nonce, SessionMessages.Pong(pong.Payload));
                }
                TestContext.Out.WriteLine($"{uri}: {conn.ServerName}, giao thức {conn.ServerVersion}");
            }
        }
    }
}
