using Games.Core.Text;

namespace Games.UI.Specs
{
    /// <summary>
    /// Hộp chờ có hẹn giờ: hàm dựng <c>com.g.e.sqjk(sqjp)</c> (jadx) mà nút Mở dùng sau <c>c2s/51</c> (<c>com.g.l.sqa.b</c>
    /// 0x321fd50: <c>sqjk.b().a(10).a(new sqd())</c>, <c>sqjk.a(Stage, sqjp)</c>). REA 02/12: captures/evidence-open-0212/README.md.
    /// Khác hộp chờ thường (<see cref="DialogSpec.Wait"/>): chữ kiểu <c>lb-while-bd-18</c> không tô màu, ô bảng
    /// <c>defaults().pad(4)</c>, bảng không pad; Dialog pad 10 và <c>add()</c> vào hàng 1 cột 1 (cách 6 trái, 6 trên).
    /// </summary>
    public static class TimedWaitSpec
    {
        /// <summary><c>sqjp.a</c> mặc định <c>sqjk.b</c> = "Vui lòng chờ...".</summary>
        public static string Text => DialogSpec.Wait.Text;

        /// <summary><c>sqjp.a(10)</c> ghi trường <c>c</c> (0x2dac9ec) → <c>sqjk.i</c>; <c>sqjk.act</c> cộng delta vào <c>h</c> (giây,
        /// 0x2db0cfc) và gọi <c>g()</c> khi <c>h ≥ i</c> (<c>fcmp</c> 0x2db1b9c, <c>b.ge</c>).</summary>
        public const float Seconds = 10;

        /// <summary>Runnable <c>com.g.l.sqd.run</c> (0x321caec): toast <c>com.g.o.sqr.a</c> chuỗi này (pool 49763).</summary>
        public static string TimeoutText => L.T("common.error.timeout");

        public const float DialogPad = 10, DialogSpace = 6, CellPad = 4;
        public const float Spinner = DialogSpec.Wait.Spinner, LabelTop = 12, LabelWidth = 260;
        public const float LabelSize = 18;

        /// <summary>Cao một dòng <c>chelthm</c> 18: cap 13,125 − 2 × (−3,375) = 19,875, Table làm tròn lên 20
        /// (<c>gdx_layout.py font chelthm.fnt 18</c>).</summary>
        public const float LabelH = 20;

        /// <summary>Cột bảng = max(45 + 2·4, 260 + 2·4) = 268; hàng 1 = 45 + 8, hàng 2 = 12 + 20 + 4.</summary>
        public const float TableW = LabelWidth + 2 * CellPad, TableH = Spinner + 2 * CellPad + LabelTop + LabelH + CellPad;

        public const float Width = DialogPad + DialogSpace + TableW + DialogPad, Height = DialogPad + DialogSpace + TableH + DialogPad;
    }
}
