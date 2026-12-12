using System;
using Games.Core.Craft;
using Games.Core.Map;
using Games.Core.Net;

namespace Games.Core.Smith
{
    /// <summary>
    /// Nơi cửa sổ Pháp sư gửi yêu cầu và nhận trả lời: server (chế độ Online, <see cref="RemoteSmith"/>) hay nguồn giả của
    /// Games.Dev (Offline). Event chạy trên luồng gọi Pump (Unity: luồng chính); nguồn giả trả lời ngay trong <see cref="Send"/>.
    /// </summary>
    public interface ISmithService
    {
        /// <summary>Gửi một lần hỏi giá / bắt đầu; false khi không gửi được (mất kết nối).</summary>
        bool Send(SmithRequest request);

        event Action<SmithQuote> Quoted;
        event Action<SmithResult> Finished;
        event Action<SmithPreview> Previewed;

        /// <summary>Server không làm (Notice, như <c>s2c/1256</c> của game gốc) khi đang chờ một yêu cầu: lời của server.</summary>
        event Action<string> Refused;

        /// <summary>Lời của <see cref="Refused"/> đã hiện trên màn (Online: Notice của server qua RemoteWorld), cửa sổ không báo lại.</summary>
        bool RefusalShown { get; }

        /// <summary>Mỗi khung (giây): hết hạn chờ sau một Notice thì báo <see cref="Refused"/>.</summary>
        void Tick(float dt);
    }

    /// <summary>
    /// Pháp sư của chế độ Online (bước 6 của docs/remake/client-server-plan.md): gửi SmithUpgrade/Fuse/Split/Transmute/Reelement/RingMerge
    /// (110–113, 116, 117), nhận SmithQuote 110, SmithResult 111, UpgradePreview 151. Server trả lời không được bằng Notice, nhưng
    /// Notice cũng tới vì việc khác (thư thưởng boss, Hiệu triệu của sứ quân, Đấu Trường): như <see cref="RemoteCraft"/>, Notice tới lúc
    /// đang chờ chỉ là lời từ chối khi SmithQuote / SmithResult không về trong <see cref="CraftSpec.RejectWait"/> giây (đếm bằng
    /// <see cref="Tick"/>).
    /// </summary>
    public sealed class RemoteSmith : ISmithService
    {
        readonly Func<int, byte[], bool> _send;
        int _pending;
        string? _notice;
        float _noticeAge;
        /// <summary><see cref="Tick"/> đã đếm hạn của Notice đang giữ (cửa sổ đang mở); false: Notice tới khi không ai đếm.</summary>
        bool _noticeCounted;

        public RemoteSmith(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteSmith(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.SmithQuote, f =>
            {
                Answered();
                Quoted?.Invoke(SmithMessages.Quote(f.Payload));
            });
            r.On(Opcodes.S2C.SmithResult, f =>
            {
                Answered();
                Finished?.Invoke(SmithMessages.Result(f.Payload));
            });
            r.On(Opcodes.S2C.UpgradePreview, f => Previewed?.Invoke(SmithMessages.Preview(f.Payload)));
            // Giữ Notice, chưa coi là từ chối: trả lời của yêu cầu có thể tới ngay sau (Notice của việc khác chen giữa). Notice mới
            // hơn thay cái đang giữ: lời từ chối của yêu cầu mới nhất tới sau Notice của việc khác.
            r.On(Opcodes.S2C.Notice, f =>
            {
                if (_pending == 0) return;
                _notice = WorldMessages.Notice(f.Payload);
                _noticeAge = 0;
                _noticeCounted = false;
            });
        }

        public event Action<SmithQuote>? Quoted;
        public event Action<SmithResult>? Finished;
        public event Action<SmithPreview>? Previewed;
        public event Action<string>? Refused;

        /// <summary>Số yêu cầu đã gửi chưa có trả lời.</summary>
        public int Pending => _pending;

        /// <summary>Notice của server đã hiện qua RemoteWorld.</summary>
        public bool RefusalShown => true;

        /// <summary>
        /// Một yêu cầu có trả lời. Notice đang giữ chỉ bỏ khi không còn yêu cầu nào chờ: còn yêu cầu khác thì Notice có thể là lời từ
        /// chối của nó (hai yêu cầu cùng chờ, một được một không).
        /// </summary>
        void Answered()
        {
            if (_pending > 0) _pending--;
            if (_pending == 0) _notice = null;
        }

        public bool Send(SmithRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (!_send(request.Opcode, SmithMessages.Request(request))) return false;
            // Notice còn giữ từ trước mà không ai đếm hạn (cửa sổ đóng): tính là lời từ chối của một yêu cầu cũ, không báo nữa (lời đã
            // hiện qua RemoteWorld) để yêu cầu mới không bị báo từ chối thay. Notice đang được đếm hạn (cửa sổ mở, bấm tiếp trong hạn
            // chờ) thì chưa biết là của việc khác hay không: giữ, đếm lại hạn cho yêu cầu mới. Trước đây bỏ luôn một yêu cầu đang chờ,
            // nên trả lời của yêu cầu cũ làm số chờ về 0 và lời từ chối của yêu cầu mới bị bỏ qua (hộp bận đứng tới hết giờ).
            if (_notice != null && !_noticeCounted)
            {
                Answered();
                _notice = null;
            }
            _noticeAge = 0;
            _pending++;
            return true;
        }

        public void Tick(float dt)
        {
            if (_pending == 0 || _notice == null) return;
            _noticeCounted = true;
            _noticeAge += Math.Max(0, dt);
            if (_noticeAge < CraftSpec.RejectWait) return;
            string text = _notice;
            Answered();
            _notice = null;
            Refused?.Invoke(text);
        }

        /// <summary>Đăng xuất, mất kết nối: bỏ các yêu cầu đang chờ.</summary>
        public void Reset()
        {
            _pending = 0;
            _notice = null;
        }
    }
}
