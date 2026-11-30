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

        /// <summary>
        /// sqno.a(o) = this.b(o.a, o.b, o.c, o.d) (0x16a0528 → 0x16a0eac): rộng hay cao của một hộp &lt; 1 thì không giao (cmp …, 1;
        /// b.lt ở 0x16a134c…0x16a137c); không thì giao khi x + w &gt; a, y + h &gt; b, a + c &gt; x, b + d &gt; y (b.le ở 0x16a173c…0x16a1804):
        /// mép chạm nhau không tính. [Đo code]
        /// </summary>
        public static bool Overlaps((float left, float top, float width, float height) a, (float left, float top, float width, float height) b) =>
            a.width >= 1 && a.height >= 1 && b.width >= 1 && b.height >= 1 &&
            a.left < b.left + b.width && b.left < a.left + a.width && a.top < b.top + b.height && b.top < a.top + a.height;

        /// <summary>
        /// Hitbox quái sqkf.j. Frida 30/11 (selwatch2.out, Heo Mọi hộp A, B, C, D = (A, 419, 82, 61)): j = (A + 3, 450, 64, 30) khi đi
        /// sang phải, (A + 15, 450, 64, 30) khi đi sang trái: rộng C − 18, cao 30, đáy trùng đáy hộp (B + D). [Đo Frida]
        /// </summary>
        public static (float left, float top, float width, float height) MobBox(MobWalker w) =>
            (w.A + (w.FacingRight ? MobHitRight : MobHitLeft), w.B + w.D - MobHitHeight, w.HitboxWidth, MobHitHeight);

        /// <summary>Lề trái của hitbox quái trong hộp khi đi phải / trái, và cao hitbox (Frida 30/11, xem <see cref="MobBox"/>).</summary>
        public const float MobHitRight = 3, MobHitLeft = 15, MobHitHeight = 30;

        /// <summary>
        /// Quái bị thách đấu: trong mỗi tick của trạng thái 4, sqir.e_() duyệt mảng quái (sqjl.g), đánh dấu con có kf.y() và hitbox
        /// kf.j giao hộp đánh sqlp.n (sqno.a(sqno) ở 0xf30620) vào một mảng boolean, rồi com.mh.sqpm.a(boolean[], int, boolean)
        /// (0x177b9e8, gọi ở 0xf31a38) chọn một chỉ số; ≥ 0 thì sqir.a(sqkf, boolean) (0xf5b6d0: âm thanh "atk_hit" rồi gửi gói).
        /// Frida 30/11 (captures/atk1-2026-11-30/gate1.out): sqpm.a được gọi mỗi tick (~40 ms) suốt 9 tick của một lần chém, trả −1
        /// khi không có quái. Unity lấy con đầu tiên trong mảng. [Đo code + Frida; sqpm.a chọn con nào khi nhiều con cùng chạm: Còn mở]
        /// </summary>
        public static int Target((float left, float top, float width, float height) box, IReadOnlyList<MobWalker> mobs)
        {
            for (int i = 0; i < mobs.Count; i++)
                if (Overlaps(box, MobBox(mobs[i]))) return i;
            return -1;
        }

        /// <summary>Hộp đánh trước mặt (<see cref="Box"/>) rồi chọn quái như trên.</summary>
        public static int Target(float x, float y, bool facingRight, IReadOnlyList<MobWalker> mobs) => Target(Box(x, y, facingRight), mobs);

        /// <summary>
        /// Tự chọn quái khi đến gần (com.mh.sqlp.o() ở 0x127dea0, gán sqlp.I ở 0x1288414 / 0x128d32c): duyệt mảng quái, lấy con có
        /// kf.y() đúng, khoảng cách max(|A − x|, |B − y|) nhỏ nhất (Math.abs ở 0x12874f8, 0x1287808, Math.max ở 0x1287974; A, B =
        /// d_(), l() của sqfk), trong khung x ± 80, y ± 30 (0x12821d4/0x12821d8: m.a ∓ 0x50; 0x1282094/0x12821e8: m.b ± 0x1e).
        /// Frida 30/11 (selwatch2.out, đứng yên ở m = (2690, 432), con Heo Mọi đi qua lại 6 đơn vị mỗi tick, B = 419): luôn được chọn
        /// ở A − m.a = 54 (chưa ở 60), luôn bị bỏ ở A − m.a = 102 (còn giữ ở 96), lặp 4 lần như nhau. Mép phải của khung chọn đo
        /// được (60) nhỏ hơn m.a + 80 đọc trong code: điểm gốc x thật của phép so còn mở, nên Unity dùng số đo cho mép phải và lấy
        /// đối xứng cho mép trái. [Đo code: cách chọn, ±30 dọc; Đo Frida: mép phải 60, bỏ chọn sau 96; Còn mở: gốc x, mép trái,
        /// hàm bỏ chọn]
        /// </summary>
        public static int AutoSelect(float hitLeft, float hitTop, IReadOnlyList<MobWalker> mobs, int current)
        {
            if (current >= 0 && current < mobs.Count)
            {
                MobWalker c = mobs[current];
                if (Math.Abs(c.A - hitLeft) <= DeselectAfter && Math.Abs(c.B - hitTop) <= SelectRangeY) return current;
            }
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < mobs.Count; i++)
            {
                MobWalker m = mobs[i];
                float dx = Math.Abs(m.A - hitLeft), dy = Math.Abs(m.B - hitTop);
                if (dx >= SelectRangeX || dy > SelectRangeY) continue;
                float d = Math.Max(dx, dy);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Mép ngang của khung tự chọn: A − m.a &lt; 60 (Frida 30/11: 54 chọn, 60 không). [Đo Frida]</summary>
        public const float SelectRangeX = 60;
        /// <summary>Khung dọc của tự chọn: |B − m.b| ≤ 30 (sqlp.o: m.b ± 0x1e). [Đo code]</summary>
        public const float SelectRangeY = 30;
        /// <summary>Bỏ chọn khi A − m.a vượt 96 (Frida 30/11: 96 còn giữ, 102 bị bỏ; nhảy 6 đơn vị nên mép thật trong (96; 102]). [Đo Frida]</summary>
        public const float DeselectAfter = 96;

        /// <summary>Khung xét của nút đổi mục tiêu thu vào 10 mỗi phía (sqlp.i: L = |sqt.a| + 10, R = L + sqfr.e − 20, T = |sqt.b| + 10,
        /// B = T + sqfr.f − 20; 0x126e2b8, 0x126e5f8, 0x126e71c, 0x126e734). [Đo code]</summary>
        public const float SwitchInset = 10;

        /// <summary>
        /// Đổi mục tiêu (nút btn-analog-10: com.g.t.sqan.touchDown 0x3699c58 gọi com.mh.sqjl.d().i() = sqlp.i() ở 0x126dcb8). Mỗi lần
        /// bấm, sqlp.i() xoá danh sách sqlp.y rồi thêm theo thứ tự: người chơi khác (sqjl.d, toạ độ A, B), NPC (sqjl.f, chỉ chỗ có
        /// sqjn.a == 2, toạ độ sqjn.d, e), quái (sqjl.g, kf.y() đúng, toạ độ d_() = A, l() = B), đồ rơi (sqjl.i); thứ gì có toạ độ
        /// nằm trong khung camera thu vào <see cref="SwitchInset"/> (so ≤ hai đầu) thì vào danh sách. Con đang chọn (sqlp.G/H/I/J,
        /// so bằng equals) quyết định chỉ số; lấy món kế tiếp, quá cuối thì về 0 (cmp ở 0x1276830), rồi sqlp.a(Object) (0x1276f90)
        /// chọn nó; danh sách rỗng thì bỏ chọn hết (sqlp.p/q/r). [Đo code: sqlp.i() qua scripts/jni/trace.sh]
        /// </summary>
        /// <param name="candidates">Toạ độ ứng viên đã xếp đúng thứ tự trên (Unity: NPC rồi quái).</param>
        /// <param name="selected">Chỉ số ứng viên đang chọn, −1 khi chưa chọn.</param>
        public static int NextTarget(IReadOnlyList<(float x, float y)> candidates, int selected, float cameraX, float cameraY, float viewWidth, float viewHeight)
        {
            float left = Math.Abs(cameraX) + SwitchInset, top = Math.Abs(cameraY) + SwitchInset;
            float right = left + viewWidth - 2 * SwitchInset, bottom = top + viewHeight - 2 * SwitchInset;
            var inView = new List<int>();
            for (int i = 0; i < candidates.Count; i++)
            {
                (float x, float y) = candidates[i];
                if (x < left || x > right || y < top || y > bottom) continue;
                inView.Add(i);
            }
            if (inView.Count == 0) return -1;
            int next = inView.IndexOf(selected) + 1;
            return inView[next >= inView.Count ? 0 : next];
        }

        /// <summary>
        /// sqjn.d, e của NPC: Frida 30/11 (combo1.out, M1 khu 0) đọc Hương Lão Trần Bá (480, 840), Bà Tư Hạnh (1026, 888), Ngọc Nga
        /// (1349, 792), Lái Buôn (840, 600), Vệ Binh Lê Dũng (1727, 984), Thành Chủ Nguyễn Khang (2184, 600), Pháp sư (1044, 744); tức
        /// góc trên-trái hộp 64 × 48 của s2c/11 (chỗ chân MapPlace trừ (32, 48)) nhân 1,5, làm tròn lên. Khớp cả 7 NPC. [Đo Frida]
        /// </summary>
        public static (float x, float y) NpcSwitchPoint(MapPlace p) =>
            ((float)Math.Ceiling((p.x - 32) * 1.5), (float)Math.Ceiling((p.y - 48) * 1.5));
    }
}
