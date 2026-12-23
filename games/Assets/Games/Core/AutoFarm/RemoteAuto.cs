using System;
using Games.Core.Net;

namespace Games.Core.AutoFarm
{
    /// <summary>
    /// Tự động của chế độ Online (game-server/docs/rules/auto.md): gửi Auto (C2S 210), nhận AutoStatus (S2C 210). Trạng thái
    /// tới lúc không ai nghe (màn bản đồ đang ẩn trong trận) thì giữ cái mới nhất cho <see cref="TakeStatus"/>. Event chạy
    /// trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteAuto
    {
        readonly Func<int, byte[], bool> _send;
        AutoStatus? _unclaimed;

        public RemoteAuto(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        public RemoteAuto(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.AutoStatus, f =>
            {
                AutoStatus v = AutoMessages.Status(f.Payload);
                if (Status != null) Status(v);
                else _unclaimed = v;
            });
        }

        public event Action<AutoStatus>? Status;

        /// <summary>Gửi một gói Auto đã dựng (<see cref="AutoMessages"/>); false khi mất kết nối.</summary>
        public bool Send(byte[] payload) => _send(Opcodes.C2S.Auto, payload);

        public AutoStatus? TakeStatus()
        {
            AutoStatus? v = _unclaimed;
            _unclaimed = null;
            return v;
        }

        public void Reset() => _unclaimed = null;
    }
}
