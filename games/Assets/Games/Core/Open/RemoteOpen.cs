using System;
using System.Collections.Generic;
using System.Diagnostics;
using Games.Core.Craft;
using Games.Core.Net;

namespace Games.Core.Open
{
    /// <summary>
    /// Đập trứng, mở rương ở chế độ Online (bước 6 của docs/remake/client-server-plan.md; luật ở game-server/docs/rules/open.md).
    /// Game gốc nhận bảng phí <c>s2c/1272</c> lúc vào game; server này trả bảng khi client hỏi (<see cref="RequestFees"/>).
    /// <see cref="Open"/> gửi OpenItem và bật <see cref="Waiting"/> tới khi server trả lời: được thì OpenResult (rồi Notice
    /// "Bạn vừa nhận được …", "Đập … thành công, trừ …", CharacterInfo, BagSlots), không được thì chỉ một Notice. Mở nhiều
    /// (<see cref="Open(int, int)"/> với số món &gt; 1) nhận OpenBatch rồi Notice "Nhận: …", "Đập N … thành công, trừ …" (và lý do
    /// dừng khi túi đầy giữa chừng). Notice cũng tới vì việc khác (thư thưởng boss, Hiệu triệu, Đấu Trường): như
    /// <see cref="RemoteCraft"/>, Notice tới lúc chờ chỉ là lời từ chối khi OpenResult / OpenBatch không về trong
    /// <see cref="CraftSpec.RejectWait"/> giây. Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteOpen
    {
        readonly Func<int, byte[], bool> _send;
        readonly Func<double> _clock;
        bool _asked, _waiting;
        /// <summary>Lúc (giây của <see cref="_clock"/>) nhận Notice đầu tiên trong lần chờ; âm khi chưa có.</summary>
        double _noticeAt = -1;

        public RemoteOpen(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test); <paramref name="clock"/> là giây đơn điệu (null: đồng hồ máy).</summary>
        public RemoteOpen(PacketRouter r, Func<int, byte[], bool> send, Func<double>? clock = null)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            if (clock == null)
            {
                Stopwatch watch = Stopwatch.StartNew();
                clock = () => watch.Elapsed.TotalSeconds;
            }
            _clock = clock;
            r.On(Opcodes.S2C.OpenFees, f =>
            {
                Fees = OpenMessages.OpenFees(f.Payload);
                FeesChanged?.Invoke();
            });
            r.On(Opcodes.S2C.OpenResult, f =>
            {
                OpenResultRow v = OpenMessages.OpenResult(f.Payload);
                Last = v;
                Answered();
                Opened?.Invoke(v);
            });
            r.On(Opcodes.S2C.OpenBatch, f =>
            {
                OpenBatchRow v = OpenMessages.OpenBatch(f.Payload);
                LastBatch = v;
                Answered();
                OpenedMany?.Invoke(v);
            });
            // Bị từ chối (thiếu tiền, thiếu chỗ, món không mở được, đang trong trận): server chỉ gửi Notice. Notice của việc khác
            // cũng tới giữa lúc chờ: chỉ ghi giờ, hết chờ khi quá hạn mà OpenResult / OpenBatch chưa về (bấm Mở lần nữa trước đó là
            // mở thêm một món).
            r.On(Opcodes.S2C.Notice, f =>
            {
                if (_waiting && _noticeAt < 0) _noticeAt = _clock();
            });
        }

        void Answered()
        {
            _waiting = false;
            _noticeAt = -1;
        }

        /// <summary>Bảng phí mới nhất của server; null khi chưa nhận.</summary>
        public IReadOnlyList<OpenFeeRow>? Fees { get; private set; }

        /// <summary>Lần đập gần nhất đã được; null khi chưa có.</summary>
        public OpenResultRow? Last { get; private set; }

        /// <summary>Lần mở nhiều gần nhất đã được; null khi chưa có.</summary>
        public OpenBatchRow? LastBatch { get; private set; }

        /// <summary>
        /// Đã gửi OpenItem, chưa có OpenResult, OpenBatch, hay một Notice đã tới được <see cref="CraftSpec.RejectWait"/> giây mà kết quả
        /// vẫn chưa về (lời từ chối).
        /// </summary>
        public bool Waiting => _waiting && (_noticeAt < 0 || _clock() - _noticeAt < CraftSpec.RejectWait);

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
            _noticeAt = -1;
            _waiting = _send(Opcodes.C2S.OpenItem, body);
            return _waiting;
        }

        /// <summary>Đăng xuất, mất kết nối: quên bảng phí và lần chờ của phiên cũ.</summary>
        public void Reset()
        {
            Fees = null;
            Last = null;
            LastBatch = null;
            Answered();
            _asked = false;
        }
    }
}
