namespace Games.Core.Welfare
{
    /// <summary>
    /// Hiệu ứng xoay ô quà khi điểm danh được (docs/app/hud-windows.md#điểm-danh-xoay-ô-quà), đọc bằng giả lập 1.1.2:
    /// <c>sql.a(Z,String,sqbf)</c> 0x2f2d3c8, <c>com.mh.f.sqa.j(II)[I</c> 0x1c12b48, <c>sql.act</c> 0x2f2f878, <c>sql.k()</c> 0x2f32aa8,
    /// <c>sql.b(Batch,sqbe)</c> 0x2f4439c. Thời gian tính bằng ms như trường <c>h</c> của <c>sql</c>.
    /// </summary>
    public static class CheckinSpinSpec
    {
        /// <summary>Số ô quà ngày xoay qua tối đa: <c>sql.j()</c> 0x2f2cddc = <c>min(10, số quà)</c>.</summary>
        public const int MaxCells = 10;

        /// <summary>Tổng thời gian các bước (hằng 2000 nạp ở 0x1c13358, = <c>com.mh.f.sqa.f</c>), chia theo trọng số
        /// <c>1 + Curve·t²</c> (hằng 4,0 ở 0x1c12e68), <c>t</c> = bước / (số bước − 1).</summary>
        public const int TotalMs = 2000;
        public const float Curve = 4f;

        /// <summary>Số vòng đủ trước khi dừng: số bước = <c>Laps·số ô + ô đích + 1</c> (<c>sqa.h(II)</c> 0x1c12960: <c>2a + b + 1</c>).</summary>
        public const int Laps = 2;

        /// <summary>Sau bước cuối, ô đích nhấp nháy: tắt rồi sáng mỗi <c>BlinkMs</c> (<c>sql.k()</c> chia 120 ở 0x2f33fd8, = <c>sqa.h</c>),
        /// giữ <c>HoldMs</c> rồi mới xong (<c>sql.act</c> cộng 0x2d0 ở 0x2f309dc; 720 = 6·120, <c>sqa.i</c> = 6).</summary>
        public const int BlinkMs = 120, HoldMs = 720;
    }
}
