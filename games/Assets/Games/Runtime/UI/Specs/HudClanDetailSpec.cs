using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Hộp chi tiết một sứ quân <c>com.g.r.sqbg</c> (mở khi chạm một dòng danh sách; docs/app/hud-windows.md#chi-tiết-sứ-quân-comgrsqbg).
    /// Khung <c>com.g.e.sqbb</c> tiêu đề "Sứ quân" như hộp Khiêu chiến (<see cref="HudDuelSpec"/>). Mọi số [Đo code: hàm dựng <c>sqbg</c>
    /// (jadx), <c>sqbg.b()</c> 0x3651dc4 chạy giả lập, <c>sqcx.draw</c> 0x36df8d0 / <c>getPrefHeight</c> 0x36de940]; toạ độ tính trong ô nội
    /// dung (y xuống), ô nội dung rộng 420 (<c>f5041c</c>).
    /// </summary>
    public static class HudClanDetailSpec
    {
        public const float Width = 420;
        /// <summary>Bốn hàng: 6 + 80, 4 + 72, 4 + 64, 10 + 40 = 280; <c>sqbb</c> thêm hàng trống 12.</summary>
        public const float ContentH = 280, Spacer = 12;

        /// <summary>Hàng 1 (Table rộng 410, padTop 6): cờ lớn <c>sqa(sqh.bz[cờ])</c> 64 × 80 padRight 14.</summary>
        public static readonly Rect Banner = new Rect(5, 6, 64, 80);

        /// <summary>
        /// <c>e = sqcx(330)</c> growX (rộng 332), cao 80: ba dòng xếp từ trên, cả khối giữa theo chiều cao. Dòng 0 tên (<c>sqez.s</c>
        /// chelthm 18, cao dòng 22, màu <c>sqcj.a</c> = 0b1b59), dòng 1 "Cấp d[, hạng m]", dòng 2 "Chủ soái: j" (<c>sqez.I</c> regular 16,
        /// cao dòng 20, màu <c>sqcj.b</c> = 26324f). Khối 62 trong 80: lệch 9.
        /// </summary>
        public static readonly Rect Name = new Rect(83, 15, 332, 22);
        public static readonly Rect Level = new Rect(83, 37, 332, 20);
        public static readonly Rect Leader = new Rect(83, 57, 332, 20);

        /// <summary><c>f = sqcx(400)</c> width 400 height 72 padTop 4 (x 10, y 90): "Quân số", "Thanh thế", "Cách nhận người" regular 16 màu
        /// 26324f; khối 60 trong 72: lệch 6.</summary>
        public static readonly Rect Members = new Rect(10, 96, 400, 20);
        public static readonly Rect Prestige = new Rect(10, 116, 400, 20);
        public static readonly Rect Admission = new Rect(10, 136, 400, 20);

        /// <summary>Ô cáo thị <c>sqce</c> (nền <c>row_card</c>, pad 4 10 4 10) 420 × 64 padTop 4 (y 166).</summary>
        public static readonly Rect NoticeBox = new Rect(0, 166, 420, 64);
        /// <summary><c>g = sqcx(392)</c> xuống dòng (<c>sqcx.b</c>), regular 16 màu 26324f, rộng 392 cao 56, khối giữa theo chiều cao.</summary>
        public static readonly Rect Notice = new Rect(14, 170, 392, 56);

        /// <summary>Hàng nút cao 40 padTop 10 (y 240): nút 130 × 40, nút đầu padRight 10; hai nút x 75 / 215, chỉ Đóng thì x 145.</summary>
        public const float ButtonY = 240, ButtonW = 130, ButtonH = 40, ButtonGap = 10, ButtonFont = 16;
    }
}
