using System;
using System.Collections.Generic;

namespace Games.Core.World
{
    /// <summary>
    /// Chỗ vẽ NPC trên bản đồ, như <c>com.mh.sqkv</c> (lớp NPC, cha <c>sqii</c>) của game 1.1.2 (docs/app/map-entities.md#npc).
    /// Đơn vị: client (ô 48, x sang phải, y xuống dưới). Đầu vào là chỗ chân của <see cref="MapPlace"/> (đơn vị server, giữa đáy
    /// ô 32), tức góc trên-trái ô của s2c/11 cộng (16, 32).
    /// </summary>
    public static class NpcPlacement
    {
        /// <summary>Cỡ ô của bản ghi chỗ (<c>sqjn.f</c>, <c>g</c>): d(32) = 48 đơn vị client.</summary>
        public const int Box = 48;
        /// <summary>Tên vàng (Color.GOLD) cách đỉnh hộp 20: <c>sqey.p.a(g, tên, A + C/2, B − 20, 1)</c> (0x10ab2c8). [Đo code]</summary>
        public const int NameGap = 20;
        /// <summary>Ảnh chọn NPC (<c>i-npc-action-normal</c>) đáy ở B − 15, hay B − (cao ảnh quest + 10) khi có dấu hỏi (<c>sqkv.h</c> 0x10adb90). [Đo code]</summary>
        public const int BubbleGap = 15, QuestBubbleGap = 10;
        /// <summary>Dấu hỏi nhiệm vụ <c>sqh.r</c> ("quest" 25 × 25) đáy ở B − 10, giữa hộp (0x10aab0c). [Đo code]</summary>
        public const int QuestGap = 10;

        /// <summary>Đáy hộp cao hơn đáy ô 1 đơn vị (s0s: hộp ở y 842 cho ô đáy 912, hộp cao 69). [Đo ảnh]</summary>
        public const int BottomLift = 1;

        /// <summary><c>sqjp.a</c>: đơn vị server → client, floor(3n/2).</summary>
        public static int Client(int server) => (int)Math.Floor(server * 3 / 2.0);

        /// <summary>
        /// Góc trên-trái hộp động tác (ảnh vẽ nửa cỡ: hộp <paramref name="boxWidth"/> × <paramref name="boxHeight"/> điểm ảnh tấm
        /// thành rộng/2 × cao/2 đơn vị).
        /// <para>
        /// Ngang: <c>A = sqjn.d + (sqjn.f − C)/2</c> (<c>sqkv.a(sqjn)</c> 0x10a608c) với C bằng rộng hộp tính theo điểm ảnh tấm,
        /// nên ảnh nửa cỡ lệch trái, mép phải ở giữa ô. Dọc: đáy hộp ở đáy ô (Hương Lão Trần Bá trên M1: ảnh s0s khớp
        /// (480,5; 842) với camera (0, 604)). Code đọc ra <c>B = sqjn.e + 16 + sqjn.g − D</c>; chỗ gán <c>sqjn.e</c> và lúc C, D đổi
        /// sang nửa cỡ chưa đọc. [Ngang: Đo code + ảnh; dọc: Đo ảnh]
        /// </para>
        /// </summary>
        public static (int left, int top) Sprite(int feetX, int feetY, int boxWidth, int boxHeight)
        {
            int left = Client(feetX - MapData.ServerTile / 2) + (Box - boxWidth) / 2;
            int bottom = Client(feetY);
            return (left, bottom - boxHeight / 2 - BottomLift);
        }

        /// <summary>Giữa tên và ảnh chọn: giữa hộp vẽ (tên ở s0s căn giữa ảnh, lệch 2 đơn vị). [Đo ảnh]</summary>
        public static int CenterX(int left, int boxWidth) => left + boxWidth / 2 / 2;

        public static int NameTop(int top) => top - NameGap;

        public static int BubbleBottom(int top, bool quest, int questHeight) => top - (quest ? questHeight + QuestBubbleGap : BubbleGap);
    }

