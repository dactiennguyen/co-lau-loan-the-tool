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
    /// dừng khi túi đầy giữa chừng). Hộp chọn loại đồ (<see cref="Choosers"/>) mở bằng <see cref="Choose"/>, hộp chọn món
    /// (<see cref="Pickers"/>) bằng <see cref="Pick"/>, trả lời như OpenItem. Lần mở chờ tới khi OpenResult / OpenBatch về, server báo
    /// Refused của OpenItem / OpenChoose / OpenPick, quá
    /// <see cref="CraftSpec.AnswerWait"/> giây không có gì về, hay mất kết nối (<see cref="PendingRequests"/>). Notice tới lúc chờ
    /// không phải lời từ chối: Notice cũng tới vì việc khác (thư thưởng boss, Hiệu triệu, Đấu Trường). Server cũ không có Refused:
    /// <see cref="NoticeGuess"/>. Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteOpen
    {
        readonly Func<int, byte[], bool> _send;
        readonly Func<double> _clock;
        readonly Func<int> _protocol;
        readonly PendingRequests _requests;
        readonly NoticeGuess _old;
        bool _asked;

        public RemoteOpen(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send, null, () => net.ServerVersion) { }

        /// <summary>
        /// Dựng trên router và hàm gửi bất kỳ (test); <paramref name="clock"/> là giây đơn điệu (null: đồng hồ máy);
        /// <paramref name="protocol"/> là số giao thức đã bắt tay (<see cref="NetClient.ServerVersion"/>), null là
        /// <see cref="Opcodes.ProtocolVersion"/>.
        /// </summary>
        public RemoteOpen(PacketRouter r, Func<int, byte[], bool> send, Func<double>? clock = null, Func<int>? protocol = null)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            if (clock == null)
            {
                Stopwatch watch = Stopwatch.StartNew();
                clock = () => watch.Elapsed.TotalSeconds;
            }
            _clock = clock;
            _protocol = protocol ?? (() => Opcodes.ProtocolVersion);
            _requests = new PendingRequests(r, clock, CraftSpec.AnswerWait);
            _old = new NoticeGuess(clock);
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
            r.On(Opcodes.S2C.OpenChoosers, f =>
            {
                Choosers = OpenMessages.OpenChoosers(f.Payload);
                ChoosersChanged?.Invoke();
            });
            r.On(Opcodes.S2C.OpenPickers, f =>
            {
                Pickers = OpenMessages.OpenPickers(f.Payload);
                ChoosersChanged?.Invoke();
            });
            r.On(Opcodes.S2C.Notice, f => _old.Noticed());
        }

        /// <summary>OpenResult / OpenBatch về: lần mở cũ nhất đang chờ có kết quả.</summary>
        void Answered()
        {
            _requests.Answered();
            _old.Answered();
        }

        /// <summary>Bảng phí mới nhất của server; null khi chưa nhận.</summary>
        public IReadOnlyList<OpenFeeRow>? Fees { get; private set; }

        /// <summary>Các hộp người chơi chọn loại đồ; null khi chưa nhận (server cũ không gửi).</summary>
        public IReadOnlyList<OpenChooserRow>? Choosers { get; private set; }

        /// <summary>Các hộp người chơi chọn đúng một món; null khi chưa nhận (server cũ không gửi).</summary>
        public IReadOnlyList<OpenPickerRow>? Pickers { get; private set; }

        /// <summary>Lần đập gần nhất đã được; null khi chưa có.</summary>
        public OpenResultRow? Last { get; private set; }

        /// <summary>Lần mở nhiều gần nhất đã được; null khi chưa có.</summary>
        public OpenBatchRow? LastBatch { get; private set; }

        /// <summary>
        /// Đã gửi OpenItem (hay OpenChoose, OpenPick), chưa có OpenResult, OpenBatch, Refused của nó, và chưa quá <see cref="CraftSpec.AnswerWait"/>
        /// giây. Server cũ: xem <see cref="NoticeGuess"/>.
        /// </summary>
        public bool Waiting
        {
            get
            {
                _requests.Expire();
                return _requests.Any || _old.Waiting;
            }
        }

        public event Action? FeesChanged;
        /// <summary>Danh sách hộp chọn loại đồ hay hộp chọn món vừa đổi.</summary>
        public event Action? ChoosersChanged;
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
            return Ask(Opcodes.C2S.OpenItem, body);
        }

        /// <summary>Mở hộp <paramref name="box"/> ở ô <paramref name="slot"/>, nhận một món loại <paramref name="kind"/> (mã của server).</summary>
        public bool Choose(int slot, uint box, int kind) =>
            slot >= 0 && slot <= byte.MaxValue && kind >= 0 && Ask(Opcodes.C2S.OpenChoose, OpenMessages.Choose(slot, box, kind));

        /// <summary>Mở hộp chọn món <paramref name="box"/> ở ô <paramref name="slot"/>, nhận món <paramref name="item"/> (mã của server).</summary>
        public bool Pick(int slot, uint box, uint item) =>
            slot >= 0 && slot <= byte.MaxValue && Ask(Opcodes.C2S.OpenPick, OpenMessages.Pick(slot, box, item));

        /// <summary>Gửi một lệnh có trả lời và bắt đầu chờ.</summary>
        bool Ask(int opcode, byte[] body)
        {
            bool sent = _send(opcode, body);
            if (_protocol() >= Opcodes.RefusedProtocol)
            {
                if (sent) _requests.Sent(opcode);
            }
            else _old.Asked(sent);
            return sent;
        }

        /// <summary>Đăng xuất, mất kết nối: quên bảng phí và lần chờ của phiên cũ.</summary>
        public void Reset()
        {
            Fees = null;
            Choosers = null;
            Pickers = null;
            Last = null;
            LastBatch = null;
            _requests.Clear();
            _old.Answered();
            _asked = false;
        }

        /// <summary>
        /// Server cũ hơn <see cref="Opcodes.RefusedProtocol"/> từ chối (thiếu tiền, thiếu chỗ, món không mở được, đang trong trận) chỉ bằng
        /// Notice. Notice của việc khác cũng tới giữa lúc chờ: chỉ ghi giờ, hết chờ khi quá <see cref="CraftSpec.RejectWait"/> giây mà
        /// OpenResult / OpenBatch chưa về (bấm Mở lần nữa trước đó là mở thêm một món). Giữ nguyên cách đoán cũ; xoá lớp này khi
        /// <see cref="Opcodes.MinServerProtocol"/> lên tới <see cref="Opcodes.RefusedProtocol"/>.
        /// </summary>
        sealed class NoticeGuess
        {
            readonly Func<double> _clock;
            bool _waiting;
            /// <summary>Lúc (giây của <see cref="_clock"/>) nhận Notice đầu tiên trong lần chờ; âm khi chưa có.</summary>
            double _noticeAt = -1;

            public NoticeGuess(Func<double> clock) => _clock = clock;

            public bool Waiting => _waiting && (_noticeAt < 0 || _clock() - _noticeAt < CraftSpec.RejectWait);

            public void Asked(bool sent)
            {
                _noticeAt = -1;
                _waiting = sent;
            }

            public void Noticed()
            {
                if (_waiting && _noticeAt < 0) _noticeAt = _clock();
            }

            public void Answered()
            {
                _waiting = false;
                _noticeAt = -1;
            }
        }
    }
}
