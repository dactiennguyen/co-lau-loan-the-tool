using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Lần nối bị bỏ dở (bấm "Về đăng nhập" lúc đang thử) mà báo hỏng muộn, sau khi đã có kết nối mới: không được đụng tới kết nối
    /// mới. games/README.md#kết-nối-lại
    /// </summary>
    public class AbandonedConnectTests
    {
        static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

        /// <summary>Tra tên máy chủ bị treo: huỷ không dừng được, chỉ xong khi <see cref="Fail"/>.</summary>
        sealed class StuckTransport : ITransport
        {
            readonly TaskCompletionSource<Stream> _done = new TaskCompletionSource<Stream>(TaskCreationOptions.RunContinuationsAsynchronously);
            public Task<Stream> ConnectAsync(ServerUri uri, CancellationToken ct) => _done.Task;
            public void Fail() => _done.TrySetException(new IOException("no route"));
        }

        sealed class WelcomeTransport : ITransport
        {
            public readonly WelcomeStream Stream = new WelcomeStream();
            public Task<Stream> ConnectAsync(ServerUri uri, CancellationToken ct) => Task.FromResult<Stream>(Stream);
        }

        /// <summary>Server chào rồi im; <see cref="Drop"/> là đứt mạng.</summary>
        sealed class WelcomeStream : Stream
        {
            readonly MemoryStream _hello = new MemoryStream(FrameCodec.Encode(Opcodes.S2C.Welcome,
                new PacketWriter().U16(Opcodes.ProtocolVersion).Str("test").ToArray()));
            readonly TaskCompletionSource<int> _end = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

            public void Drop() => _end.TrySetResult(0);
            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
            {
                int n = _hello.Read(buffer, offset, count);
                return n > 0 ? Task.FromResult(n) : _end.Task;
            }
            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct) => Task.CompletedTask;
            public override Task FlushAsync(CancellationToken ct) => Task.CompletedTask;
            public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer, offset, count, default).GetAwaiter().GetResult();
            public override void Write(byte[] buffer, int offset, int count) { }
            public override void Flush() { }
            public override bool CanRead => true;
            public override bool CanWrite => true;
            public override bool CanSeek => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            protected override void Dispose(bool disposing)
            {
                Drop();
                base.Dispose(disposing);
            }
        }

        [Test]
        public void A_late_failure_of_an_abandoned_connect_leaves_the_new_connection_alone()
        {
            var stuck = new StuckTransport();
            var good = new WelcomeTransport();
            var next = new Queue<ITransport>(new ITransport[] { stuck, good });
            using var net = new NetClient(ServerUri.Parse("tcp://127.0.0.1:1"), () => new GameConnection(next.Dequeue()));
            int closed = 0;
            net.Closed += _ => closed++;

            Task<bool> abandoned = net.EnsureConnectedAsync();
            net.Disconnect();
            Task<bool> opened = net.EnsureConnectedAsync();
            Assert.IsTrue(opened.Wait(Limit) && opened.Result, "kết nối mới mở được");

            stuck.Fail();
            Assert.IsTrue(abandoned.Wait(Limit));
            Assert.IsFalse(abandoned.Result);
            Assert.IsTrue(net.Connected);
            Assert.IsNull(net.LastError, "lỗi của lần nối cũ không ghi lên kết nối mới");
            Assert.AreEqual(CloseCause.None, net.LastCause);

            good.Stream.Drop();
            Assert.IsTrue(SpinWait.SpinUntil(() => { net.Pump(); return closed > 0; }, Limit), "kết nối mới rớt thì phải báo");
            Assert.AreEqual(1, closed);
            Assert.AreEqual(CloseCause.Transport, net.LastCause);
        }
    }
}
