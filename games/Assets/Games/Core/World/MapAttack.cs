using System;
using System.Collections.Generic;

namespace Games.Core.World
{
    /// <summary>
    /// Nút tấn công (chém) trên bản đồ như game 1.1.2 (docs/app/events/06-map-mobs.md#tấn-công, docs/app/character-sprites.md#chém).
    /// <para>
    /// Đường đi trong code: nút btn-analog-4 (com.g.t.sqam, touchDown 0x36992e8 / touchUp 0x36995cc) gọi tĩnh com.mh.sqla.c(−5) /
    /// sqla.d(−5), tức bấm/nhả phím FIRE −5 kiểu J2ME (nút nhảy com.g.t.sqao gọi sqla.c(−1) = phím lên). sqla.c(k) chuyển sang
    /// sqla.b().e(k) (0x10c7afc → 0x10c985c), rồi bộ xử lý phím của nhân vật com.mh.sqcf.a(int, sqlp) (0x938f14) switch theo mã phím
    /// trừ 95 (bảng 0x5c7e42): 95/153 FIRE, 96/154 phải, 97/152 trái, 98/156 xuống, 99/150 lên. [Đo code]
    /// </para>
    /// <para>
    /// Thách đấu quái là com.mh.sqir.a(sqkf, boolean) (0xf5b6d0) → sqir.a(sqkf, boolean, int, boolean) (0xf54f0c), hàm này lấy mã
    /// quái (sqkh.a) rồi gửi com.mh.sqnh.a(String, boolean) (0x162b2b0, dựng gói số 15 = c2s/15), boss thì sqnh.b(String, boolean)
    /// (c2s/1178). Chỉ vòng cập nhật bản đồ sqir.e_() (0xf19ea8) gọi sqir.a(sqkf, boolean) (0xf3374c), sau khi so hộp sqlp.n của
    /// mình với hitbox sqkf.j của từng quái (sqno.a(sqno) ở 0xf30614). [Đo code]
    /// </para>
    /// </summary>
    public static class MapAttack
    {
        /// <summary>Trạng thái chém: sqlp.j = 4. sqlp.f(4) (case 4 ở 0x124c440), sqlp.a_() case 4 (0x123d4d4): hoạt ảnh xong
        /// (sqci.c_()) thì sqlp.f(0). Máy trạng thái sqcf.a không có nhánh cho 4 (bảng 0x5c7e30 trỏ về default 0x8f6238): đứng yên,
        /// không đi, không rơi. Frida 30/11 (captures/atk1-2026-11-30/sample2.out): bấm chém thì j 0 → 4 → 0, m (hitbox) không
        /// đổi. [Đo code + Frida]</summary>
        public const int State = 4;

        /// <summary>Động tác 2 của tấm .meta (4 bước): trạng thái 4 vẽ hình sqlp.f (sqbr.c, động tác 2). Frida: sqlp.d == sqlp.f suốt
        /// lúc j = 4; video: giơ kiếm, vung, theo đà, về đứng khớp bước 0, 1, 2 của động tác 2. [Đo]</summary>
        public const int Motion = 2;

        /// <summary>Bảng tick của sqlp.f = sqci.b[0] = {0, 0, 1, 1, 2, 2, 3, 3, 3}: 4 bước giữ 2-2-2-3 tick, không lặp. Frida:
        /// sqfa.o chạy 0 → 8 (9 tick, ~0,30–0,36 s) rồi về đứng. [Đo]</summary>
        public static readonly int[] Table = { 0, 0, 1, 1, 2, 2, 3, 3, 3 };

        public static int Ticks => Table.Length;

        /// <summary>Bước của động tác chém sau <paramref name="tick"/> tick (giữ bước cuối).</summary>
        public static int StepAt(int tick) => Table[Math.Max(0, Math.Min(tick, Table.Length - 1))];

        /// <summary>
        /// Hộp đánh sqlp.n: rộng d(26) = 39, cao 48 (hàm dựng Java của sqlp: sqno(A, B, sqjp.a(26), sqjp.b())), đặt lúc bấm chém
        /// (sqlp.f(4) đọc n ở 0x1253dc4…0x125681c) ngay trước mặt: quay phải n.a = m.a + m.c, quay trái n.a = m.a − 39, n.b = m.b.
        /// Frida 30/11: m = (462, 528, 25, 48) quay phải → n = (487, 528, 39, 48); m = (298, 349) quay trái → n = (259, 349); n giữ
        /// nguyên khi đi lại, chỉ đổi khi chém. [Đo]
        /// </summary>
        public const float BoxWidth = 39, BoxHeight = 48;

