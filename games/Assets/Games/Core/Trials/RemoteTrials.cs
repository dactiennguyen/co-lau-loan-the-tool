using System;
using Games.Core.Net;

namespace Games.Core.Trials
{
    /// <summary>
    /// Thập Nhị Ải của chế độ Online (docs/remake/thap-nhi-ai-plan.md): giữ gói TrialInfo mới nhất và gửi lệnh của cửa sổ. Lệnh được trả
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
            // Bị từ chối (đang ở nơi cấm, đang trong trận…): Tự leo thôi, không gửi lại mãi.
            _requests.Refused += (op, text) => Stop();
            _requests.TimedOut += op => Stop();
            r.On(Opcodes.S2C.TrialInfo, f =>
            {
                Info = TrialMessages.Info(f.Payload);
                _requests.Answered();
                _open |= Info.Open;
                if (Info.State == TrialState.Lost || Info.State == TrialState.Won || Info.State == TrialState.None) Climber.On = false;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.BattleStart, f => _requests.Answered());
        }

        /// <summary>Lượt leo gần nhất; null khi phiên này chưa nhận (chưa mở ở NPC, server cũ).</summary>
        public TrialInfo? Info { get; private set; }

        public TrialClimber Climber { get; } = new TrialClimber();

        /// <summary>Đã gửi lệnh, server chưa trả lời.</summary>
        public bool Waiting => _requests.Any;

        /// <summary>Lượt leo, việc đang chờ hay Tự leo vừa đổi.</summary>
        public event Action? Changed;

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

        public void Climb(bool on)
        {
            if (Climber.On == on) return;
            Climber.On = on;
            Changed?.Invoke();
        }

        /// <summary>Mỗi khung: bỏ lệnh quá hạn.</summary>
        public void Tick() => _requests.Expire();

        void Stop()
        {
            Climber.On = false;
            Changed?.Invoke();
        }

        /// <summary>Phiên mới, mất kết nối.</summary>
        public void Reset()
        {
            Info = null;
            _open = false;
            Climber.On = false;
            _requests.Clear();
            Changed?.Invoke();
        }
    }
}
