using System;
using System.Collections.Generic;

namespace Games.Core.World
{
    /// <summary>
    /// Lớp vẽ vật trên bản đồ (NPC, biển, cổng, quái) nằm thấp hơn lớp ô <see cref="Drop"/> đơn vị: Frida 30/11 (M1 khu 0,
    /// .claude/skills/mock-ui/scripts/frida/camread.js + drawhook.js): camera <c>sqt.d</c> = (2156, −10, 1068, 500), lớp ô khớp ảnh
    /// chụp cùng lúc ở đúng camera đó (lệch 0), còn <c>sqkf.a_(g, x, y)</c> nhận y = 17 = 10 + 7 ở mọi lần vẽ, và
    /// <c>sqdx.a</c> nhận y = B + 3 + 17 (Heo Mọi B 131 → 151, Kẻ Gây Rối 302 → 322, Heo Mọi 419 → 439); dò ảnh Heo Mọi trên ảnh chụp ra
    /// đỉnh hình 428,9 và 141,4 (B + 3 + 6,9 / 7,4). Chỗ cộng 7 trong code chưa tìm thấy (docs/app/map-entities.md#còn-mở). [Đo Frida]
    /// </summary>
    public static class MapEntityDraw
    {
        public const int Drop = 7;
    }

    /// <summary>
    /// Chỗ vẽ NPC trên bản đồ, như <c>com.mh.sqkv</c> (lớp NPC, cha <c>sqii</c>) của game 1.1.2 (docs/app/map-entities.md#npc).
    /// Đơn vị: client (ô 48, x sang phải, y xuống dưới). Đầu vào là chỗ chân của <see cref="MapPlace"/> (đơn vị server), tức toạ độ
    /// của bản ghi s2c/11 cộng (16, 32). Hộp trả về là (A, B) của game, chưa cộng <see cref="MapEntityDraw.Drop"/>.
    /// </summary>
    public static class NpcPlacement
    {
        /// <summary>Cỡ ô của bản ghi chỗ (<c>sqjn.f</c>, <c>g</c>): d(32) = 48 đơn vị client (Frida: f = g = 48 ở cả 7 NPC M1).</summary>
        public const int Box = 48;
        /// <summary>Tên vàng (Color.GOLD) cách đỉnh hộp 20: <c>sqey.p.a(g, tên, A + C/2, B − 20, 1)</c> (0x10ab2c8). [Đo code]</summary>
        public const int NameGap = 20;
        /// <summary>Ảnh chọn NPC (<c>i-npc-action-normal</c>) đáy ở B − 15, hay B − (cao ảnh quest + 10) khi có dấu hỏi (<c>sqkv.h</c> 0x10adb90). [Đo code]</summary>
        public const int BubbleGap = 15, QuestBubbleGap = 10;
        /// <summary>Dấu hỏi nhiệm vụ <c>sqh.r</c> ("quest" 25 × 25) đáy ở B − 10, giữa hộp (0x10aab0c). [Đo code]</summary>
        public const int QuestGap = 10;
        /// <summary><c>B = sqjn.e + 16 + sqjn.g − D</c> (<c>sqkv.a(sqjn)</c> 0x10a63d4…0x10a6704). [Đo code + Frida]</summary>
        public const int BottomLift = 16;
        /// <summary>
        /// Số chia hộp của tấm (<c>sqdx.c</c>): Frida đọc 2 ở mọi NPC, quái, cổng; C, D của <c>sqfa</c> = rộng, cao hộp động tác ÷ 2
        /// (Hương Lão 94 × 138 → 47 × 69, Thành Chủ 156 × 198 → 78 × 99, Bà Tư Hạnh 84 × 132 → 42 × 66…). [Đo Frida]
        /// </summary>
        public const int SheetDivisor = 2;

        /// <summary><c>sqjp.a</c>: đơn vị server → client, floor(3n/2) (tốc độ quái d(2…4) = 3, 4, 6 đọc bằng Frida).</summary>
        public static int Client(int server) => (int)Math.Floor(server * 3 / 2.0);