        /// <summary>Hộp sqlp.n (trái, trên, rộng, cao) cho nhân vật có giữa hitbox ở <paramref name="x"/>, chân ở <paramref name="y"/>.</summary>
        public static (float left, float top, float width, float height) Box(float x, float y, bool facingRight)
        {
            float ma = x - PlatformBody.Width / 2;
            return (facingRight ? ma + PlatformBody.Width : ma - BoxWidth, y - BoxHeight, BoxWidth, BoxHeight);
        }

        /// <summary>Hitbox thân sqlp.m 25 × 48 (dùng khi chạm quái để chọn nó).</summary>
        public static (float left, float top, float width, float height) Body(float x, float y) =>
            (x - PlatformBody.Width / 2, y - PlatformBody.Height, PlatformBody.Width, PlatformBody.Height);

        /// <summary>sqno.a(sqno): hai hộp (trái, trên, rộng, cao) giao nhau (mép chạm không tính). [Suy luận theo tên hàm]</summary>
        public static bool Overlaps((float left, float top, float width, float height) a, (float left, float top, float width, float height) b) =>
            a.left < b.left + b.width && b.left < a.left + a.width && a.top < b.top + b.height && b.top < a.top + a.height;

        /// <summary>Hitbox quái sqkf.j = kf.b(A, B, C − d(12), D... ) như <see cref="MobWalker"/>: rộng C − 18, cao D.</summary>
        public static (float left, float top, float width, float height) MobBox(MobWalker w) => (w.A, w.B, w.HitboxWidth, w.D);

        /// <summary>
        /// Quái bị thách đấu khi bấm chém: quái đang chọn nếu hộp đánh <paramref name="box"/> chạm nó, không thì quái đầu tiên trong
        /// mảng có hitbox chạm hộp đánh (vòng sqir.e_ duyệt quái theo thứ tự mảng, so n với kf.j ở 0xf30614). Không có thì −1 (chỉ
        /// chém, như video 30/11 không có quái gần). [Đo code: phép so; ưu tiên con đang chọn: Suy luận]
        /// </summary>
        public static int Target((float left, float top, float width, float height) box, IReadOnlyList<MobWalker> mobs, int selected)
        {
            if (selected >= 0 && selected < mobs.Count && Overlaps(box, MobBox(mobs[selected]))) return selected;
            for (int i = 0; i < mobs.Count; i++)
                if (Overlaps(box, MobBox(mobs[i]))) return i;
            return -1;
        }

        /// <summary>Bấm chém: hộp đánh trước mặt (<see cref="Box"/>) rồi chọn quái như trên.</summary>
        public static int Target(float x, float y, bool facingRight, IReadOnlyList<MobWalker> mobs, int selected) =>
            Target(Box(x, y, facingRight), mobs, selected);

        /// <summary>
        /// Đổi mục tiêu (nút btn-analog-10, com.g.t.sqan.touchDown 0x3699c58 gọi com.mh.sqjl.d().i() = sqlp.i() ở 0x126dcb8). sqlp.i()
        /// dựng lại danh sách sqlp.y khi nhân vật đã dời quá 10 (abs ở 0x126e278, 0x126e498), bằng cách duyệt mảng quái theo thứ tự
        /// (Array.get ở 0x126ed70) và giữ con có (A, B) nằm trong một khung (a − 10 … a + e + 10, b − 20 … b + f − 20; bốn phép so
        /// b.gt ở 0x126f184…0x126f6ec), rồi lấy con đứng sau con đang chọn (equals ở 0x126fcdc), hết thì quay về đầu. Khung (a, b,
        /// e, f) coi là khung camera. [Đo code: thứ tự mảng, nới 10/20, quay vòng; khung là camera: Suy luận]
        /// </summary>
        public static int NextTarget(IReadOnlyList<MobWalker> mobs, int selected, float viewLeft, float viewTop, float viewWidth, float viewHeight)
        {
            var inView = new List<int>();
            for (int i = 0; i < mobs.Count; i++)
            {
                MobWalker m = mobs[i];
                if (m.A < viewLeft - 10 || m.A > viewLeft + viewWidth + 10) continue;
                if (m.B < viewTop - 20 || m.B > viewTop + viewHeight - 20) continue;
                inView.Add(i);
            }
            if (inView.Count == 0) return -1;
            int at = inView.IndexOf(selected);
            return inView[(at + 1) % inView.Count];
        }
    }
}
