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
        /// hàng <c>l</c>, tick <c>o</c>); hết hàng thì sang hàng sau (<c>sqfa.a_()</c> 0xc31af4 ghi lại <c>l</c>).
        /// <list type="bullet">
        /// <item>Lên, động tác 3 (sqci G3): hàng 0 = {0, 0, 0} (Frida đọc <c>sqfa.m[0]</c>, layers.out), rồi hàng 1 giữ bước 1 (sau
        /// một lần nhảy dump còn <c>l</c> = 1). Vậy 3 tick đầu thu chân, rồi duỗi chân cầm kiếm tới hết lúc lên.</item>
        /// <item>Rơi, động tác 4 (G4): hàng 0 = {0, 0}, hàng 1 giữ bước 1; chạm đất hàng 2 = bước 2 (dump còn <c>l</c> = 2).</item>
        /// </list>
        /// Video mv.mp4 khớp: hai lần nhảy (3,1 s và 4,7 s) đều thu chân 3–4 khung hình 30/s ngay khi rời đất rồi duỗi chân (thấy
        /// giày) suốt lúc lên; ở đỉnh 2–3 khung bước 0 của động tác 4 rồi bước 1. Mỗi lần vào trạng thái chạy lại từ đầu hàng 0.
        /// [Hàng 0 Đo bằng Frida; nội dung hàng 1, 2 Suy luận từ l và video]
        /// </summary>
        public const int JumpMotion = 3, FallMotion = 4;
        public static readonly int[] JumpUp = { 0, 0, 0, 1 }, FallDown = { 0, 0, 1 }, Landing = { 2 };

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
