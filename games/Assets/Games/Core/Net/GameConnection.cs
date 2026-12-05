using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Text;

namespace Games.Core.Net
{
    public enum ConnectionState
    {
        Idle,
        Connecting,
        Connected,
        Closed,
    }

    /// <summary>Server từ chối khi bắt tay (gói Error thay cho Welcome, sai phiên bản…).</summary>
    public sealed class ServerRejectedException : Exception
    {
        public ServerRejectedException(string message) : base(message) { }
    }

    /// <summary>
    /// Một kết nối tới game server (games/README.md mục "Kết nối server").
    /// <list type="bullet">
    /// <item><see cref="ConnectAsync"/>: mở transport, gửi Hello, đợi Welcome (server là chuẩn về phiên bản).</item>
    /// <item>Một luồng đọc riêng tách gói và đưa vào hàng đợi; luồng chính lấy ra bằng <see cref="TryReceive"/> hay
    /// <see cref="Pump"/> (Unity gọi mỗi khung hình) nên handler không bao giờ chạy trên luồng nền.</item>
    /// <item>Gửi bằng <see cref="Send"/>: an toàn khi gọi từ nhiều luồng, các gói đi đúng thứ tự gọi.</item>
    /// <item>Khi bật <see cref="AutoPing"/>: tự gửi Ping như game gốc (captures/evidence-ping-0212/README.md): ngoài bản đồ gửi khi không có Ping nào đang chờ
    /// và đã qua 2 s (<see cref="PingMeter.ProbeGapMs"/>); trên bản đồ (<see cref="InWorld"/>) gửi mỗi <see cref="WorldPingInterval"/>.
    /// Server đóng kết nối sau 120 s không nhận gói nào. <see cref="CurrentPing"/> là số Ping hiện trên màn.</item>
    /// <item>Trên bản đồ, <see cref="ConnectionWatch.MaxUnanswered"/> gói giữ kết nối không có gói nào về thì tự đóng như game gốc;
    /// <see cref="Probe"/> (app quay lại) gửi một Ping, không có gói nào về trong hạn thì đóng (games/README.md#kết-nối-lại).</item>
    /// <item>Gói Error (255) hay Kicked (56), server đóng, đứt mạng, gói sai khung: chuyển sang
    /// <see cref="ConnectionState.Closed"/> với <see cref="CloseReason"/> và <see cref="Cause"/>. Gói Error/Kicked vẫn được đưa vào
    /// hàng đợi.</item>
    /// </list>
    /// </summary>
    public sealed class GameConnection : IDisposable
    {
        /// <summary>Trên bản đồ gửi Ping mỗi chừng này (game gốc: gói giữ kết nối mỗi 30 s, sqe).</summary>
        public static readonly TimeSpan WorldPingInterval = TimeSpan.FromSeconds(30);
        /// <summary>Luồng gửi Ping thức dậy mỗi chừng này để xem đã tới lúc gửi chưa.</summary>
        public static readonly TimeSpan PingPoll = TimeSpan.FromMilliseconds(100);
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

        readonly ITransport _transport;
        readonly ConcurrentQueue<Frame> _inbox = new ConcurrentQueue<Frame>();
        readonly BlockingCollection<byte[]> _outbox = new BlockingCollection<byte[]>();
        readonly CancellationTokenSource _cts = new CancellationTokenSource();
        readonly object _gate = new object();
        readonly Stopwatch _clock = Stopwatch.StartNew();
        Stream? _stream;
        int _pingNonce;
        volatile bool _inWorld;
        int _closed;

        public GameConnection(ITransport? transport = null) => _transport = transport ?? new TcpTransport();

        public ConnectionState State { get; private set; } = ConnectionState.Idle;
        public ServerUri? Uri { get; private set; }
        public string? ServerName { get; private set; }
        public int ServerVersion { get; private set; }
        public string? CloseReason { get; private set; }

        /// <summary>Vì sao kết nối đóng (<see cref="CloseCause.None"/> khi chưa đóng): chỉ <see cref="CloseCause.Transport"/> mới tự
        /// nối lại.</summary>
        public CloseCause Cause { get; private set; }

        /// <summary>Theo dõi gói giữ kết nối và gói thử của kết nối này.</summary>
        public ConnectionWatch Watch { get; } = new ConnectionWatch();

