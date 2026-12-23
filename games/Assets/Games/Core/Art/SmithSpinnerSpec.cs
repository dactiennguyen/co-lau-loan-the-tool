namespace Games.Core.Art
{
    // docs/app/hud-windows.md#hình-búa-đập-đe-sqz
    /// <summary>
    /// Hình chờ <c>com.g.t.sqz</c> của hộp <c>com.g.e.sqav</c> (Sửa chữa, Rèn, Chế tạo): một <c>com.mh.sqbj</c> = búa đập đe
    /// tấm 9205 + tia lửa tấm 9208 (<c>sqbj()</c> Java: <c>sqdw.a(9205)</c>, <c>sqdw.a(9208)</c>). Giả lập 07/12
    /// (<c>sqz.a</c> 0x366ba90, <c>act</c> 0x366d9f4, <c>draw</c> 0x366faf0, <c>sqbj.b</c> 0x7f7b4c, <c>b_</c> 0x7fb2d8,
    /// <c>a(Batch,F,F)</c> 0x7f6358).
    /// </summary>
    public static class SmithSpinnerSpec
    {
        /// <summary>Búa: tấm 9205 động tác 1 (<c>sqbj.b()</c> gọi <c>b_(1)</c>); đốm lửa: tấm 9208 động tác 0 (<c>sqbj.f()</c>).</summary>
        public const int HammerSheet = 9205, HammerAction = 1, SparkSheet = 9208, SparkAction = 0;
        /// <summary>Hai tấm không nằm trong <c>sqdw.d</c> nên <c>sqdw.a(tấm, 2)</c> = 2.</summary>
        public const int Divisor = 2;
        /// <summary><c>sqz.act</c>: <c>sqdf.a(delta, 0.04)</c> đủ 0,04 s thì <c>sqbj.a_()</c> một lần.</summary>
        public const float Period = 0.04f;
        /// <summary><c>sqbj.b()</c>: <c>h(2)</c>, mỗi bước của bảng nhịp đứng 2 lần <c>a_()</c>; bảng nhịp động tác 1 dài 8.</summary>
        public const int TicksPerStep = 2, HammerLength = 8;
        /// <summary>
        /// Đốm lửa trong vòng 16 nhịp của búa: tạo ở nhịp 7 (bước 3, lần chạm đe đầu), chỉ vẽ từ nhịp 10 tới 15 (bảng nhịp
        /// <c>[0, 3, 1, 2]</c> vị trí 0, 1, 2, mỗi vị trí 2 nhịp); nhịp 16 <c>c_()</c> xong thì bỏ, vị trí 3 không vẽ.
        /// </summary>
        public const int SparkFirstTick = 10, SparkLength = 3;
        /// <summary><c>sqbj.b(H, h)</c> 0x7f9950: <c>(H − h) / 2 + 5</c>.</summary>
        public const int SparkDown = 5;
    }
}
