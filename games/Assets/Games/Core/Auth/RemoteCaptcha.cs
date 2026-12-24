using System;
using System.Threading.Tasks;
using Games.Core.Net;

namespace Games.Core.Auth
{
    /// <summary>
    /// Ô mã xác nhận của màn Đăng ký hay màn Đăng nhập. <see cref="Open"/> khi mở màn, <see cref="Close"/> khi đóng; ảnh mới (hay ẩn ô) tới
    /// qua <see cref="Changed"/> trên luồng gọi Pump. Null ở chế độ Offline.
    /// </summary>
    public interface ICaptchaField
    {
        /// <summary>Ảnh đang hiện; null khi không cần nhập.</summary>
        CaptchaImage? Current { get; }

        /// <summary>Có ảnh mới (thay ảnh, xoá ô nhập) hay không cần nhập nữa (null: ẩn ô).</summary>
        event Action<CaptchaImage?>? Changed;

        void Open();
        void Close();

        /// <summary>Nút đổi mã. False: lúc này không xin được (đang chờ ảnh, chưa nối, server không bật).</summary>
        bool Refresh();

        /// <summary>Đã xin ảnh, đang chờ server gửi.</summary>
        bool Waiting { get; }

        /// <summary>Xong khi ảnh đang chờ tới (hay hết hạn chờ); không chờ gì thì xong ngay.</summary>
        Task Settled();
    }

    /// <summary>
    /// Captcha trên game server, một đối tượng cho mỗi việc (<see cref="CaptchaPurpose"/>). Server nói bật hay tắt bằng RegisterGuard (sau
    /// Welcome): chưa nhận gói đó trên kết nối đang mở (server cũ, hay vừa nối lại) thì coi như tắt và không bao giờ gửi C2S Captcha.
    /// <list type="bullet">
    /// <item>Đăng ký: màn đang mở mà RegisterGuard bật tới (mở màn rồi mới nối xong) thì tự xin ảnh; mở màn lúc chưa nối thì tự nối.</item>
    /// <item>Đăng nhập: không tự nối (màn Đăng nhập chỉ nối khi bấm nút). Mỗi RegisterGuard có mã đăng nhập bật tới lúc màn đang mở hay một
    /// lần Login đang chờ trả lời (<see cref="BeginAttempt"/>) mà chưa có ảnh thì xin ảnh: server gửi lại gói đó ngay trước LoginResult khi
    /// Login bị chặn vì mã trên kết nối chưa xin ảnh. Ảnh giữ qua lần nối lại (mã gắn IP, không gắn kết nối).</item>
    /// </list>
    /// </summary>
    public sealed class RemoteCaptcha : ICaptchaField
    {
        /// <summary>Đang chờ ảnh thì nút đổi mã không gửi thêm trong chừng này mili giây; <see cref="Settled"/> cũng chỉ chờ tới đó.</summary>
        public const int WaitMs = 3000;

        readonly NetClient _net;
        bool _guardOn;
        int _guardConn = -1;
        bool _open;
        bool _waiting;
        int _askedAt, _askedConn = -1;
        /// <summary>Bấm đổi mã lúc chưa nối (đăng nhập): nối xong, RegisterGuard tới thì xin ảnh mới dù đang có ảnh.</summary>
        bool _refreshOnGuard;
        bool _attempt;
        int _attemptGuards;
        TaskCompletionSource<bool>? _settled;

        public RemoteCaptcha(NetClient net, CaptchaPurpose purpose = CaptchaPurpose.Register)
        {
            _net = net ?? throw new ArgumentNullException(nameof(net));
            Purpose = purpose;
            _net.Router.On(Opcodes.S2C.RegisterGuard, f => OnGuard(CaptchaMessages.ReadGuard(f.Payload).For(Purpose)));
            _net.Router.On(Opcodes.S2C.Captcha, f => OnCaptcha(CaptchaMessages.Read(f.Payload)));
        }

        public CaptchaPurpose Purpose { get; }

        bool ForLogin => Purpose == CaptchaPurpose.Login;

        public CaptchaImage? Current { get; private set; }

        public event Action<CaptchaImage?>? Changed;