        /// <summary>Server đóng kết nối bằng gói Kicked hay Error (khoá tài khoản, vào game ở nơi khác, quản trị viên):
        /// <see cref="CloseReason"/> là nguyên câu của server.</summary>
        public bool ByServer { get; private set; }

        /// <summary>Gọi một lần khi kết nối đóng, trên luồng nền: Unity chỉ nên ghi cờ ở đây, xử lý trong luồng chính.</summary>
        public event Action<string>? Closed;

        /// <summary>Đo Ping của kết nối này (mỗi kết nối một bộ, bắt đầu từ "chưa đo").</summary>
        public PingMeter Meter { get; } = new PingMeter();

        /// <summary>Mili giây của đồng hồ đơn điệu dùng cho <see cref="Meter"/>.</summary>
        public long NowMs => _clock.ElapsedMilliseconds;

        /// <summary>Tự gửi Ping theo nhịp của game gốc (đặt trước <see cref="ConnectAsync"/>). Tắt thì chỉ gửi khi gọi
        /// <see cref="Ping"/> (test, công cụ thử kết nối), để kịch bản server giả không gặp gói Ping lạ.</summary>
        public bool AutoPing { get; set; }

        /// <summary>Đang ở trên bản đồ: gửi Ping mỗi <see cref="WorldPingInterval"/> thay cho mỗi 2 s.</summary>
        public bool InWorld
        {
            get => _inWorld;
            set => _inWorld = value;
        }

        /// <summary>Số Ping hiện trên màn (mili giây), -1 khi chưa nối xong hay chưa đo được.</summary>
        public int CurrentPing() => State == ConnectionState.Connected ? Meter.Current(NowMs) : -1;

        /// <summary>Số của Ping gửi gần nhất.</summary>
        public uint LastPingSent => unchecked((uint)Volatile.Read(ref _pingNonce));

