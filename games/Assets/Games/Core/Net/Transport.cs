using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Games.Core.Net
{
    /// <summary>Mở luồng byte tới server. Tách riêng để sau đổi sang TLS hay WebSocket mà không sửa phần gói.</summary>
    public interface ITransport
    {
        Task<Stream> ConnectAsync(ServerUri uri, CancellationToken ct);
    }

    /// <summary>TCP thường (<c>tcp://</c>), tắt Nagle để gói nhỏ đi ngay.</summary>
    public sealed class TcpTransport : ITransport
    {
        public async Task<Stream> ConnectAsync(ServerUri uri, CancellationToken ct)
        {
            var client = new TcpClient { NoDelay = true };
            try
            {
                using (ct.Register(() => client.Dispose()))
                {
                    await client.ConnectAsync(uri.Host, uri.Port).ConfigureAwait(false);
                }
                ct.ThrowIfCancellationRequested();
                return new OwnedStream(client);
            }
            catch (System.Exception e) when (ct.IsCancellationRequested && !(e is System.OperationCanceledException))
            {
                // Hết giờ: socket bị đóng giữa chừng nên lỗi là ObjectDisposed/Socket; báo đúng là hết giờ.
                client.Dispose();
                throw new System.OperationCanceledException(ct);
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }

        /// <summary>Luồng của TcpClient, đóng luồng thì đóng luôn socket.</summary>
        sealed class OwnedStream : Stream
        {
            readonly TcpClient _client;
            readonly NetworkStream _inner;

            public OwnedStream(TcpClient client)
            {
                _client = client;
                _inner = client.GetStream();
            }

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => true;
            public override long Length => throw new System.NotSupportedException();
            public override long Position { get => throw new System.NotSupportedException(); set => throw new System.NotSupportedException(); }
            public override void Flush() => _inner.Flush();
            public override Task FlushAsync(CancellationToken ct) => _inner.FlushAsync(ct);
            public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => _inner.ReadAsync(buffer, offset, count, ct);
            public override void Write(byte[] buffer, int offset, int count) => _inner.Write(buffer, offset, count);
            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct) => _inner.WriteAsync(buffer, offset, count, ct);
            public override long Seek(long offset, SeekOrigin origin) => throw new System.NotSupportedException();
            public override void SetLength(long value) => throw new System.NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _inner.Dispose();
                    _client.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
