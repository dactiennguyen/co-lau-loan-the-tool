using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Text;

namespace Games.Core.Net
{
    /// <summary>
    /// Kết nối của chế độ Online, dùng chung cho mọi nguồn dữ liệu (đăng nhập, bản đồ, trận…):
    /// <list type="bullet">
    /// <item><see cref="EnsureConnectedAsync"/>: nối khi cần (lần đầu, sau khi rớt), dùng lại lần nối đang chạy.</item>
    /// <item><see cref="Pump"/>: gọi đều trên một luồng (Unity: mỗi khung hình) để chuyển gói cho <see cref="Router"/>
    /// và báo <see cref="Closed"/> trên chính luồng đó.</item>
    /// <item><see cref="Requests"/>: gửi rồi chờ gói trả lời.</item>
    /// </list>
    /// Server giữ trạng thái đăng nhập theo kết nối: nối lại thì phải đăng nhập lại.
    /// </summary>
    public sealed class NetClient : IDisposable
    {
        readonly Func<GameConnection> _factory;
        GameConnection? _conn;
        Task<bool>? _connecting;
        volatile bool _inWorld;
        volatile bool _entered;
        volatile string? _closedReason;
        bool _closedReported;
        int _openedAt;

        public NetClient(ServerUri uri, Func<GameConnection>? factory = null)
        {
            Uri = uri ?? throw new ArgumentNullException(nameof(uri));
            _factory = factory ?? (() => new GameConnection());
            Requests = new NetRequests(Send, Router);
            // Đăng ký đầu tiên: handler khác của EnterResult gửi gói trong game ngay thì đã được nhận.
            Router.On(Opcodes.S2C.EnterResult, f => _entered = AuthMessages.EnterResult(f.Payload));
        }

        public ServerUri Uri { get; }
        public PacketRouter Router { get; } = new PacketRouter();
        public NetRequests Requests { get; }
        public TimeSpan ConnectTimeout { get; set; } = GameConnection.DefaultTimeout;

        /// <summary>Hạn chờ gói thử của <see cref="CheckAlive"/>.</summary>
        public TimeSpan ProbeTimeout { get; set; } = ReconnectSpec.ProbeTimeout;

        public ConnectionState State => _conn?.State ?? ConnectionState.Idle;
        public bool Connected => State == ConnectionState.Connected;

        /// <summary>Số lần đã mở kết nối mới (tăng mỗi lần nối): gói server chỉ gửi một lần cho mỗi kết nối (RegisterGuard…) ghi kèm số
        /// này, nối lại là phải chờ gói của kết nối mới.</summary>
        public int Generation { get; private set; }

        /// <summary>Kết nối đang mở đã bắt tay xong được bao lâu (mili giây); -1 khi chưa nối. Gói server gửi liền sau Welcome có thể chưa
        /// tới tay handler trong vài khung hình đầu.</summary>
        public int OpenForMs => Connected ? unchecked(Environment.TickCount - _openedAt) : -1;
        public string? ServerName => _conn?.ServerName;
        public int ServerVersion => _conn?.ServerVersion ?? 0;

        /// <summary>Đang ở trên bản đồ: Ping thưa ra (<see cref="GameConnection.InWorld"/>); giữ qua các lần nối lại.</summary>
        public bool InWorld
        {
            get => _inWorld;
            set
            {
                _inWorld = value;
                GameConnection? conn = _conn;
                if (conn != null) conn.InWorld = value;
            }
        }

        /// <summary>Số Ping hiện trên màn (mili giây), -1 khi chưa nối hay chưa đo được (<see cref="GameConnection.CurrentPing"/>).</summary>
        public int Ping => _conn?.CurrentPing() ?? -1;

        /// <summary>Lý do lần nối gần nhất thất bại hoặc kết nối gần nhất đóng.</summary>
        public string? LastError { get; private set; }

        /// <summary>Kết nối đang mở bị đóng (đứt mạng, Error, Kicked); gọi trên luồng gọi <see cref="Pump"/>.</summary>
        public event Action<string>? Closed;

        /// <summary>Lần <see cref="Closed"/> gần nhất là do server đóng kèm câu báo (gói Kicked hay Error), không phải đứt mạng.</summary>
        public bool ByServer { get; private set; }

        /// <summary>Như <see cref="ByServer"/>, riêng gói Kicked: bị đẩy ra, đừng tự vào lại (<see cref="GameConnection.Kicked"/>).</summary>
        public bool Kicked { get; private set; }

        /// <summary>Vì sao kết nối gần nhất đóng hay lần nối gần nhất hỏng (<see cref="CloseCause.None"/> khi đang mở): chỉ
        /// <see cref="CloseCause.Transport"/> mới tự nối lại (<see cref="ReconnectPolicy"/>).</summary>
        public CloseCause LastCause { get; private set; }