    /// <summary>
    /// Cổng trên bản đồ: <c>new sqii(new sqij(), sqjn)</c>. <c>com.mh.sqij</c> là vòng xoáy <c>sqdw.a(9206)</c> (tấm 9206, 4 bước,
    /// mỗi bước 2 nhịp; không có tấm thì <c>magic_gate.png</c> 4 khung). Hộp đặt giữa ô: <c>A = d + (f − W)/2</c>,
    /// <c>B = e + (g − H)/2</c> (constructor jadx), tên vàng giữa hộp, đỉnh ở B − <see cref="NameGap"/> (<c>sqii.a_</c> 0xe7a9e8,
    /// <c>sqii.c</c> = 64). [Đo code; W, H theo cách NPC đo được trên ảnh (W là rộng hộp điểm ảnh tấm, H nửa cao, <c>sqjn.e</c> =
    /// d(y) − 16): Suy luận, chưa có ảnh chụp cổng]
    /// </summary>
    public static class PortalPlacement
    {
        public const int Sheet = 9206;
        public const int NameGap = 64;
        /// <summary><c>sqjn.e</c> nhỏ hơn d(y) 16 (đo ở NPC và biển "Bản đồ" trên s0s). [Đo ảnh]</summary>
        public const int RecordLift = 16;

        public static (int left, int top) Box(int feetX, int feetY, int boxWidth, int boxHeight)
        {
            int left = NpcPlacement.Client(feetX - MapData.ServerTile / 2) + (NpcPlacement.Box - boxWidth) / 2;
            int top = NpcPlacement.Client(feetY - MapData.ServerTile) - RecordLift + (NpcPlacement.Box - boxHeight / 2) / 2;
            return (left, top);
        }

        /// <summary>Giữa tên: <c>A + sqij.m()/2</c>, tức giữa ảnh vẽ như tên NPC trên ảnh chụp. [Suy luận theo NPC]</summary>
        public static int NameX(int left, int boxWidth) => left + boxWidth / 2 / 2;

        /// <summary>
        /// Đỉnh dòng tên trên biển: giữa chữ "Cổ Phong" ở đỉnh biển + 14 trên ảnh điện thoại, dòng cao 20. Code: <c>sqfu.a_</c>
        /// (0xce4360) vẽ <c>sqey.p.a(g, tên, A + k + C/2, B + sqfu.c(D, …), 1)</c> màu trắng mặc định. [Đo ảnh; k và c(): Chưa rõ]
        /// </summary>
        public const int SignTextTop = 4;