        /// <summary>
        /// Đổi toạ độ bản ghi s2c/11 sang client như <c>sqjn</c> lúc chạy: làm tròn lên ceil(3n/2). Frida 30/11 so với s2c/11 đã bắt:
        /// Vệ Binh x 1167 → <c>jn.d</c> 1727, Ngọc Nga x 915 → 1349 (floor sẽ ra 1726, 1348); 10/11 bản ghi M1 khớp
        /// <c>d = ceil(3x/2) − d(w)/2</c>, <c>e = ceil(3y/2) − d(h)/2</c>. Bộ đọc s2c/11 trong code chưa tìm thấy. [Đo Frida + gói]
        /// </summary>
        public static int RecordClient(int server) => (int)Math.Ceiling(server * 3 / 2.0);

        /// <summary><c>sqjn.d</c> của chỗ có chân ở <paramref name="feetX"/> (bản ghi 32 × 32).</summary>
        public static int RecordLeft(int feetX) => RecordClient(feetX - MapData.ServerTile / 2) - Box / 2;
        /// <summary><c>sqjn.e</c> của chỗ có chân ở <paramref name="feetY"/>.</summary>
        public static int RecordTop(int feetY) => RecordClient(feetY - MapData.ServerTile) - Box / 2;

        /// <summary>
        /// Góc trên-trái hộp động tác (A, B) cho hộp tấm <paramref name="boxWidth"/> × <paramref name="boxHeight"/> điểm ảnh:
        /// <c>C = rộng / 2</c>, <c>D = cao / 2</c>, <c>A = jn.d + (jn.f − C)/2</c> (0x10a608c), <c>B = jn.e + 16 + jn.g − D</c>.
        /// Hương Lão Trần Bá (bản ghi (336, 576)): Frida đọc A = 480, B = 835, C = 47, D = 69. [Đo code + Frida]
        /// </summary>
        public static (int left, int top) Sprite(int feetX, int feetY, int boxWidth, int boxHeight)
        {
            int c = boxWidth / SheetDivisor, d = boxHeight / SheetDivisor;
            return (RecordLeft(feetX) + (Box - c) / 2, RecordTop(feetY) + BottomLift + Box - d);
        }

        /// <summary>Giữa tên và ảnh chọn: <c>A + C/2</c> (<c>sqkv.g()</c>). [Đo code]</summary>
        public static int CenterX(int left, int boxWidth) => left + boxWidth / SheetDivisor / 2;

        public static int NameTop(int top) => top - NameGap;

        public static int BubbleBottom(int top, bool quest, int questHeight) => top - (quest ? questHeight + QuestBubbleGap : BubbleGap);
    }

    /// <summary>
    /// Cổng trên bản đồ: <c>new sqii(new sqij(), sqjn)</c>. <c>com.mh.sqij</c> là vòng xoáy <c>sqdw.a(9206)</c> (tấm 9206, 4 bước,
    /// mỗi bước 2 nhịp; không có tấm thì <c>magic_gate.png</c> 4 khung). Hộp giữa ô: <c>A = jn.d + (jn.f − W)/2</c>,
    /// <c>B = jn.e + (jn.g − H)/2</c> (constructor jadx) với W × H = C × D của <c>sqij</c> (Frida: 41 × 41, hộp 82 × 82 ÷ 2); tên vàng
    /// ở <c>A + sqij.C/2</c>, đỉnh <c>B − sqii.c</c> (= 64) (<c>sqii.a_</c> 0xe7a9e8, 0xe7d51c…0xe7d840). [Đo code + Frida; chưa có
    /// ảnh chụp cổng loại 1]
    /// </summary>
    public static class PortalPlacement
    {
        public const int Sheet = 9206;
        public const int NameGap = 64;

        public static (int left, int top) Box(int feetX, int feetY, int boxWidth, int boxHeight)
        {
            int w = boxWidth / NpcPlacement.SheetDivisor, h = boxHeight / NpcPlacement.SheetDivisor;
            return (NpcPlacement.RecordLeft(feetX) + (NpcPlacement.Box - w) / 2, NpcPlacement.RecordTop(feetY) + (NpcPlacement.Box - h) / 2);
        }

        /// <summary>Giữa tên: <c>A + sqij.C/2</c>. [Đo code]</summary>
        public static int NameX(int left, int boxWidth) => left + boxWidth / NpcPlacement.SheetDivisor / 2;

