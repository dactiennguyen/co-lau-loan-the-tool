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
        /// Tư thế nhảy và rơi (đo bằng video so với tấm của chính nhân vật, game 1.1.2): lên dùng động tác 3 (bước 1 khoảng 2 tick
        /// lúc bật, rồi bước 0), xuống dùng động tác 4 (bước 0 khoảng 2 tick ở đỉnh, rồi bước 1), chạm đất động tác 4 bước 2.
        /// Không lặp: giữ bước cuối.
        /// </summary>
        public const int JumpMotion = 3, FallMotion = 4;
        public static readonly int[] JumpUp = { 1, 1, 0 }, FallDown = { 0, 0, 1 }, Landing = { 2 };

        /// <summary>
        /// Leo thang: hình thang là sqlp.g (com.mh.sqcq), dựng bằng sqbr.i (0x866dfc) với động tác 5 (tham số 5 của
        /// sqbr.a(sqcc, int, sqbr×4) ở 0x8670dc), 4 bước. Bảng tick sqcq.g (clinit 0x9a96bc): g[0] = {0, 0, 0} lúc bám thang
        /// (trạng thái 8) và rời thang (trạng thái 3, sqlp.f(3) đặt chế độ 0), g[1] = {1, 2, 3, 1, 2, 3} lúc leo (trạng thái 2).
        /// Trên thang chỉ chạy bảng khi sqlp.o (đang bấm lên/xuống); đổi chiều thì sqcq.j()/k() dời một bước (o ± 1). [Đo code;
        /// leo xuống chạy bảng xuôi: Suy luận]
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