        public async Task ConnectAsync(ServerUri uri, TimeSpan? timeout = null, CancellationToken ct = default)
        {
            if (uri == null) throw new ArgumentNullException(nameof(uri));
            lock (_gate)
            {
                if (State != ConnectionState.Idle) throw new InvalidOperationException(L.T("net.error.connect_once"));
                State = ConnectionState.Connecting;
                Uri = uri;
            }
            TimeSpan limit = timeout ?? DefaultTimeout;
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _cts.Token))
            {
                linked.CancelAfter(limit);
                // Mono/IL2CPP chỉ xem token lúc bắt đầu ReadAsync: đóng luồng để server nhận TCP mà không gửi Welcome
                // cũng không làm bắt tay treo mãi.
                using (linked.Token.Register(() =>
                {
                    if (State == ConnectionState.Connected) return;
                    try { _stream?.Dispose(); } catch (Exception) { }
                }))
                try
                {
                    _stream = await _transport.ConnectAsync(uri, linked.Token).ConfigureAwait(false);
                    byte[] hello = FrameCodec.Encode(Opcodes.C2S.Hello, SessionMessages.Hello());
                    await _stream.WriteAsync(hello, 0, hello.Length, linked.Token).ConfigureAwait(false);

                    var decoder = new FrameDecoder();
                    Frame first = await ReadOneAsync(decoder, linked.Token).ConfigureAwait(false);
                    if (first.Opcode == Opcodes.S2C.Error)
                        throw new ServerRejectedException(SessionMessages.Reason(first.Payload));
                    if (first.Opcode != Opcodes.S2C.Welcome)
                        throw new ServerRejectedException(L.F("net.error.unexpected_reply", ("frame", first)));
                    (int version, string name) = SessionMessages.Welcome(first.Payload);
                    if (version != Opcodes.ProtocolVersion)
                        throw new ServerRejectedException(L.F("net.error.protocol_mismatch", ("server", version), ("client", Opcodes.ProtocolVersion)));
                    ServerVersion = version;
                    ServerName = name;
                    lock (_gate)
                    {
                        // Close() (đăng xuất, đổi chế độ) chạy trong lúc bắt tay: giữ trạng thái đóng.
                        if (Volatile.Read(ref _closed) != 0) throw new OperationCanceledException(L.T("net.error.closed_in_handshake"));
                        State = ConnectionState.Connected;
                    }

                    _ = Task.Run(() => ReadLoop(decoder));
                    _ = Task.Run(WriteLoop);
                    if (AutoPing) _ = Task.Run(PingLoop);
                }
                catch (Exception e) when (linked.IsCancellationRequested && !ct.IsCancellationRequested && !_cts.IsCancellationRequested
                                          && !(e is ServerRejectedException))
                {
                    Close(L.F("net.error.connect_timeout", ("uri", uri), ("seconds", limit.TotalSeconds)), CloseCause.Transport);
                    throw new TimeoutException(CloseReason);
                }
                catch (Exception e)
                {
                    if (e is ServerRejectedException) Close(e.Message, CloseCause.Server);
                    else Close(L.F("net.error.connect_failed", ("uri", uri), ("reason", e.Message)), e is OperationCanceledException ? CloseCause.Client : CloseCause.Transport);
                    throw;
                }
            }
        }

        async Task<Frame> ReadOneAsync(FrameDecoder decoder, CancellationToken ct)
        {
            var frames = new List<Frame>();
            var buf = new byte[4096];
            while (frames.Count == 0)
            {
                int n = await _stream!.ReadAsync(buf, 0, buf.Length, ct).ConfigureAwait(false);
                if (n == 0) throw new IOException(L.T("net.error.server_closed_in_handshake"));
                decoder.Feed(buf, 0, n, frames);
            }
            // Gói tới cùng lần đọc với Welcome (ví dụ Kicked ngay sau đó) đưa vào hàng đợi như vòng đọc, để không mất cờ ByServer.
            for (int i = 1; i < frames.Count; i++) Receive(frames[i]);
            return frames[0];
        }

        async Task ReadLoop(FrameDecoder decoder)
        {
            var frames = new List<Frame>();
            var buf = new byte[16384];
            try
            {
                while (!_cts.IsCancellationRequested)
                {
                    int n = await _stream!.ReadAsync(buf, 0, buf.Length, _cts.Token).ConfigureAwait(false);
                    if (n == 0)
                    {
                        Close(CloseReason ?? L.T("net.error.server_closed"), CloseCause.Transport);
                        return;
                    }
                    frames.Clear();
                    decoder.Feed(buf, 0, n, frames);
                    foreach (Frame f in frames) Receive(f);
                }
            }
            catch (Exception e) when (!(e is OperationCanceledException) || !_cts.IsCancellationRequested)
            {
                if (e is FormatException) Close(L.F("net.error.bad_packet", ("reason", e.Message)), CloseCause.Protocol);
                else Close(CloseReason ?? L.F("net.error.lost", ("reason", e.Message)), CloseCause.Transport);
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>Một gói đọc được (lúc bắt tay hay trong vòng đọc): Pong cho đồng hồ ping, Error/Kicked ghi câu của server.</summary>
        void Receive(Frame f)
        {
            Watch.Received();
            if (f.Opcode == Opcodes.S2C.Pong) Meter.Received(NowMs);
            if (f.Opcode == Opcodes.S2C.Error || f.Opcode == Opcodes.S2C.Kicked)
            {
                CloseReason = SafeReason(f);
                ByServer = true;
            }
            _inbox.Enqueue(f);
        }

        static string SafeReason(Frame f)
        {
            try
            {
                return SessionMessages.Reason(f.Payload);
            }
            catch (FormatException)
            {
                return L.F("net.error.server_closed_frame", ("frame", f));
            }
        }

        async Task WriteLoop()
        {
            try
            {
                foreach (byte[] bytes in _outbox.GetConsumingEnumerable(_cts.Token))
                {
                    await _stream!.WriteAsync(bytes, 0, bytes.Length, _cts.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Close(L.F("net.error.send_failed", ("reason", e.Message)), CloseCause.Transport);
            }
        }

        async Task PingLoop()
        {
            try
            {
                while (!_cts.IsCancellationRequested)
                {
                    long now = NowMs;
                    if (_inWorld)
                    {
                        if (Meter.SinceLastSent(now) >= (long)WorldPingInterval.TotalMilliseconds)
                        {
                            // docs: captures/evidence-ping-0212/README.md (sqnh.i → sqe.a trả 2 → "keep-alive het han")
                            if (Watch.KeepAliveExpired)
                            {
                                Close(L.T("net.error.keepalive_expired"), CloseCause.Transport);
                                return;
                            }
                            Ping();
                            Watch.KeepAliveSent();
                        }
                    }
                    else if (Meter.CanProbe(now))
                    {
                        Ping();
                    }
                    await Task.Delay(PingPoll, _cts.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>Gửi Ping với số mới; Pong trả cùng số về hàng đợi. Trả số đã gửi.</summary>
        public uint Ping()
        {
            uint nonce = unchecked((uint)Interlocked.Increment(ref _pingNonce));
            if (Send(Opcodes.C2S.Ping, SessionMessages.Ping(nonce))) Meter.Sent(NowMs);
            return nonce;
        }

        /// <summary>
        /// Gửi một Ping ngay và chờ: không có gói nào về trong <paramref name="timeout"/> thì đóng như đứt mạng. Gọi khi app quay lại
        /// (tắt màn hình, ẩn app): socket có thể đã chết mà chưa báo lỗi (đổi mạng, NAT quên), không chờ tới lượt giữ kết nối.
        /// Không chạy khi chưa nối xong hay đang chờ một gói thử.
        /// </summary>
        public void Probe(TimeSpan timeout)
        {
            if (State != ConnectionState.Connected || Watch.Probing) return;
            Watch.Probe(NowMs, (long)timeout.TotalMilliseconds);
            Ping();
            _ = Task.Run(async () =>
            {
                try
                {
                    // Thêm một nhịp: hẹn giờ của Task.Delay và đồng hồ Stopwatch có thể lệch nhau vài mili giây.
                    await Task.Delay(timeout + PingPoll, _cts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                if (Watch.ProbeExpired(NowMs)) Close(L.T("net.error.probe_expired"), CloseCause.Transport);
            });
        }

        /// <summary>Đưa gói vào hàng gửi. Kết nối đã đóng thì bỏ qua và trả false.</summary>
        public bool Send(int opcode, byte[] payload)
        {
            if (State != ConnectionState.Connected) return false;
            byte[] bytes = FrameCodec.Encode(opcode, payload);
            try
            {
                _outbox.Add(bytes);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public bool TryReceive(out Frame frame) => _inbox.TryDequeue(out frame);

        /// <summary>Số gói đã nhận, chưa lấy ra.</summary>
        public int Pending => _inbox.Count;

        /// <summary>Lấy hết gói đang chờ (tối đa <paramref name="max"/>) và chuyển cho router, trên luồng gọi.</summary>
        public int Pump(PacketRouter router, int max = 256)
        {
            int n = 0;
            while (n < max && _inbox.TryDequeue(out Frame f))
            {
                router.Dispatch(f);
                n++;
            }
            return n;
        }

        /// <summary>
        /// Đợi gói có mã <paramref name="opcode"/>, bỏ qua gói khác. Chỉ dùng cho test và lệnh "Kết nối thử", không dùng
        /// cùng lúc với <see cref="Pump"/>.
        /// </summary>
        public async Task<Frame> WaitForAsync(int opcode, TimeSpan timeout)
        {
            DateTime until = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < until)
            {
                while (_inbox.TryDequeue(out Frame f))
                {
                    if (f.Opcode == opcode) return f;
                }
                if (State == ConnectionState.Closed) throw new IOException(CloseReason ?? L.T("net.error.closed"));
                await Task.Delay(10).ConfigureAwait(false);
            }
            throw new TimeoutException(L.F("net.error.no_reply", ("opcode", opcode), ("seconds", timeout.TotalSeconds)));
        }

        /// <summary>Đóng kết nối; <paramref name="reason"/> null là "Client đóng kết nối" (<c>net.error.client_closed</c>).
        /// Đã nhận Error/Kicked thì <see cref="Cause"/> luôn là <see cref="CloseCause.Server"/>.</summary>
        public void Close(string? reason = null) => Close(reason, CloseCause.Client);

        void Close(string? reason, CloseCause cause)
        {
            if (Interlocked.Exchange(ref _closed, 1) != 0) return;
            reason ??= L.T("net.error.client_closed");
            CloseReason = CloseReason ?? reason;
            Cause = ByServer ? CloseCause.Server : cause;
            lock (_gate) State = ConnectionState.Closed;
            _cts.Cancel();
            _outbox.CompleteAdding();
            try
            {
                _stream?.Dispose();
            }
            catch (Exception)
            {
            }
            Closed?.Invoke(CloseReason);
        }

        public void Dispose() => Close();
    }
}
