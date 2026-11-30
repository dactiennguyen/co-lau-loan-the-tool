namespace Games.Core.Art
{
    /// <summary>
    /// Nhịp động tác của nhân vật ghép như game (lớp <c>com.mh.sqci</c>, cha <c>sqfa</c>; đọc bằng Frida trên game 1.1.2 ngày 29/11,
    /// docs/app/character-sprites.md#nhịp-động-tác). Game đếm tick <c>sqfa.o</c> từ 0 tới hết bảng rồi quay lại, mỗi tick 40 ms;
    /// bước đang vẽ là <c>bảng[tick]</c>. Mỗi bước là chỉ số bước của động tác trong <c>.meta</c> của từng lớp (khung và toạ độ riêng).
    /// </summary>
    public static class CharacterMotion
    {
        /// <summary>Thời gian một tick (giây): bảng đứng 18 tick quay vòng trong 0,72 s (quay video: 0,40 s + 0,32 s).</summary>
        public const float Tick = 0.04f;

        /// <summary>
        /// Động tác 0, đứng thở: bảng tĩnh <c>sqci.a[0]</c>, đúng bảng <c>sqfa.m</c> của nhân vật trên màn tạo nhân vật.
        /// Bước 0 giữ 10 tick, bước 1 giữ 8 tick.
        /// </summary>
        public static readonly int[] Stand = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1 };

        /// <summary>
        /// Các bảng tĩnh còn lại của <c>sqci</c> (hàng đầu), chưa biết động tác nào dùng: <c>c</c> 6 bước × 3 tick (khớp số bước
        /// của động tác 1, chạy), <c>b</c> 4 bước 2-2-2-3 tick (động tác 2 hoặc 5 có 4 bước). Thang dùng bảng riêng của sqcq
        /// (<see cref="LadderClimb"/>), không dùng <c>b</c>.
        /// </summary>
        public static readonly int[] TableC = { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5 };
        public static readonly int[] TableB = { 0, 0, 1, 1, 2, 2, 3, 3, 3 };

        /// <summary>
        /// Tư thế nhảy và rơi (docs/app/character-sprites.md#nhảy-và-rơi). Bước vẽ là <c>sqfa.m[l][o]</c> (<c>sqci.b</c> 0x957e04:
        /// hàng <c>l</c>, tick <c>o</c>); hết hàng thì sang hàng sau. Frida 30/11 (captures/frida/hero3.out), đọc khi bấm nhảy:
        /// <list type="bullet">
        /// <item>Lên: sqlp.j = 5, sqci G3, <c>m</c> = {{0, 0, 0}, {1}}: o = 0, 1, 2 ở hàng 0 rồi l = 1 giữ bước 1.</item>
        /// <item>Rơi: sqlp.j = 6, sqci G4, <c>m</c> = {{0, 0}, {1, 1}, {2, 2}}: 2 tick bước 0 rồi hàng 1 (bước 1); chạm đất hàng 2
        /// (bước 2; dump trước đó còn l = 2).</item>
        /// </list>
        /// Mỗi lần vào trạng thái bắt đầu lại từ l = 0, o = 0. [Đo Frida]
        /// </summary>
        public const int JumpMotion = 3, FallMotion = 4;
        public static readonly int[] JumpUp = { 0, 0, 0, 1 }, FallDown = { 0, 0, 1 }, Landing = { 2 };

        /// <summary>
        /// Leo thang: hình thang là sqlp.g (com.mh.sqcq), dựng bằng sqbr.i (0x866dfc) với động tác 5 (tham số 5 của
        /// sqbr.a(sqcc, int, sqbr×4) ở 0x8670dc), 4 bước. Bảng tick sqcq.g (clinit 0x9a96bc): g[0] = {0, 0, 0}
        /// lúc rời thang (trạng thái 3, sqlp.f(3) đặt chế độ 0), g[1] = {1, 2, 3, 1, 2, 3} lúc bám (8) và leo (2).
        /// Sửa 30/11: bám thang (8) và leo (2) cùng gọi sqci.b_(1) nên dùng g[1]: bám kéo dài 6 tick, bước 1, 2, 3, 1, 2, 3;
        /// chỉ rời thang (3, b_(0)) dùng g[0]. Trên thang chỉ tăng bước khi sqlp.o (đang bấm lên/xuống), cả lúc leo xuống
        /// (sqlp.a_ chỉ có sqfa.a_(), o + 1); đổi chiều thì sqcq.j() (o + 1) hoặc sqcq.k() (o − 1) một lần. Bước đang hiện lấy
        /// từ PlatformBody.LadderStep. [Đo code]
        /// </summary>
        public const int LadderMotion = 5;
        public static readonly int[] LadderHold = { 0, 0, 0 }, LadderClimb = { 1, 2, 3, 1, 2, 3 };

        static readonly int[][] single = { new[] { 0 }, new[] { 1 }, new[] { 2 }, new[] { 3 }, new[] { 4 }, new[] { 5 } };

        /// <summary>Bảng một bước (dùng lại cùng mảng cho mỗi bước), để giữ một bước cố định khi bước do trạng thái chọn.</summary>
        public static int[] Single(int step) => single[System.Math.Max(0, System.Math.Min(step, single.Length - 1))];

        /// <summary>Bước của bảng <paramref name="table"/> sau <paramref name="seconds"/> giây; <paramref name="loop"/> false thì giữ bước cuối.</summary>
        public static int Step(int[] table, double seconds, bool loop = true)
        {
            long tick = (long)System.Math.Floor(seconds / Tick);
            if (!loop) return table[(int)System.Math.Min(tick, table.Length - 1)];
            return table[(int)(tick % table.Length)];
        }
    }
}
