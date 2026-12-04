using System;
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
    }

    /// <summary>
    /// Pháp sư của chế độ Online (bước 6 của docs/remake/client-server-plan.md): gửi SmithUpgrade/Fuse/Split/Transmute/Reelement/RingMerge
    /// (110–113, 116, 117), nhận SmithQuote 110, SmithResult 111, UpgradePreview 151. Server trả lời không được bằng Notice: khi
    /// đang chờ một yêu cầu thì báo <see cref="Refused"/>.
    /// </summary>
    public sealed class RemoteSmith : ISmithService
    {
        readonly Func<int, byte[], bool> _send;
        int _pending;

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
            r.On(Opcodes.S2C.Notice, f =>
            {
                if (_pending == 0) return;
                Answered();
                Refused?.Invoke(WorldMessages.Notice(f.Payload));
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

        void Answered()
        {
            if (_pending > 0) _pending--;
        }

        public bool Send(SmithRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (!_send(request.Opcode, SmithMessages.Request(request))) return false;
            _pending++;
            return true;
        }

        /// <summary>Đăng xuất, mất kết nối: bỏ các yêu cầu đang chờ.</summary>
        public void Reset() => _pending = 0;
    }
}
