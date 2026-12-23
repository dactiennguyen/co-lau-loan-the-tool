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
    /// <item><see cref="ConnectAsync"/>: mở transport, gửi Hello, đợi Welcome (server là chuẩn về phiên bản). Server cũ hơn bản game
    /// từ chối Hello số mới bằng câu <see cref="ServerTextSpec.Session.UnsupportedProtocol"/>: nối lại một lần với
    /// <see cref="Opcodes.MinServerProtocol"/>; số đã bắt tay ở <see cref="ServerVersion"/>. Error khác (server đầy…) không chào lại.</item>
    /// <item>Một luồng đọc riêng tách gói và đưa vào hàng đợi; luồng chính lấy ra bằng <see cref="TryReceive"/> hay
    /// <see cref="Pump"/> (Unity gọi mỗi khung hình) nên handler không bao giờ chạy trên luồng nền.</item>
    /// <item>Gửi bằng <see cref="Send"/>: an toàn khi gọi từ nhiều luồng, các gói đi đúng thứ tự gọi.</item>
    /// <item>Khi bật <see cref="AutoPing"/>: tự gửi Ping như game gốc (captures/evidence-ping-0212/README.md): ngoài bản đồ gửi khi không có Ping nào đang chờ
    /// và đã qua 2 s (<see cref="PingMeter.ProbeGapMs"/>); trên bản đồ (<see cref="InWorld"/>) gửi mỗi <see cref="WorldPingInterval"/>.
    /// Server đóng kết nối sau 120 s không nhận gói nào. <see cref="CurrentPing"/> là số Ping hiện trên màn.</item>
    /// <item>Trên bản đồ, <see cref="ConnectionWatch.MaxUnanswered"/> gói giữ kết nối không có gói nào về thì tự đóng như game gốc;
    /// <see cref="Probe"/> (app quay lại) gửi một Ping, không có gói nào về trong hạn thì đóng (games/README.md#kết-nối-lại). Ngoài bản đồ,
    /// kể cả trong trận, thì im lặng quá <see cref="SilenceTimeout"/> sau một Ping là đóng.</item>
    /// <item>Hàng đợi gói nhận giữ tối đa <see cref="MaxInbox"/> gói: đầy (app ở nền lâu, luồng chính không lấy ra) thì đóng như mất
    /// kết nối và bỏ cả hàng, app tự nối lại và nhận lại trạng thái từ đầu.</item>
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
        /// <summary>Client tự đóng kết nối (đăng xuất) mà còn gói đã xếp hàng chưa gửi xong thì chờ luồng ghi gửi nốt, tối đa chừng này:
        /// gói gửi ngay trước khi đóng (ForgetDevice lúc đăng xuất) phải tới server. Mạng bình thường thì xong trong vài phần nghìn
        /// giây; không còn gói nào chờ thì không chờ.</summary>
        public static readonly TimeSpan CloseFlushTimeout = TimeSpan.FromMilliseconds(500);
        /// <summary>Hai lần thức của luồng gửi Ping cách nhau hơn chừng này là app vừa bị ngừng (ở nền, máy ngủ).</summary>
        static readonly TimeSpan StalledAfter = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Số gói nhận tối đa chờ luồng chính lấy ra. Lúc app chạy, <see cref="Pump"/> lấy 256 gói mỗi khung hình (hàng nghìn gói mỗi
        /// giây) còn đợt lớn nhất có thật (vào bản đồ đông: người chơi, quái, đồ dưới đất, túi, nhiệm vụ) chỉ vài trăm gói, nên hàng
        /// chỉ đầy khi luồng chính không chạy: Android tắt màn hình thì luồng đọc và Ping 30 s vẫn chạy, giữ phiên sống và gom gói của
        /// bản đồ. 8192 gói là vài phút ở nền trên bản đồ đông, chừng một hai MB, lấy hết trong khoảng 32 khung hình. Hơn nữa thì
        /// trạng thái đã cũ: nối lại rẻ hơn (server gửi lại hết lúc vào game) và không bỏ sót gói nào giữa chừng.
        /// </summary>
        public const int DefaultMaxInbox = 8192;

        readonly ITransport _transport;
        readonly ConcurrentQueue<Frame> _inbox = new ConcurrentQueue<Frame>();
        readonly BlockingCollection<byte[]> _outbox = new BlockingCollection<byte[]>();
        readonly CancellationTokenSource _cts = new CancellationTokenSource();
        readonly object _gate = new object();
        readonly Stopwatch _clock = Stopwatch.StartNew();
        Stream? _stream;
        /// <summary>Luồng ghi của kết nối đã bắt tay xong (<see cref="WriteLoop"/>); null trước đó.</summary>
        Task? _writer;
        /// <summary>Số gói đã đưa vào <see cref="_outbox"/> mà luồng ghi chưa ghi xong ra luồng mạng.</summary>
        int _unsent;
        int _pingNonce;
        volatile bool _inWorld;
        int _closed;
        /// <summary>Số gói trong <see cref="_inbox"/>: ConcurrentQueue.Count phải chụp cả hàng, không rẻ khi hỏi mỗi gói, mỗi khung hình.</summary>
        int _inboxCount;
        /// <summary>Hàng đã đầy một lần: kết nối đang đóng, bỏ mọi gói đọc thêm.</summary>
        volatile bool _inboxOverflowed;
        /// <summary>Bắt tay bị huỷ (hết giờ, người gọi huỷ) và luồng đã bị đóng: không được báo là xong (đặt dưới <see cref="_gate"/>).</summary>
        bool _handshakeAborted;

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

        /// <summary>Như <see cref="ByServer"/>, riêng gói Kicked: bị đẩy ra (máy khác vào game, quản trị viên, khoá tài khoản).</summary>
        public bool Kicked { get; private set; }

        /// <summary>Gọi một lần khi kết nối đóng, trên luồng nền: Unity chỉ nên ghi cờ ở đây, xử lý trong luồng chính.</summary>
        public event Action<string>? Closed;

        /// <summary>Đo Ping của kết nối này (mỗi kết nối một bộ, bắt đầu từ "chưa đo").</summary>
        public PingMeter Meter { get; } = new PingMeter();

        /// <summary>Mili giây của đồng hồ đơn điệu dùng cho <see cref="Meter"/>.</summary>
        public long NowMs => _clock.ElapsedMilliseconds;

        /// <summary>Tự gửi Ping theo nhịp của game gốc (đặt trước <see cref="ConnectAsync"/>). Tắt thì chỉ gửi khi gọi
        /// <see cref="Ping"/> (test, công cụ thử kết nối), để kịch bản server giả không gặp gói Ping lạ.</summary>
        public bool AutoPing { get; set; }

        /// <summary>Ngoài bản đồ: gửi Ping rồi chờ chừng này không có gói nào về thì đóng như đứt mạng; đặt trước <see cref="ConnectAsync"/>.</summary>
        public TimeSpan SilenceTimeout { get; set; } = ReconnectSpec.SilenceTimeout;

        /// <summary>Số gói nhận tối đa chờ lấy ra (<see cref="DefaultMaxInbox"/>); đặt trước <see cref="ConnectAsync"/>.</summary>
        public int MaxInbox { get; set; } = DefaultMaxInbox;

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
                // Xét trạng thái và đánh dấu dưới cùng khoá với chỗ chuyển sang Connected: hết giờ đúng lúc vừa đọc xong Welcome thì
                // hoặc bắt tay đã xong (không đóng luồng), hoặc luồng đã đóng và bắt tay báo hết giờ, không báo xong trên luồng chết.
                using (linked.Token.Register(() =>
                {
                    lock (_gate)
                    {
                        if (State == ConnectionState.Connected) return;
                        _handshakeAborted = true;
                    }
                    try { _stream?.Dispose(); } catch (Exception) { }
                }))
                try
                {
                    int asked = Opcodes.ProtocolVersion;
                    // Đang chào lại bằng số cũ. Lần chào lại không tới nơi (không nối được, hết giờ) là lỗi mạng như mọi lần nối hỏng,
                    // không phải lời từ chối của server: tự nối lại còn thử tiếp.
                    bool retried = false;
                    FrameDecoder decoder;
                    Frame first;
                    while (true)
                    {
                        _stream = await _transport.ConnectAsync(uri, linked.Token).ConfigureAwait(false);
                        byte[] hello = FrameCodec.Encode(Opcodes.C2S.Hello, SessionMessages.Hello(asked));
                        await _stream.WriteAsync(hello, 0, hello.Length, linked.Token).ConfigureAwait(false);

                        decoder = new FrameDecoder();
                        first = await ReadOneAsync(decoder, linked.Token).ConfigureAwait(false);
                        if (retried || asked <= Opcodes.MinServerProtocol || first.Opcode != Opcodes.S2C.Error) break;
                        // Server chưa lên số giao thức của bản game này trả Error cho Hello số lạ rồi đóng (không cho biết lý do bằng mã,
                        // chỉ có câu): nối lại một lần, chào bằng số cũ nhất còn chơi được. Error vì lý do khác (server đầy, quá nhiều kết
                        // nối) thì không chào lại: lần chào lại mà lọt thì phiên lặng lẽ chạy bằng số cũ, mất các gói của số mới.
                        string reason = SessionMessages.Reason(first.Payload);
                        if (!reason.StartsWith(ServerTextSpec.Session.UnsupportedProtocol, StringComparison.Ordinal)) break;
                        retried = true;
                        asked = Opcodes.MinServerProtocol;
                        try { _stream.Dispose(); } catch (Exception) { }
                    }
                    if (first.Opcode == Opcodes.S2C.Error)
                        throw new ServerRejectedException(SessionMessages.Reason(first.Payload));
                    if (first.Opcode != Opcodes.S2C.Welcome)
                        throw new ServerRejectedException(L.F("net.error.unexpected_reply", ("frame", first)));
                    (int version, string name) = SessionMessages.Welcome(first.Payload);
                    // Welcome nhắc lại đúng số client vừa chào.
                    if (version != asked)
                        throw new ServerRejectedException(L.F("net.error.protocol_mismatch", ("server", version), ("client", asked)));
                    ServerVersion = version;
                    ServerName = name;
                    lock (_gate)
                    {
                        // Close() (đăng xuất, đổi chế độ) chạy trong lúc bắt tay: giữ trạng thái đóng.
                        if (Volatile.Read(ref _closed) != 0) throw new OperationCanceledException(L.T("net.error.closed_in_handshake"));
                        // Hết giờ đã đóng luồng sau khi đọc xong Welcome: catch bên dưới thấy linked bị huỷ, báo hết giờ.
                        if (_handshakeAborted) throw new OperationCanceledException(linked.Token);
                        State = ConnectionState.Connected;
                    }

                    _ = Task.Run(() => ReadLoop(decoder));
                    _writer = Task.Run(WriteLoop);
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
            if (_inboxOverflowed) return;
            Watch.Received();
            if (f.Opcode == Opcodes.S2C.Pong) Meter.Received(NowMs);
            if (f.Opcode == Opcodes.S2C.Error || f.Opcode == Opcodes.S2C.Kicked)
            {
                CloseReason = SafeReason(f);
                Kicked = f.Opcode == Opcodes.S2C.Kicked;
                ByServer = true;
            }
            if (Volatile.Read(ref _inboxCount) >= MaxInbox)
            {
                OverflowInbox();
                return;
            }
            // Đếm trước khi đưa vào: số đếm không bao giờ nhỏ hơn số gói thật, NetClient không báo đóng khi còn gói chưa lấy.
            Interlocked.Increment(ref _inboxCount);
            _inbox.Enqueue(f);
        }

        /// <summary>
        /// Hàng đầy (<see cref="MaxInbox"/>): đóng như mất kết nối thay vì bỏ bớt gói nào đó (bỏ gói lẻ làm trạng thái bản đồ, túi, trận
        /// sai mà không ai biết). Bỏ cả hàng: app nối lại và nhận lại hết, lấy ra hàng nghìn gói cũ chỉ làm chậm lần báo mất kết nối
        /// (<see cref="NetClient"/> chỉ báo khi đã lấy hết). Error/Kicked đã đọc vẫn giữ trong <see cref="CloseReason"/>, <see cref="ByServer"/>.
        /// </summary>
        void OverflowInbox()
        {
            _inboxOverflowed = true;
            // Bỏ hàng trước khi đóng: lúc thấy kết nối đã đóng thì hàng đã trống, không còn gói cũ nào lọt ra cho handler.
            while (TryDequeue(out _))
            {
            }
            Close(L.F("net.error.inbox_full", ("count", MaxInbox)), CloseCause.Transport);
        }

        bool TryDequeue(out Frame frame)
        {
            if (!_inbox.TryDequeue(out frame)) return false;
            Interlocked.Decrement(ref _inboxCount);
            return true;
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
                    Interlocked.Decrement(ref _unsent);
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
            long silence = (long)SilenceTimeout.TotalMilliseconds, last = NowMs;
            try
            {
                while (!_cts.IsCancellationRequested)
                {
                    long now = NowMs;
                    if (now - last > (long)StalledAfter.TotalMilliseconds) Watch.Resumed(now, silence);
                    last = now;
                    if (Watch.Silent(now))
                    {
                        Close(L.T("net.error.keepalive_expired"), CloseCause.Transport);
                        return;
                    }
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
                    else if (Meter.Pending > 0)
                    {
                        Watch.Expect(now, silence);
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
            if (State != ConnectionState.Connected) return nonce;
            // Ghi giờ gửi trước khi đưa vào hàng gửi: luồng ghi gửi đi và luồng đọc nhận Pong có thể xong trước khi Send trả về, Pong
            // khi đó không có giờ gửi để ghép, còn giờ gửi ghi sau thành gói chờ mãi (Ping hiện ~30 s, ngoài bản đồ thôi gửi gói thử).
            // Send chỉ hỏng khi kết nối vừa đóng; kết nối không mở lại được và CurrentPing trả -1 khi đã đóng, nên giờ gửi thừa
            // không cần gỡ.
            Meter.Sent(NowMs);
            Send(Opcodes.C2S.Ping, SessionMessages.Ping(nonce));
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
            // Đếm trước khi đưa vào hàng: Close không bao giờ thấy 0 khi còn gói chưa ghi xong.
            Interlocked.Increment(ref _unsent);
            try
            {
                _outbox.Add(bytes);
                return true;
            }
            catch (InvalidOperationException)
            {
                Interlocked.Decrement(ref _unsent);
                return false;
            }
        }

        public bool TryReceive(out Frame frame) => TryDequeue(out frame);

        /// <summary>Số gói đã nhận, chưa lấy ra.</summary>
        public int Pending => Volatile.Read(ref _inboxCount);

        /// <summary>Số gói <see cref="Send"/> đã nhận mà luồng ghi chưa ghi xong; khác 0 thì client tự đóng sẽ chờ gửi nốt
        /// (<see cref="CloseFlushTimeout"/>).</summary>
        public int Unsent => Volatile.Read(ref _unsent);

        /// <summary>Lấy hết gói đang chờ (tối đa <paramref name="max"/>) và chuyển cho router, trên luồng gọi.</summary>
        public int Pump(PacketRouter router, int max = 256)
        {
            int n = 0;
            while (n < max && TryDequeue(out Frame f))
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
                while (TryDequeue(out Frame f))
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
            _outbox.CompleteAdding();
            // Client tự đóng mà còn gói chưa ghi xong: hàng gửi đã khoá, luồng ghi gửi hết gói còn lại rồi tự dừng; chờ nó trong giới
            // hạn ngắn rồi mới huỷ. Không còn gói nào thì không chờ (hàm này chạy trên luồng chính của Unity). Đứt mạng, server đóng thì
            // không chờ (không còn ai nhận).
            if (cause == CloseCause.Client && Unsent > 0)
            {
                try { _writer?.Wait(CloseFlushTimeout); } catch (Exception) { }
            }
            _cts.Cancel();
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
