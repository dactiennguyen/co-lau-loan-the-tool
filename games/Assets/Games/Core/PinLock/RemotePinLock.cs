using System;
using Games.Core.Net;

namespace Games.Core.PinLock
{
    /// <summary>
    /// Khoá đồ của chế độ Online (game-server/docs/rules/pin-lock.md): giữ trạng thái mới nhất. Server gửi lúc vào game, trả lời mỗi lệnh,
    /// và tự gửi khi vừa chặn một việc vì đồ đang khoá (<see cref="Refused"/>). Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemotePinLock
    {
        readonly Func<int, byte[], bool> _send;
        /// <summary>Số lệnh server chưa trả lời. Mỗi lệnh có đúng một câu trả lời, theo thứ tự gửi.</summary>
        int _pending;

        public RemotePinLock(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemotePinLock(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.PinLock, f =>
            {
                PinLockInfo info = PinLockMessages.Info(f.Payload);
                Info = info;
                ReceivedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                bool answer = info.Op != PinLockOp.None;
                if (answer && _pending > 0) _pending--;
                Changed?.Invoke();
                // Còn chờ lệnh sau: đây là câu trả lời muộn của lệnh đã bỏ, lỗi của nó không còn nghĩa; việc đã xong thì vẫn báo.
                if (answer && (_pending == 0 || info.Ok)) Answered?.Invoke(info);
                else if (info.Refused) Refused?.Invoke();
            });
        }

        /// <summary>Trạng thái gần nhất; null khi server chưa có Khoá đồ.</summary>
        public PinLockInfo? Info { get; private set; }

        /// <summary>Lúc nhận <see cref="Info"/> (ms Unix): mốc của các số giây trong gói.</summary>
        public long ReceivedAt { get; private set; }

        /// <summary>Đã gửi lệnh, server chưa trả lời.</summary>
        public bool Waiting => _pending > 0;

        /// <summary>Có gói PinLock mới hay vừa <see cref="Reset"/>.</summary>
        public event Action? Changed;

        /// <summary>Server trả lời một lệnh (chạy sau <see cref="Changed"/>); không chạy cho lỗi của lệnh mà sau nó đã gửi lệnh khác.</summary>
        public event Action<PinLockInfo>? Answered;

        /// <summary>Server vừa chặn một việc vì đồ đang khoá (chạy sau <see cref="Changed"/>).</summary>
        public event Action? Refused;

        // Chỉ gửi sau khi đã nhận PinLock: server cũ ngắt kết nối khi gặp gói lạ.
        public bool Do(PinLockOp op, params string[] texts)
        {
            if (Info == null || !_send(Opcodes.C2S.PinLock, PinLockMessages.Do(op, texts))) return false;
            _pending++;
            return true;
        }

        /// <summary>Phiên mới, mất kết nối: quên trạng thái cũ.</summary>
        public void Reset()
        {
            Info = null;
            _pending = 0;
            Changed?.Invoke();
        }
    }
}