        /// <summary>
        /// Đỉnh dòng tên trên biển, tính từ đỉnh biển: <c>sqfu.a_</c> (0xce4360) vẽ <c>sqey.p</c> (trắng) ở
        /// <c>(A + C/2, sqfu.c(B, D))</c>, căn giữa; <c>sqfu.c(a, b)</c> (0xce70a0) = <c>a + Math.round(b·11·(1/32)) − 11</c> (hằng 11.0 và
        /// 0x3d000000 = 1/32, <c>Math.round(F)I</c>). D = 48 → 6. [Đo code]
        /// </summary>
        public static int SignTextTop(int signHeight) => (int)Math.Floor(signHeight * 11 * (1 / 32f) + 0.5f) - 11;

        /// <summary>
        /// Biển cổng <c>new sqfu(ảnh, sqjn, rộng bản đồ)</c> (jadx): <c>jn.d / 48</c> nhỏ hơn nửa số cột thì sát mép trái (A = 0, mũi
        /// tên chỉ trái), không thì sát mép phải (A = rộng bản đồ − C); <c>B = (sqjn.g − D)/2 + sqjn.e</c>. Frida M1: Cổ Phong (0, 480),
        /// Lạc Cốc (7392, 480), Vân Sơn (7392, 960), C × D = 96 × 48. [Đo code + Frida]
        /// </summary>
        public static (int left, int top, bool pointsLeft) Sign(int feetX, int feetY, int width, int height, int cols)
        {
            bool left = cols <= 0 || NpcPlacement.RecordLeft(feetX) / (int)MapData.ClientTile < cols / 2;
            int x = left ? 0 : cols * (int)MapData.ClientTile - width;
            int top = NpcPlacement.RecordTop(feetY) + (NpcPlacement.Box - height) / 2;
            return (x, top, left);
        }
    }

    /// <summary>
    /// Lớp 3 của lưới (<see cref="MapLayout.extra"/>) là mảng quái <c>sqir.M</c>: <c>sqir.a(byte[], int, int)</c> (0xf161e8) chép
    /// <c>sqlf.k.j</c> (lớp thứ ba của s2c/11) thành byte[][] (đọc ở <c>sqir.J</c> 0xee57ac). Giá trị: 1 đóng, 0 đường đi, 2 chỗ sinh:
    /// 33 ô 2 của M1 đúng là 33 ô (cột, hàng) server gửi trong s2c/43 0.0.7 (Gà Điên (5, 10), (15, 20), (19, 20)…). [Đo code + gói]
    /// </summary>
    public sealed class MobLanes
    {
        public const int Closed = 1, Spawn = 2;
        readonly MapLayout layout;

        public MobLanes(MapLayout layout) { this.layout = layout ?? throw new ArgumentNullException(nameof(layout)); }

        public int Rows => layout.rows;
        public int Cols => layout.cols;
        public int Width => layout.cols * (int)MapData.ClientTile;

        public int Cell(int row, int col) =>
            row < 0 || col < 0 || row >= layout.rows || col >= layout.cols || layout.extra.Length < layout.rows * layout.cols
                ? Closed : layout.extra[row * layout.cols + col];

        /// <summary>
        /// Quái đi được ở ô này không: <c>sqkg.a</c> (0x1065edc, <c>cbz</c> ở 0x1068918) quay đầu khi ô của <c>sqir.M</c> khác 0, và
        /// <c>sqir.J()</c> (0xee6680…0xee6e30) đã đổi mọi ô 2 thành 0 sau khi gom chúng vào danh sách chỗ sinh <c>sqir.p</c>
        /// (<c>cmp w8, 2</c> → <c>sqmh(cột, hàng)</c> → <c>bastore(M[hàng], cột, 0)</c>). Vậy đi được = ô 0 hoặc 2 của lớp 3. [Đo code]
        /// </summary>
        public bool Open(int row, int col) { int c = Cell(row, col); return c == 0 || c == Spawn; }

        /// <summary>Các ô 2, theo hàng từ trên xuống, trái sang phải.</summary>
        public List<(int row, int col)> SpawnCells()
        {
            var list = new List<(int, int)>();
            for (int r = 0; r < layout.rows; r++)
                for (int c = 0; c < layout.cols; c++)
                    if (Cell(r, c) == Spawn) list.Add((r, c));
            return list;
        }
    }

