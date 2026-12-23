using System;
using Games.Core.Net;

namespace Games.Core.Referral
{
    /// <summary>
    /// Mã giới thiệu của chế độ Online (game-server/docs/rules/referral.md). Server gửi ReferralState lúc vào game khi đang mở và mỗi lần
    /// quản trị lưu; chưa nhận (server cũ, đang tắt) là đóng. Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteReferral
    {
        readonly Func<int, byte[], bool> _send;

        public RemoteReferral(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteReferral(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.ReferralState, f => Set(ReferralMessages.State(f.Payload), Info));
            r.On(Opcodes.S2C.ReferralInfo, f =>
            {
                ReferralInfo? info = ReferralMessages.Info(f.Payload);
                Set(info != null, info);
            });
        }

        /// <summary>Đang mở: tab Giới thiệu hiện.</summary>
        public bool On { get; private set; }

        /// <summary>Trả lời gần nhất của <see cref="Ask"/>, <see cref="Enter"/>; null khi chưa hỏi hay đang đóng.</summary>
        public ReferralInfo? Info { get; private set; }

        /// <summary>Vừa nhận gói (kể cả khi không đổi) hay vừa <see cref="Reset"/>.</summary>
        public event Action? Changed;

        /// <summary>Hỏi mã của mình và những người đã nhập. Đang đóng thì không gửi: server cũ ngắt kết nối khi gặp gói lạ.</summary>
        public bool Ask() => On && _send(Opcodes.C2S.Referral, ReferralMessages.Ask());

        /// <summary>Nhập mã của người khác; kết quả là Notice rồi ReferralInfo.</summary>
        public bool Enter(string code) => On && _send(Opcodes.C2S.Referral, ReferralMessages.Enter(code));

        /// <summary>Phiên mới: đóng tới khi server gửi lại.</summary>
        public void Reset() => Set(false, null);

        void Set(bool on, ReferralInfo? info)
        {
            On = on;
            Info = on ? info : null;
            Changed?.Invoke();
        }
    }
}
