using System;
using Games.Core.Net;

namespace Games.Core.Trials
{
    /// <summary>
    /// Thập Nhị Ải của chế độ Online (game-server/docs/rules/trials.md): giữ gói TrialInfo mới nhất và gửi lệnh của cửa sổ. Lệnh được trả
    /// bằng TrialInfo, riêng Vào ải bằng BattleStart; bị từ chối thì Notice rồi Refused. Chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteTrials
    {
        /// <summary>Hạn chờ trả lời, giây.</summary>
        const double Timeout = 10;

        readonly Func<int, byte[], bool> _send;
        readonly PendingRequests _requests;
        bool _open;

        public RemoteTrials(NetClient net, Func<double> clock)
            : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send, clock) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        /// <param name="clock">giây, chỉ tăng.</param>
        public RemoteTrials(PacketRouter r, Func<int, byte[], bool> send, Func<double> clock)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            _requests = new PendingRequests(r, clock, Timeout);
            _requests.Refused += (op, text) => Changed?.Invoke();
            _requests.TimedOut += op => Changed?.Invoke();
            r.On(Opcodes.S2C.TrialInfo, f =>
            {
                Info = TrialMessages.Info(f.Payload);
                Info.ReceivedMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                _requests.Answered();
                _open |= Info.Open;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.BattleStart, f =>
            {
                bool asked = Waiting;
                _requests.Answered();
                if (asked) Entered?.Invoke();
            });
        }

        /// <summary>Lượt leo gần nhất; null khi phiên này chưa nhận (chưa mở ở NPC, server cũ).</summary>
        public TrialInfo? Info { get; private set; }

        /// <summary>Đã gửi lệnh, server chưa trả lời.</summary>
        public bool Waiting => _requests.Any;

        /// <summary>Lượt leo hay việc đang chờ vừa đổi.</summary>
        public event Action? Changed;

        /// <summary>Lệnh đang chờ được trả bằng BattleStart: đã vào trận ải.</summary>
        public event Action? Entered;

        /// <summary>Server bảo mở cửa sổ từ lần hỏi trước: true một lần. Hỏi mỗi khung thay vì nghe event vì gói tới cả lúc màn bản đồ đang ẩn
        /// (vừa xong trận).</summary>
        public bool TakeOpen()
        {
            bool open = _open;
            _open = false;
            return open;
        }

        public bool Send(byte[] payload)
        {
            // Chưa nhận TrialInfo thì server có thể là bản cũ, gặp gói lạ sẽ ngắt kết nối.
            if (Info == null || Waiting || !_send(Opcodes.C2S.Trials, payload)) return false;
            _requests.Sent(Opcodes.C2S.Trials);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Mỗi khung: bỏ lệnh quá hạn.</summary>
        public void Tick() => _requests.Expire();

        /// <summary>Phiên mới, mất kết nối.</summary>
        public void Reset()
        {
            Info = null;
            _open = false;
            _requests.Clear();
            Changed?.Invoke();
        }
    }
}
