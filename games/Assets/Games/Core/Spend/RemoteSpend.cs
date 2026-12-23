using System;
using Games.Core.Net;

namespace Games.Core.Spend
{
    /// <summary>
    /// Mốc tiêu Kim của chế độ Online (game-server/docs/rules/spend.md): giữ SpendInfo mới nhất. Server gửi lúc vào game khi có đợt và mỗi
    /// khi đổi (vừa tiêu Kim, đợt mở hay hết, quản trị sửa, vừa bấm nhận); chưa nhận gói nào (server cũ, không có đợt) là không có đợt.
    /// Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteSpend
    {
        readonly Func<int, byte[], bool> _send;

        public RemoteSpend(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteSpend(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.SpendInfo, f => Set(SpendMessages.Info(f.Payload)));
        }

        public SpendInfo Info { get; private set; } = SpendInfo.Off;

        /// <summary>Vừa nhận SpendInfo (kể cả khi không đổi: trả lời của <see cref="Claim"/>) hay vừa <see cref="Reset"/>.</summary>
        public event Action? Changed;

        /// <summary>Nhận mốc <paramref name="id"/> (<see cref="SpendMessages.All"/>: mọi mốc nhận được). Chỉ gửi khi đang có đợt: server cũ
        /// ngắt kết nối khi gặp gói lạ. False khi không gửi được.</summary>
        public bool Claim(uint id) => Info.State != SpendEventState.Off && _send(Opcodes.C2S.SpendClaim, SpendMessages.Claim(id));

        /// <summary>Phiên mới: không có đợt tới khi server gửi lại.</summary>
        public void Reset() => Set(SpendInfo.Off);

        void Set(SpendInfo info)
        {
            Info = info;
            Changed?.Invoke();
        }
    }
}
