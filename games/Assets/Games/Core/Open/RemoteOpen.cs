using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Open
{
    /// <summary>
    /// Đập trứng, mở rương ở chế độ Online (bước 6 của docs/remake/client-server-plan.md; luật ở game-server/docs/rules/open.md).
    /// Game gốc nhận bảng phí <c>s2c/1272</c> lúc vào game; server này trả bảng khi client hỏi (<see cref="RequestFees"/>).
    /// <see cref="Open"/> gửi OpenItem và bật <see cref="Waiting"/> tới khi server trả lời: được thì OpenResult (rồi Notice
    /// "Bạn vừa nhận được …", "Đập … thành công, trừ …", CharacterInfo, BagSlots), không được thì chỉ một Notice. Mở nhiều
    /// (<see cref="Open(int, int)"/> với số món &gt; 1) nhận OpenBatch rồi Notice "Nhận: …", "Đập N … thành công, trừ …" (và lý do
    /// dừng khi túi đầy giữa chừng). Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteOpen
    {
        readonly Func<int, byte[], bool> _send;
        bool _asked;

        public RemoteOpen(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteOpen(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.OpenFees, f =>
            {
                Fees = OpenMessages.OpenFees(f.Payload);
                FeesChanged?.Invoke();
            });
            r.On(Opcodes.S2C.OpenResult, f =>
            {
                OpenResultRow v = OpenMessages.OpenResult(f.Payload);
                Last = v;
                Waiting = false;
                Opened?.Invoke(v);
            });
            r.On(Opcodes.S2C.OpenBatch, f =>
            {
                OpenBatchRow v = OpenMessages.OpenBatch(f.Payload);
                LastBatch = v;
                Waiting = false;
                OpenedMany?.Invoke(v);
            });
            // Bị từ chối (thiếu tiền, thiếu chỗ, món không mở được, đang trong trận): server chỉ gửi Notice.
            r.On(Opcodes.S2C.Notice, f => Waiting = false);
        }

        /// <summary>Bảng phí mới nhất của server; null khi chưa nhận.</summary>
        public IReadOnlyList<OpenFeeRow>? Fees { get; private set; }

        /// <summary>Lần đập gần nhất đã được; null khi chưa có.</summary>
        public OpenResultRow? Last { get; private set; }

        /// <summary>Lần mở nhiều gần nhất đã được; null khi chưa có.</summary>
        public OpenBatchRow? LastBatch { get; private set; }

        /// <summary>Đã gửi OpenItem, chưa có OpenResult, OpenBatch hay Notice.</summary>
        public bool Waiting { get; private set; }

        public event Action? FeesChanged;
        public event Action<OpenResultRow>? Opened;
        public event Action<OpenBatchRow>? OpenedMany;

        /// <summary>Hỏi bảng phí (OpenFees rỗng).</summary>
        public bool RequestFees()
        {
            bool ok = _send(Opcodes.C2S.OpenFees, Array.Empty<byte>());
            _asked |= ok;
            return ok;
        }

        /// <summary>Hỏi bảng phí một lần mỗi phiên (như <c>s2c/1272</c> chỉ đến lúc vào game).</summary>
        public void EnsureFees()
        {
            if (!_asked) RequestFees();
        }

        /// <summary>Đập món ở ô <paramref name="slot"/> của túi; false khi không gửi được (mất kết nối).</summary>
        public bool Open(int slot) => Open(slot, 1);

        /// <summary>
        /// Mở <paramref name="count"/> món cùng loại với món ở ô <paramref name="slot"/> (hết ô này server lấy ô khác cùng món). Một món
        /// thì gửi OpenItem cũ (<c>u8 ô</c>) để server cũ vẫn hiểu; nhiều món thì thêm <c>u16 số món</c>, kẹp ở <see cref="OpenBatch.MaxBatch"/>.
        /// </summary>
        public bool Open(int slot, int count)
        {
            if (slot < 0 || slot > byte.MaxValue || count < 1) return false;
            byte[] body = count == 1 ? OpenMessages.OpenItem(slot) : OpenMessages.OpenItem(slot, Math.Min(count, OpenBatch.MaxBatch));
            Waiting = _send(Opcodes.C2S.OpenItem, body);
            return Waiting;
        }

        /// <summary>Đăng xuất, mất kết nối: quên bảng phí và lần chờ của phiên cũ.</summary>
        public void Reset()
        {
            Fees = null;
            Last = null;
            LastBatch = null;
            Waiting = false;
            _asked = false;
        }
    }
}