        public Task<bool> EnsureConnectedAsync()
        {
            if (Connected) return Task.FromResult(true);
            if (_connecting != null && !_connecting.IsCompleted) return _connecting;
            return _connecting = ConnectAsync();
        }

        async Task<bool> ConnectAsync()
        {
            _conn?.Dispose();
            _closedReported = false;
            _closedReason = null;
            ByServer = Kicked = false;
            LastCause = CloseCause.None;
            var conn = _factory();
            _entered = false;
            Generation++;
            conn.InWorld = _inWorld;
            _conn = conn;
            conn.Closed += reason =>
            {
                if (ReferenceEquals(_conn, conn)) _closedReason = reason;
            };
            try
            {
                await conn.ConnectAsync(Uri, ConnectTimeout).ConfigureAwait(false);
                if (!ReferenceEquals(_conn, conn)) return false; // Disconnect() trong lúc đang nối
                _openedAt = Environment.TickCount;
                LastError = null;
                return true;
            }
            catch (Exception e)
            {
                // Lần nối đã bị bỏ (Disconnect, hay đã có kết nối mới) mà báo hỏng muộn, ví dụ tra tên máy chủ bị treo: ghi vào đây thì
                // kết nối mới bị coi như đã báo đóng, lúc nó rớt sẽ không có Closed.
                if (!ReferenceEquals(_conn, conn)) return false;
                LastError = conn.CloseReason ?? e.Message;
                LastCause = conn.Cause == CloseCause.None ? CloseCause.Transport : conn.Cause;
                _closedReported = true;
                return false;
            }
        }

        /// <summary>
        /// Gửi một gói; false khi chưa nối, hay gói trong game mà kết nối này chưa vào game (<see cref="Opcodes.BeforeGame"/>). Lúc tự
        /// nối lại, màn cũ vẫn hiện trên kết nối mới chưa đăng nhập: hết giờ lời mời khiêu chiến, Enter ở ô chat… mà gửi đi thì server
        /// đóng kết nối và người chơi về màn Đăng nhập (games/README.md#kết-nối-lại). Chặn thì như lúc mất mạng.
        /// </summary>
        public bool Send(int opcode, byte[] payload)
        {
            GameConnection? conn = _conn;
            if (conn == null || !_entered && !Opcodes.BeforeGame(opcode)) return false;
            // Server cho rời game rồi mới làm các việc này.
            if (opcode == Opcodes.C2S.EnterGame || opcode == Opcodes.C2S.Login || opcode == Opcodes.C2S.LoginToken || opcode == Opcodes.C2S.Register)
                _entered = false;
            return conn.Send(opcode, payload);
        }

        public int Pump(int max = 256)
        {
            if (_conn == null)
            {
                Requests.Sweep();
                return 0;
            }
            Requests.Sweep();
            int n = _conn.Pump(Router, max);
            string? reason = _closedReason;
            if (reason != null && !_closedReported && _conn.Pending == 0)
            {
                _closedReported = true;
                LastError = reason;
                ByServer = _conn.ByServer;
                Kicked = _conn.Kicked;
                LastCause = _conn.Cause;
                Requests.FailAll(reason);
                Closed?.Invoke(reason);
            }
            return n;
        }

        /// <summary>App quay lại (tắt màn hình, ẩn app): gửi gói thử để biết sớm socket đã chết chưa
        /// (<see cref="GameConnection.Probe"/>). Chưa nối thì không làm gì.</summary>
        public void CheckAlive()
        {
            if (Connected) _conn?.Probe(ProbeTimeout);
        }

        /// <summary>
        /// Đóng kết nối (đăng xuất, server không trả lời…); lần gửi sau phải <see cref="EnsureConnectedAsync"/> lại.
        /// <paramref name="notify"/>: báo <see cref="Closed"/> như khi rớt mạng (gọi trên luồng gọi Pump), với
        /// <see cref="LastCause"/> = <paramref name="cause"/>.
        /// </summary>
        public void Disconnect(string? reason = null, bool notify = false, CloseCause cause = CloseCause.Client)
        {
            reason ??= L.T("net.error.client_closed");
            bool wasOpen = Connected;
            GameConnection? conn = _conn;
            _conn = null;
            _connecting = null;
            _closedReason = null;
            ByServer = Kicked = false;
            LastCause = cause;
            conn?.Close(reason);
            Requests.FailAll(reason);
            if (notify && wasOpen)
            {
                LastError = reason;
                Closed?.Invoke(reason);
            }
        }

        public void Dispose() => Disconnect();
    }
}