        /// <summary>
        /// Biển cổng <c>new sqfu(ảnh, sqjn, rộng bản đồ)</c> (jadx): cột của bản ghi nhỏ hơn nửa số cột thì sát mép trái (A = 0, mũi
        /// tên chỉ trái), không thì sát mép phải (A = rộng bản đồ − C); <c>B = (sqjn.g − D)/2 + sqjn.e</c> với <c>sqjn.e</c> = d(y) − 16.
        /// Ảnh điện thoại 30/11, camera (0, 230): biển "Cổ Phong" (ô (34, 336)) có A = 0, đỉnh 488. [Đo code + ảnh]
        /// </summary>
        public static (int left, int top, bool pointsLeft) Sign(int feetX, int feetY, int width, int height, int cols)
        {
            int tileLeft = NpcPlacement.Client(feetX - MapData.ServerTile / 2);
            bool left = cols <= 0 || tileLeft / (int)MapData.ClientTile < cols / 2;
            int x = left ? 0 : cols * (int)MapData.ClientTile - width;
            int top = NpcPlacement.Client(feetY - MapData.ServerTile) - RecordLift + (NpcPlacement.Box - height) / 2;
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
        /// Quái đi được ở ô này không. Code (<c>sqkg.a</c> 0x1065edc, nhánh <c>cbz</c> ở 0x1068918) quay đầu khi ô khác 0; nhưng
        /// video <c>captures/mob1-2026-11-30/mob1.mp4</c> cho thấy Gà Điên ở M1 đi qua ô 2 (cột 5 hàng 10) từ cột 2 tới cột 7, nên ô 2
        /// cũng đi được (chỗ dấu sinh bị xoá khỏi <c>sqir.M</c> chưa thấy). [Đo video]
        /// </summary>
        public bool Open(int row, int col) => Cell(row, col) != Closed;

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
    /// (0xf13574). Video: đáy hộp thấp hơn thế 6 đơn vị (<see cref="SpawnSink"/>). [Đo code; 6: Đo video]</item>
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
        /// <summary>
        /// Đáy hộp (B + D) thấp hơn đáy ô sinh 6 đơn vị: video mob1 (camera (0, 230)), Gà Điên ở hàng 10 có hộp vẽ 466…537 và nhãn
        /// đáy ở 464,7, trong khi công thức sinh cho B + D = 528. Chỗ lệch trong code chưa đọc. [Đo video]
        /// </summary>
        public const int SpawnSink = 6;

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
                B = row * tile + tile - height + SpawnSink,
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
        /// Không có ô của server (bản đồ chưa bắt s2c/43 0.0.7): sinh <paramref name="count"/> quái trên các ô 2 xáo theo
        /// <paramref name="seed"/>. [Suy luận: ô 2 là chỗ server cho quái đứng]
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
    /// Nhãn trên đầu quái (<c>sqkf.a_(sql, x, y)</c> 0x104e4a0): hộp NinePatch <c>com.d.sqk.az</c> (lề 4) rộng tên + ô hệ, cao
    /// <c>O = font.b() + 2</c>, giữa ngang ở <c>A + y</c> (<c>sqkf.y</c> = C/2), đáy ở <c>B + J + O/2</c> với <c>J = K − (d(2) + O/2)</c>,
    /// <c>K = d(2)</c> (<c>sqkf.f(int)</c> 0x10605a8, <c>g(int)</c> 0x1060bfc, gọi lúc sinh 0xf11cc4/0xf1228c) = đúng đỉnh hộp B.
    /// Ô hệ (<c>sqds.b</c>, ảnh <c>elementsicon</c> 4 ô 15 × 15) chỉ số <c>sqkf.f()</c> (0x105fd6c) = <c>kh.c ≤ 5 ? kh.c &gt;&gt; 1 : −1</c>
    /// (kh.c = byte hệ của s2c/43: 0 Hỏa, 2 Lôi, 4 Thủy → 0 lửa, 1 sét, 2 giọt nước), rộng <c>sqds.f + 2</c>. Tên phông
    /// <c>sqey.o</c> (chelthmsd12) căn trái sau ô hệ, màu <c>sqkf.L</c>, rồi trả màu trắng. Hình vẽ ở <c>B + e()</c>, <c>e()</c> = K khi
    /// có tấm (0x1052d1c). [Đo code; ảnh của NinePatch chưa giải chuỗi tên: màu đo trên video]
    /// </summary>
    public static class MobLabel
    {
        /// <summary><c>K</c> = d(2): hình vẽ thấp hơn B 3. [Đo code]</summary>
        public const int SpriteDrop = 3;
        /// <summary>Ô hệ <c>sqds.f</c> = 15 (sqh.H = elementsicon 60 × 15, 4 ô) + 2. [Đo code + ảnh]</summary>
        public const int IconSize = 15, IconGap = 2;
        /// <summary>Cao nhãn O = font.b() + 2; video: hộp cao 35 điểm ảnh = 16 đơn vị. [Đo code + video]</summary>
        public const int Height = 16;
        /// <summary>Hộp tối: nền dưới nhân 0,70 (222 → 157, 188 → 132, 135 → 95 trên video) = đen, độ đục 0,30. [Đo video]</summary>
        public const float BoxAlpha = 0.30f;

        /// <summary>Chỉ số ô hệ như <c>sqkf.f()</c>: byte hệ 0…5 → hệ &gt;&gt; 1, còn lại −1 (không vẽ ô).</summary>
        public static int ElementIcon(int element) => element >= 0 && element <= 5 ? element >> 1 : -1;

        /// <summary>Tấm hình trên bản đồ: tấm đi bộ <c>sprite + 8</c>, thiếu thì quả cầu <c>9000 + hệ</c> (0xf10cec, 0xf10ea4). [Đo code]</summary>
        public static int BlobSheet(int element) => 9000 + Math.Max(0, Math.Min(2, ElementIcon(element) < 0 ? 0 : ElementIcon(element)));

        /// <summary>Hộp nhãn (trái, trên, rộng) cho tên rộng <paramref name="nameWidth"/>.</summary>
        public static (float left, float top, float width) Box(MobWalker w, float nameWidth, int element)
        {
            float total = nameWidth + (ElementIcon(element) >= 0 ? IconSize + IconGap : 0);
            return (w.CenterX - total / 2f, w.B - Height, total);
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
}