        /// <summary>Kết nối đang mở đã nhận RegisterGuard bật cho việc này.</summary>
        public bool GuardOn => _guardOn && _guardConn == _net.Generation && _net.Connected;

        /// <summary>Đã xin ảnh trên kết nối đang mở và còn trong hạn chờ <see cref="WaitMs"/>.</summary>
        public bool Waiting => _waiting && GuardOn && _askedConn == _net.Generation && unchecked(Environment.TickCount - _askedAt) < WaitMs;

        public void Open()
        {
            _open = true;
            if (ForLogin)
            {
                // Ảnh của lần Login vừa bị trả lại (tự nối lại hỏng vì mã) thì dùng luôn; không tự nối.
                if (GuardOn && Current == null && !Waiting) Ask();
                return;
            }
            _waiting = false;
            if (GuardOn) Ask();
            else if (!_net.Connected) _ = _net.EnsureConnectedAsync(); // RegisterGuard tới sau Welcome: bật thì OnGuard xin ảnh
        }

        public void Close()
        {
            _open = false;
            _waiting = false;
            _refreshOnGuard = false;
            Current = null;
            Settle();
        }

        public bool Refresh()
        {
            if (!GuardOn)
            {
                if (_open && !_net.Connected)
                {
                    _refreshOnGuard = ForLogin;
                    _ = _net.EnsureConnectedAsync();
                }
                return false;
            }
            if (Waiting) return false;
            return Ask();
        }

        /// <summary>Đang chờ ảnh thì xong khi ảnh tới (hay server báo không cần nhập), lâu nhất tới hết hạn chờ; không chờ gì thì xong ngay.</summary>
        public Task Settled()
        {
            if (!Waiting) return Task.CompletedTask;
            _settled ??= new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            int left = WaitMs - unchecked(Environment.TickCount - _askedAt);
            return Task.WhenAny(_settled.Task, Task.Delay(Math.Max(1, left)));
        }

        /// <summary>Một gói Login sắp gửi: từ đây tới <see cref="EndAttempt"/> đếm RegisterGuard (mã đăng nhập bật) tới, và xin ảnh khi nó tới
        /// dù màn Đăng nhập không mở (tự nối lại).</summary>
        internal void BeginAttempt()
        {
            _attempt = true;
            _attemptGuards = 0;
        }

        /// <summary>Số RegisterGuard (mã đăng nhập bật) đã tới từ <see cref="BeginAttempt"/>.</summary>
        internal int AttemptGuards => _attemptGuards;

        internal void EndAttempt()
        {
            _attempt = false;
            _attemptGuards = 0;
        }

        /// <summary>Đăng nhập được: mã đang hiện đã dùng xong, ẩn ô mã.</summary>
        internal void Used()
        {
            _waiting = false;
            if (Current == null) return;
            Current = null;
            Changed?.Invoke(null);
        }

        bool Ask()
        {
            if (!_net.Send(Opcodes.C2S.Captcha, CaptchaMessages.Request(Purpose))) return false;
            _waiting = true;
            _refreshOnGuard = false;
            _askedAt = Environment.TickCount;
            _askedConn = _net.Generation;
            return true;
        }

        void Settle()
        {
            TaskCompletionSource<bool>? t = _settled;
            _settled = null;
            t?.TrySetResult(true);
        }

        void OnGuard(bool on)
        {
            _guardOn = on;
            _guardConn = _net.Generation;
            if (on)
            {
                if (!ForLogin)
                {
                    if (_open) Ask();
                    return;
                }
                if (_attempt) _attemptGuards++;
                if ((_open || _attempt) && (Current == null || _refreshOnGuard) && !Waiting) Ask();
                return;
            }
            _refreshOnGuard = false;
            if (Current == null) return;
            Current = null;
            Changed?.Invoke(null);
        }

        void OnCaptcha(CaptchaImage c)
        {
            if (c.Purpose != Purpose) return;
            _waiting = false;
            // Ảnh đăng nhập về muộn, màn đã đóng và không lần Login nào đang chờ: bỏ, lần mở màn sau xin ảnh mới.
            if (!ForLogin || _open || _attempt)
            {
                Current = c.Shown ? c : null;
                Changed?.Invoke(Current);
            }
            Settle();
        }
    }
}
