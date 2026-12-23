using System;
using System.Collections.Generic;

namespace Games.Core.Net
{
    /// <summary>
    /// Đo Ping như game gốc (com.mh.x.sqo, captures/evidence-ping-0212/README.md): Ping = thời gian từ lúc gửi gói giữ kết nối
    /// tới lúc nhận gói trả lời.
    /// <list type="bullet">
    /// <item>Mỗi lần gửi ghi giờ gửi vào hàng đợi tối đa <see cref="MaxPending"/>; đầy thì bỏ giờ cũ nhất.</item>
    /// <item>Mỗi gói trả lời lấy giờ gửi cũ nhất ra (vào trước ra trước, không ghép theo số):
    /// <c>Ping = giờ nhận − giờ gửi</c>, không làm mượt. Trả lời khi không có gì đang chờ thì bỏ qua.</item>
    /// <item><see cref="Current"/>: số hiện trên màn; gói trả lời về trễ thì số tăng dần theo thời gian đã chờ.</item>
    /// </list>
    /// Giờ tính bằng mili giây của đồng hồ đơn điệu (game gốc: System.nanoTime / 1 000 000). An toàn khi gọi từ nhiều luồng.
    /// </summary>
    public sealed class PingMeter
    {
        public const int MaxPending = 8;
        /// <summary>Ngoài bản đồ chỉ gửi gói thử khi không có gói nào đang chờ và đã qua chừng này mili giây (sqo.c).</summary>
        public const int ProbeGapMs = 2000;
        /// <summary>Chưa có lần đo nào: chỉ hiện thời gian chờ khi đã chờ ít nhất chừng này mili giây (sqo.d).</summary>
        public const int FirstShowMs = 1000;

        readonly object _gate = new object();
        readonly Queue<long> _sent = new Queue<long>(MaxPending);
        long _lastSent;
        bool _anySent;
        int _rtt = -1;

        /// <summary>Lần đo gần nhất (mili giây), -1 khi chưa đo được.</summary>
        public int LastRtt
        {
            get { lock (_gate) return _rtt; }
        }

        public int Pending
        {
            get { lock (_gate) return _sent.Count; }
        }

        /// <summary>Vừa gửi một gói giữ kết nối lúc <paramref name="now"/>.</summary>
        public void Sent(long now)
        {
            lock (_gate)
            {
                if (_sent.Count == MaxPending) _sent.Dequeue();
                _sent.Enqueue(now);
                _lastSent = now;
                _anySent = true;
            }
        }

        /// <summary>Nhận gói trả lời lúc <paramref name="now"/>. Trả lần đo mới, hoặc -1 khi không có gói nào đang chờ.</summary>
        public int Received(long now)
        {
            lock (_gate)
            {
                if (_sent.Count == 0) return -1;
                long t0 = _sent.Dequeue();
                _rtt = Clamp(now - t0);
                return _rtt;
            }
        }

        /// <summary>Được gửi gói thử chưa (ngoài bản đồ): không có gói đang chờ và đã qua <see cref="ProbeGapMs"/> từ lần gửi trước.</summary>
        public bool CanProbe(long now)
        {
            lock (_gate) return _sent.Count == 0 && (!_anySent || now - _lastSent >= ProbeGapMs);
        }

        /// <summary>Mili giây từ lần gửi gần nhất; chưa gửi lần nào thì <see cref="long.MaxValue"/>.</summary>
        public long SinceLastSent(long now)
        {
            lock (_gate) return _anySent ? now - _lastSent : long.MaxValue;
        }

        /// <summary>
        /// Số Ping hiện trên màn lúc <paramref name="now"/> (sqo.d):
        /// không có gói đang chờ thì là lần đo gần nhất; có thì so với thời gian gói cũ nhất đã chờ, lấy số lớn hơn.
        /// Chưa đo được lần nào thì chỉ hiện thời gian chờ khi đã chờ ít nhất <see cref="FirstShowMs"/>, chưa thì -1.
        /// </summary>
        public int Current(long now)
        {
            lock (_gate)
            {
                if (_sent.Count == 0) return _rtt;
                int elapsed = Clamp(now - _sent.Peek());
                if (_rtt < 0) return elapsed >= FirstShowMs ? elapsed : -1;
                return Math.Max(_rtt, elapsed);
            }
        }

        static int Clamp(long ms) => (int)Math.Max(0, Math.Min(ms, int.MaxValue));
    }
}