    /// <summary>
    /// Một quái đi lại trên bản đồ, như <c>com.mh.sqkf</c> + bộ não <c>com.mh.sqkg.a(sqkf, byte[][], sqt)</c> (0x1065edc). Đơn vị
    /// client; (<see cref="A"/>, <see cref="B"/>) là góc trên-trái hộp hình (<c>sqfk.A, B</c>), <see cref="C"/> × <see cref="D"/> cỡ
    /// hộp (nửa cỡ điểm ảnh của tấm).
    /// <list type="bullet">
    /// <item>Gọi mỗi tick 40 ms từ <c>sqir.e_()</c> (0xf19ea8, vòng quái ở 0xf24110, cùng hàm với vật lý nhân vật <c>sqcf.a</c>),
    /// cho mọi quái trừ con đang đánh (<c>sqir.S</c>). Không có lúc nghỉ: trạng thái 0 (<c>sqkf.m</c>) thì đi mỗi tick; trạng thái
    /// khác 0 chỉ có khi vào trận (<c>sqkf.b(1)</c>). [Đo code; video mob1: Gà Điên đi liền 10 s, chỉ quay đầu ở hai đầu đường]</item>
    /// <item>Bước: <c>kf.d(a[h]·i, b[h]·i)</c> = <c>A += a[h]·i</c>, <c>sqkf.a</c> = {0, 0, −1, 1}, <c>sqkf.b</c> = {−1, 1, 0, 0}
    /// (clinit 0x1063e80), tức chỉ đi ngang. Rồi hàng <c>(B + D − d(5))/48</c>, cột <c>(A + (h == 3 ? hitbox.c : 0))/48</c> với
    /// hitbox rộng <c>C − d(12)</c> (lúc sinh, 0xf129c0); ô đó chặn thì <c>kf.c(0, h == 2 ? 3 : 2)</c> (không lùi lại). Sau cùng
    /// <c>sqt.a(kf)</c> (0x7384b0) kẹp hộp trong bản đồ; bị kẹp cũng quay đầu.</item>
    /// <item>Tốc độ <c>i = d(sqtf.a(2, 4))</c> = 3, 4 hay 6 đơn vị mỗi tick, hướng đầu <c>sqtf.a(2, 3)</c>, trạng thái 0
    /// (<c>sqir.a(x, y, sqkh, Texture, bool)</c> 0xf13228, 0xf13cb4). Video: Gà Điên đi 4,0 đơn vị/tick (99 đơn vị/giây). [Đo]</item>
    /// <item>Sinh ở ô (cột, hàng) của s2c/43: <c>x = cột·48</c>, <c>y = hàng·48</c> (0xefe224), hộp <c>kf.a_(x + 48 − C, y + 48 − D)</c>
    /// (0xf13574). Frida 30/11: cả 34 quái M1 có B = hàng·48 + 48 − D đúng với ô (<c>kh.k</c>, <c>kh.l</c>) (Gà Điên hàng 14 → 649,
    /// Heo Mọi hàng 21 → 995, Chỉ Huy Sơn Tặc hàng 20 → 916…), tốc độ <c>i</c> 3, 4, 6, sqfa.o tăng 1 mỗi ~40 ms, A đổi đúng i mỗi
    /// tick, quay đầu không dừng. Hình lệch xuống so với lớp ô là do lớp vẽ (<see cref="MapEntityDraw.Drop"/>), không phải B. [Đo code + Frida]</item>
    /// </list>
    /// </summary>
    public sealed class MobWalker
    {
        /// <summary>Bảng dx theo hướng (<c>sqkf.a</c>).</summary>
        public static readonly int[] DirX = { 0, 0, -1, 1 };
        public const int DirLeft = 2, DirRight = 3;
        /// <summary>Hitbox hẹp hơn hộp d(12) = 18 (<c>kf.b(d_(), l(), m() − d(12), d(18))</c> 0xf12ddc). [Đo code]</summary>
        public const int HitboxTrim = 18;
        /// <summary>Hàng xét: đáy hộp − d(5) (0x1067cb0…0x1067db4). [Đo code]</summary>
        public const int RowLift = 7;

        public int A, B, C, D;
        public int Dir, Speed, Index;
        /// <summary>
        /// Hệ số tốc độ của bản remake (1 = đúng game). Phần lẻ cộng dồn qua các tick nên quái vẫn đi đều; màn chơi đặt
        /// <c>MapEntityLayer.MobSpeedScale</c>.
        /// </summary>
        public float SpeedScale = 1f;
        float carry;

