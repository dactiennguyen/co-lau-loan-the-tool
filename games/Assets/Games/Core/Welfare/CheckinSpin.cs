using System;

namespace Games.Core.Welfare
{
    /// <summary>
    /// Hiệu ứng xoay ô quà của tab Điểm danh (docs/app/hud-windows.md#điểm-danh-xoay-ô-quà), chép trường <c>f</c>, <c>g</c>, <c>h</c>,
    /// <c>i</c>, <c>j</c>, <c>k</c> của <c>com.g.g.sql</c> 1.1.2:
    /// <list type="bullet">
    /// <item><see cref="Start"/> = <c>sql.a(Z,String,sqbf)</c> 0x2f2d3c8 khi điểm danh được.</item>
    /// <item><see cref="Advance"/> = <c>sql.act</c> 0x2f2f878 (chỉ chạy khi tab Điểm danh đang hiện, <c>sqc.act</c> 0x2ecd7f0).</item>
    /// <item><see cref="Lit"/> = <c>sql.k()</c> 0x2f32aa8: ô có bốn góc chọn (<c>sql.b(Batch,sqbe)</c> 0x2f4439c gọi <c>sqbv.a</c> ở 0x2f4a438).</item>
    /// <item><see cref="Reset"/> = <c>sql.reset()</c> 0x2f2b20c.</item>
    /// </list>
    /// </summary>
    public sealed class CheckinSpin
    {
        int[]? _steps;
        int _total, _elapsed, _target = -1, _received = -1;
        string? _message;

        /// <summary>Đang xoay (<c>sql.f</c> khác null): nút Điểm danh mờ và chạm không gửi (<c>sql.a(FF)Z</c> 0x2f51244).</summary>
        public bool Spinning => _steps != null;

        /// <summary>Ô quà vừa nhận (<c>sql.k</c>), −1 khi chưa có.</summary>
        public int Received => _received;

        /// <summary>Thời gian đã chạy (ms, <c>sql.h</c>) và tổng các bước (<c>sql.g</c>).</summary>
        public int Elapsed => _elapsed;
        public int Total => _total;

        /// <summary>Số ô xoay qua với <paramref name="rewards"/> quà ngày (<c>sql.j()</c>).</summary>
        public static int Cells(int rewards) => Math.Min(CheckinSpinSpec.MaxCells, rewards);

        /// <summary>Số bước tới ô <paramref name="target"/> (<c>com.mh.f.sqa.h(II)</c> 0x1c12960).</summary>
        public static int StepCount(int cells, int target) => CheckinSpinSpec.Laps * cells + target + 1;

        /// <summary>
        /// Thời gian từng bước, ms (<c>com.mh.f.sqa.j(II)[I</c> 0x1c12b48): trọng số float <c>w = t·(t·4) + 1</c>, <c>t = s / (n − 1)</c>
        /// (n &lt; 2 thì 1), cộng dồn float; bước = <c>max(1, round(w·2000 / tổng))</c>. Bước đầu nhanh, chậm dần tới ô đích.
        /// </summary>
        public static int[] Steps(int cells, int target)
        {
            int n = StepCount(cells, target);
            if (n < 0) return new int[0];
            var w = new float[n];
            float sum = 0;
            for (int s = 0; s < n; s++)
            {
                float v = 1f;
                if (n >= 2)
                {
                    float t = s / (float)(n - 1);
                    v = t * (t * CheckinSpinSpec.Curve) + 1f;
                }
                w[s] = v;
                sum += v;
            }
            var steps = new int[n];
            for (int s = 0; s < n; s++) steps[s] = Math.Max(1, JavaRound(w[s] * CheckinSpinSpec.TotalMs / sum));
            return steps;
        }

        /// <summary><c>Math.round(float)</c> của Java: làm tròn nửa lên.</summary>
        public static int JavaRound(float v) => (int)Math.Floor(v + 0.5);

        /// <summary><c>com.mh.f.sqa.i(II)</c> 0x1c129e4: <c>b &lt; 1</c> thì −1, không thì phần dư <c>a % b</c>.</summary>
        static int Mod(int a, int b) => b < 1 ? -1 : a % b;

        /// <summary>
        /// Điểm danh được, quà ngày thứ <paramref name="pick"/>. Ô đích trong các ô xoay thì bắt đầu xoay từ ô 0 và giữ lời
        /// <paramref name="message"/> tới khi xong (trả null). Không thì (chỉ số âm hay ngoài các ô) không xoay: ô vừa nhận =
        /// <paramref name="pick"/> và trả lời để báo ngay.
        /// </summary>
        public string? Start(int pick, int rewards, string message)
        {
            int cells = Cells(rewards);
            if (pick < 0 || pick >= cells)
            {
                _received = pick;
                return message;
            }
            _target = pick;
            _steps = Steps(cells, pick);
            _total = 0;
            foreach (int d in _steps) _total += d;
            _elapsed = 0;
            _message = message;
            return null;
        }

        /// <summary>Game gốc hỏi lại bảng quà (<c>com.g.g.sqa.c</c>, <c>c2s/1236</c>) khi chỉ số quà không có trong bảng (<c>k ≥ i().size</c>).</summary>
        public static bool NeedsTable(int pick, int rewards) => pick >= rewards;

        /// <summary>
        /// Một khung hình <paramref name="seconds"/> giây: <c>h += round(delta·1000)</c>; tới <c>g + 720</c> thì xong, ô vừa nhận là ô đích.
        /// </summary>
        /// <returns>lời giữ từ <see cref="Start"/> khi vừa xong (báo lúc này), không thì null.</returns>
        public string? Advance(float seconds)
        {
            if (_steps == null) return null;
            _elapsed += JavaRound(seconds * 1000f);
            if (_elapsed < _total + CheckinSpinSpec.HoldMs) return null;
            _steps = null;
            _received = _target;
            string? m = _message;
            _message = null;
            return string.IsNullOrEmpty(m) ? null : m;
        }

        /// <summary>Đặt thời gian đã chạy (ảnh mock giữa lúc xoay).</summary>
        public void Seek(int elapsedMs)
        {
            if (_steps != null) _elapsed = Math.Max(0, elapsedMs);
        }

        /// <summary>
        /// Ô đang có bốn góc chọn (<c>sql.k()</c>): không xoay thì ô vừa nhận; đang chạy các bước thì bước đầu có <c>h</c> nhỏ hơn
        /// tổng tới hết bước đó, lấy dư số ô; hết bước thì ô đích nhấp nháy, tắt (−1) khi <c>(h − g) / 120</c> chẵn.
        /// </summary>
        public int Lit(int rewards)
        {
            if (_steps == null) return _received;
            if (_elapsed >= _total) return (_elapsed - _total) / CheckinSpinSpec.BlinkMs % 2 == 1 ? _target : -1;
            int end = 0;
            for (int s = 0; s < _steps.Length; s++)
            {
                end += _steps[s];
                if (_elapsed < end) return Mod(s, Cells(rewards));
            }
            return -1;
        }

        public void Reset()
        {
            _steps = null;
            _target = -1;
            _received = -1;
            _message = null;
            _elapsed = _total = 0;
        }
    }
}
