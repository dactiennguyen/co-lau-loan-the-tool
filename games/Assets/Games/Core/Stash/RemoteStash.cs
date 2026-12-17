using System;
using Games.Core.Net;

namespace Games.Core.Stash
{
    /// <summary>
    /// Kho đồ của chế độ Online (game-server/docs/rules/stash.md): giữ bản Stash mới nhất. Cửa sổ chỉ mở khi server bảo
    /// (<see cref="Opened"/>, sau dòng "Kho đồ" của NPC). Mỗi lệnh được trả bằng một gói Stash, kể cả khi bị từ chối (Notice đi trước).
    /// Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteStash
    {
        readonly Func<int, byte[], bool> _send;

        public RemoteStash(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteStash(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.Stash, f =>
            {
                StashInfo info = StashMessages.Info(f.Payload);
                Info = info;
                Waiting = false;
                Changed?.Invoke();
                if (info.Open) Opened?.Invoke();
            });
        }

        /// <summary>Kho đồ gần nhất; null khi phiên này chưa nhận (chưa mở ở NPC, server cũ).</summary>
        public StashInfo? Info { get; private set; }

        /// <summary>Đã gửi lệnh, server chưa trả lời.</summary>
        public bool Waiting { get; private set; }

        /// <summary>Có gói Stash mới hay vừa <see cref="Reset"/>.</summary>
        public event Action? Changed;

        /// <summary>Server bảo mở cửa sổ Kho đồ (chạy sau <see cref="Changed"/>).</summary>
        public event Action? Opened;

        public bool Deposit(int bagSlot, uint item, int quantity) => Send(StashMessages.Deposit(bagSlot, item, quantity));
        public bool Withdraw(int stashSlot, uint item, int quantity) => Send(StashMessages.Withdraw(stashSlot, item, quantity));
        public bool Sort() => Send(StashMessages.Sort());

        /// <summary>Phiên mới, mất kết nối: quên kho cũ.</summary>
        public void Reset()
        {
            Info = null;
            Waiting = false;
            Changed?.Invoke();
        }

        // Chỉ gửi sau khi đã nhận Stash: server cũ ngắt kết nối khi gặp gói lạ.
        bool Send(byte[] payload)
        {
            if (Info == null || !_send(Opcodes.C2S.Stash, payload)) return false;
            Waiting = true;
            return true;
        }
    }
}