        /// <summary>Tốc độ như game: d(k) với k ∈ [2, 4].</summary>
        public static int RollSpeed(Random rng) => NpcPlacement.Client(rng.Next(2, 5));

        public static int RollDir(Random rng) => rng.Next(DirLeft, DirRight + 1);

        public bool FacingRight => Dir == DirRight;
        public float CenterX => A + C / 2f;
        public int Row => (int)Math.Floor((B + D - RowLift) / MapData.ClientTile);
        public int HitboxWidth => C - HitboxTrim;

        /// <summary>Quái ở ô (<paramref name="col"/>, <paramref name="row"/>) với hộp <paramref name="width"/> × <paramref name="height"/>.</summary>
        public static MobWalker AtTile(int col, int row, int width, int height, int speed, int dir, int index = 0)
        {
            int tile = (int)MapData.ClientTile;
            return new MobWalker
            {
                A = col * tile + tile - width,
                B = row * tile + tile - height,
                C = width,
                D = height,
                Speed = speed,
                Dir = dir,
                Index = index,
            };
        }

        /// <summary>Một tick như <c>sqkg.a</c>.</summary>
        public void Step(MobLanes lanes)
        {
            carry += Speed * SpeedScale;
            int dx = (int)carry;
            carry -= dx;
            A += DirX[Dir] * dx;
            int front = A + (Dir == DirRight ? HitboxWidth : 0);
            int col = (int)Math.Floor(front / MapData.ClientTile);
            if (col >= 0 && col < lanes.Cols && !lanes.Open(Row, col)) Turn();
            if (A < 0) { A = 0; Turn(); }
            else if (A + C > lanes.Width) { A = lanes.Width - C; Turn(); }
        }

        void Turn() => Dir = Dir == DirLeft ? DirRight : DirLeft;

