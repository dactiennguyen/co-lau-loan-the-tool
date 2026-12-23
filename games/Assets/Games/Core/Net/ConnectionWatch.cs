namespace Games.Core.Net
{
    /// <summary>
    /// Kết nối còn sống không, khi socket chưa báo lỗi (games/README.md#kết-nối-lại):
    /// <list type="bullet">
    /// <item>Giữ kết nối như <c>com.mh.x.sqe</c> của game gốc (captures/evidence-ping-0212/README.md): trên bản đồ mỗi lần tới giờ
    /// gửi gói giữ kết nối mà đã có <see cref="MaxUnanswered"/> gói gửi đi chưa có gói nào về thì coi là mất kết nối.</item>
    /// <item>Gói thử khi app quay lại (bản làm lại thêm): không có gói nào về trong hạn thì coi là mất kết nối, để không phải chờ
    /// tới lượt giữ kết nối kế tiếp.</item>
    /// <item>Ngoài bản đồ, kể cả trong trận (bản làm lại thêm): Ping chỉ gửi khi cái trước đã có trả lời, nên luật thứ nhất không bao giờ
    /// đếm đủ. Im lặng quá hạn sau một Ping (<see cref="Silent"/>) thì coi là mất kết nối, kẻo trận tự động đứng chờ mãi.</item>
    /// </list>
    /// Mili giây của đồng hồ đơn điệu. An toàn khi gọi từ nhiều luồng (luồng đọc, luồng Ping).
    /// </summary>
    public sealed class ConnectionWatch
    {
        /// <summary>Số gói giữ kết nối không được trả lời trước khi bỏ (<c>sqe</c>: lần thứ tư tới giờ thì trả 2, "keep-alive het han").</summary>
        public const int MaxUnanswered = 3;

        readonly object _gate = new object();
        int _unanswered;
        long _probeUntil = -1, _silentUntil = -1;

        /// <summary>Số gói giữ kết nối đã gửi từ lần nhận gói gần nhất.</summary>
        public int Unanswered
        {
            get { lock (_gate) return _unanswered; }
        }

        /// <summary>Đang chờ trả lời gói thử.</summary>
        public bool Probing
        {
            get { lock (_gate) return _probeUntil >= 0; }
        }

        /// <summary>Nhận một gói bất kỳ: kết nối còn sống. Game gốc xoá bộ đếm từ một sự kiện của luồng đọc (<c>sqnh.e()</c> →
        /// <c>sqe.a()</c>); sự kiện nào chưa rõ, bản làm lại tính mọi gói.</summary>
        public void Received()
        {
            lock (_gate)
            {
                _unanswered = 0;
                _probeUntil = _silentUntil = -1;
            }
        }

        /// <summary>Vừa gửi một gói giữ kết nối trên bản đồ.</summary>
        public void KeepAliveSent()
        {
            lock (_gate) _unanswered++;
        }

        /// <summary>Tới giờ gửi gói giữ kết nối: true khi đã đủ <see cref="MaxUnanswered"/> gói chưa trả lời, phải đóng thay vì gửi.</summary>
        public bool KeepAliveExpired
        {
            get { lock (_gate) return _unanswered >= MaxUnanswered; }
        }

        /// <summary>Ngoài bản đồ còn Ping chưa có trả lời: chờ một gói bất kỳ tới <paramref name="now"/> + <paramref name="timeoutMs"/>.
        /// Đang chờ thì giữ hạn cũ; có gói về thì hạn tính lại.</summary>
        public void Expect(long now, long timeoutMs)
        {
            lock (_gate)
            {
                if (_silentUntil < 0) _silentUntil = now + timeoutMs;
            }
        }

        /// <summary>Luồng Ping vừa bị ngừng một lúc (app ở nền): gói về trong lúc đó có thể chưa đọc, cho thêm trọn hạn chờ.</summary>
        public void Resumed(long now, long timeoutMs)
        {
            lock (_gate)
            {
                if (_silentUntil >= 0) _silentUntil = now + timeoutMs;
            }
        }

        /// <summary>Đã quá hạn của <see cref="Expect"/> mà chưa có gói nào về.</summary>
        public bool Silent(long now)
        {
            lock (_gate) return _silentUntil >= 0 && now >= _silentUntil;
        }

        /// <summary>Bắt đầu chờ gói thử tới <paramref name="now"/> + <paramref name="timeoutMs"/>. Đang chờ thì giữ hạn cũ.</summary>
        public void Probe(long now, long timeoutMs)
        {
            lock (_gate)
            {
                if (_probeUntil < 0) _probeUntil = now + timeoutMs;
            }
        }

        /// <summary>Gói thử đã quá hạn mà chưa có gói nào về.</summary>
        public bool ProbeExpired(long now)
        {
            lock (_gate) return _probeUntil >= 0 && now >= _probeUntil;
        }
    }
}