        /// <summary>
        /// Không có ô của server (bản đồ chưa bắt s2c/43 0.0.7): <paramref name="count"/> quái lên các ô 2 (danh sách <c>sqir.p</c> của
        /// <c>sqir.J</c>), bốc ngẫu nhiên bằng <c>sqtf.a(n)</c> rồi bỏ khỏi danh sách như <c>sqir.a(byte[], byte)</c> (0xefafd4, 0xefd68c);
        /// hết ô thì dùng lại. Thứ tự ngẫu nhiên theo <paramref name="seed"/> (Random của Java không tái tạo được). [Đo code]
        /// </summary>
        public static List<(int row, int col)> ShuffledSpawnCells(MobLanes lanes, int count, int seed)
        {
            var rng = new Random(seed);
            List<(int row, int col)> cells = lanes.SpawnCells();
            var list = new List<(int, int)>();
            if (cells.Count == 0) return list;
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }
            for (int i = 0; i < count; i++) list.Add(cells[i % cells.Count]);
            return list;
        }
    }

    /// <summary>
    /// Nhãn trên đầu quái (<c>sqkf.a_(sql, x, y)</c> 0x104e4a0): hộp NinePatch <c>com.d.sqk.az</c> rộng tên + ô hệ, cao
    /// <c>O = sqey.o.b() + 2</c>, giữa ngang ở <c>A + y</c> (<c>sqkf.y</c> = C/2), đỉnh ở <c>B + J − O/2</c> với <c>J = K − (d(2) + O/2)</c>,
    /// <c>K = d(2)</c> (<c>sqkf.f(int)</c> 0x10605a8, <c>g(int)</c> 0x1060bfc, gọi lúc sinh 0xf11cc4/0xf1228c). Frida 30/11 đọc ở cả
    /// 12 quái: K = 3, O = 17, J = −8, <c>y</c> = C/2 (40, 41, 35, 36, 39), N = rộng tên + ô hệ. Ô hệ (<c>sqds.b</c>, ảnh
    /// <c>elementsicon</c> 4 ô 15 × 15, <c>sqds.f</c> = 15 đọc bằng Frida) chỉ số <c>sqkf.f()</c> (0x105fd6c) = <c>kh.c ≤ 5 ? kh.c &gt;&gt; 1 : −1</c>
    /// (kh.c = byte hệ của s2c/43: 0 Hỏa, 2 Lôi, 4 Thủy → 0 lửa, 1 sét, 2 giọt nước), rộng <c>sqds.f + 2</c>. Tên phông
    /// <c>sqey.o</c> (chelthmsd12) căn trái sau ô hệ, màu <c>sqkf.L</c>, rồi trả màu trắng. Hình vẽ ở <c>B + e()</c>, <c>e()</c> = K khi
    /// có tấm (0x1052d1c). [Đo code + Frida]
    /// </summary>
    public static class MobLabel
    {
        /// <summary><c>K</c> = d(2): hình vẽ thấp hơn B 3 (Frida: K = 3). [Đo code + Frida]</summary>
        public const int SpriteDrop = 3;
        /// <summary>Ô hệ <c>sqds.f</c> = 15 (Frida) + 2. [Đo code + Frida]</summary>
        public const int IconSize = 15, IconGap = 2;
        /// <summary>
        /// Cao dòng <c>sqey.o.b()</c> = <c>(int)(getLineHeight()·1,2)</c> (<c>com.a.sqd.b()</c> 0x6c84fc) với chelthmsd12: Frida đọc
        /// getLineHeight() = 12,5 → 15. [Đo code + Frida]
        /// </summary>
        public const int Line = 15;
        /// <summary>Cao nhãn O = Line + 2 = 17 (Frida: <c>sqkf.O</c> = 17 ở mọi quái; ảnh chụp 30/11: hộp cao 37 điểm ảnh = 17,1 đơn vị). [Đo code + Frida]</summary>
        public const int Height = Line + 2;
        /// <summary><c>J = K − (d(2) + O/2)</c> = −8 (Frida). [Đo code + Frida]</summary>
        public const int LabelOffset = SpriteDrop - (3 + Height / 2);
        /// <summary>
        /// Ảnh NinePatch <c>com.d.sqk.az</c>: <c>sqk.b</c> (0x241991c) nạp <c>sqk.a("ui/dim_plate.png")</c> (chuỗi
        /// <c>cstrings[86]</c> của <c>com.d.sqk</c>, pool 0x2944a, 0x2433f84), lề 4 (Frida: ảnh 12 × 12, lề 4 cả bốn phía, màu
        /// trắng). Ảnh là đen độ đục 77/255 với góc bo 2 điểm ảnh. [Đo code + Frida]
        /// </summary>
        public const string BoxImage = "ui/x1/dim_plate.png";
        public const int BoxInset = 4;
        /// <summary>Độ đục của ảnh <c>dim_plate.png</c> (mọi điểm ảnh (0, 0, 0, 77)), dùng khi thiếu ảnh. [Đo file]</summary>
        public const float BoxAlpha = 77 / 255f;

        /// <summary>Chỉ số ô hệ như <c>sqkf.f()</c>: byte hệ 0…5 → hệ &gt;&gt; 1, còn lại −1 (không vẽ ô).</summary>
        public static int ElementIcon(int element) => element >= 0 && element <= 5 ? element >> 1 : -1;

        /// <summary>Tấm hình trên bản đồ: tấm đi bộ <c>sprite + 8</c>, thiếu thì quả cầu <c>9000 + hệ</c> (0xf10cec, 0xf10ea4). [Đo code]</summary>
        public static int BlobSheet(int element) => 9000 + Math.Max(0, Math.Min(2, ElementIcon(element) < 0 ? 0 : ElementIcon(element)));

        /// <summary>Hộp nhãn (trái, trên, rộng) cho tên rộng <paramref name="nameWidth"/>.</summary>
        public static (float left, float top, float width) Box(MobWalker w, float nameWidth, int element)
        {
            float total = nameWidth + (ElementIcon(element) >= 0 ? IconSize + IconGap : 0);
            return (w.CenterX - total / 2f, w.B + LabelOffset - Height / 2, total);
        }
    }

    /// <summary>Màu tên quái như <c>sqkf.a(sqkh, sqcc, Texture)</c> (0x10480a0). [Đo code]</summary>
    public static class MobNameColor
    {
        public const uint White = 0xFFFFFFFF, Red = 0xFFFF0000, Gold = 0xFFFFD700, Cyan = 0xFF00FFFF;

        /// <summary>
        /// <c>sqkh.g</c> = 2 (boss) đỏ, = 1 vàng; còn lại theo cấp quái − cấp nhân vật (<c>sqcc.M</c>): ≥ 5 CYAN, còn lại trắng
        /// (cả hai nhánh ≤ −10 và −9…4 đều là WHITE).
        /// </summary>
        public static uint Of(int kind, int mobLevel, int playerLevel)
        {
            if (kind == 2) return Red;
            if (kind == 1) return Gold;
            return mobLevel - playerLevel >= 5 ? Cyan : White;
        }
    }

    /// <summary>
    /// Hộp thoại NPC <c>com.g.e.sqey</c> (cha <c>com.g.h.sqg</c>), mở bởi <c>sqlf.a(String, String, Array)</c> (0x1163eb0) qua
    /// <c>com.g.sqa.j()</c>. Toạ độ stage, y hướng LÊN từ đáy màn như libGDX. [Đo code]
    /// <list type="bullet">
    /// <item><c>sqey.layout</c> (0x2b2b678): <c>g = (int)(W·0,4·0,5)</c>, <c>h = (int)(W·0,6)</c> (máy ngang, <c>sqo.g</c> false),
    /// <c>i = h − 40</c> (bề rộng xuống dòng của lời).</item>
    /// <item><c>sqey.a()</c> (0x2b2a1ac): <c>j = J.b() + I.b()·số dòng(f, i) + 40</c> (J = regular18, I = regular16 của
    /// <c>com.mh.sqey</c>).</item>
    /// <item><c>sqey.draw</c> (0x2b2c9cc): NinePatch <c>com.d.sqk.aC</c> ở (g, <c>sqg.c()</c>, h, j); tên <c>J.a(…, g + 20, đỉnh − 20, 8)</c>
    /// màu <c>Color.BLACK</c>; lời <c>I.a(…, g + 20, đỉnh − 20 − J.b(), i, 1)</c> màu BLACK; rồi trả WHITE.</item>
    /// <item><c>sqg.c()</c> (0x304bb00) = <c>sqg.b() + 114</c>; <c>sqg.b()</c> (0x304b780) = <c>com.g.t.sqag.a(sqo.g, 2)</c> = 2 khi máy
    /// ngang (0x36a2158 trả tham số khi cờ false). Hàng nút: ScrollPane <c>(0, sqg.b(), W, 114)</c> (<c>sqg.layout</c> 0x304ab80).</item>
    /// <item>Chân dung <c>sqey.a(Batch, float)</c> (0x2b2ff2c): ảnh <c>p</c> chia <c>sqk.b()</c>, x = g + 8, đáy = đỉnh hộp − 6 (hằng
    /// <c>m</c> = 8, <c>o</c> = 6 của jadx).</item>
    /// <item>Nút <c>com.g.h.sqe</c>: mỗi nút <c>com.g.c.sqa(nhãn, sqey.r, 114, 114)</c> (0x3038fd8), <c>f = 16 + 120·n + 16</c>
    /// (0x3039844), x đầu = <c>(W − f)/2 + 16</c> nếu W &gt; f, không thì 16, bước 120 (0x303ae8c), <c>Rectangle(x, 0, 114, 114)</c>.</item>
    /// </list>
    /// </summary>
    public static class NpcDialogLayout
    {
        public const int ButtonRow = 114, ButtonSize = 114, ButtonPitch = 120, ButtonPad = 16, RowBottom = 2;
        public const int TextInset = 20, BoxExtra = 40, PortraitLeft = 8, PortraitSink = 6;

        public static int BoxX(float stageWidth) => (int)(stageWidth * 0.4 * 0.5);
        public static int BoxWidth(float stageWidth) => (int)(stageWidth * 0.6);
        public static int WrapWidth(float stageWidth) => BoxWidth(stageWidth) - BoxExtra;
        /// <summary>Đáy hộp tính từ đáy màn (<c>sqg.c()</c>).</summary>
        public static int BoxBottom => RowBottom + ButtonRow;
        public static int BoxHeight(int nameLine, int textLine, int lines) => nameLine + textLine * lines + BoxExtra;
        public static int RowWidth(int buttons) => ButtonPad + ButtonPitch * buttons + ButtonPad;

        /// <summary>Mép trái nút thứ <paramref name="index"/> (từ trái màn).</summary>
        public static float ButtonX(float stageWidth, int buttons, int index)
        {
            float f = RowWidth(buttons);
            float x0 = stageWidth > f ? (stageWidth - f) * 0.5f + ButtonPad : ButtonPad;
            return x0 + ButtonPitch * index;
        }
    }
}
