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
    }

    /// <summary>
    /// Lớp 3 của lưới (<see cref="MapLayout.extra"/>) là chỗ của quái: 1 đóng, 0 đường đi, 2 chỗ sinh. M1 có đúng 33 ô 2 = 33 quái
    /// mỗi khu (5 loại 8 + 6 + 6 + 6 + 7), và cả 33 quái của ảnh bộ nhớ khu 20 (06-map-mobs.md) đều nằm trên các hàng 0/2.
    /// Ô 0/2 là ô thân quái; chân quái ở đỉnh hàng dưới. [Đo đếm và vị trí; nghĩa: Suy luận]
    /// </summary>
    public sealed class MobLanes
    {
        public const int Closed = 1, Spawn = 2;
        readonly MapLayout layout;

        public MobLanes(MapLayout layout) { this.layout = layout ?? throw new ArgumentNullException(nameof(layout)); }

        public int Rows => layout.rows;
        public int Cols => layout.cols;

        public int Cell(int row, int col) =>
            row < 0 || col < 0 || row >= layout.rows || col >= layout.cols || layout.extra.Length < layout.rows * layout.cols
                ? Closed : layout.extra[row * layout.cols + col];

        /// <summary>
        /// Quái đi được ở ô này không. Code (<c>sqkg.a</c> 0x1065edc) đảo chiều khi ô trước mặt khác 0; ở đây ô 2 cũng đi được,
        /// vì quái sinh trên ô 2 sẽ kẹt nếu ô của chính nó chặn. [Suy luận: mảng <c>sqir.M</c> có lẽ đã xoá dấu sinh]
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
    /// Một quái đi lại trên bản đồ, như <c>com.mh.sqkf</c> + bộ não <c>com.mh.sqkg.a(sqkf, byte[][], sqt)</c> (0x1065edc) của game:
    /// mỗi tick 40 ms dời <c>A += a[h]·i</c> với bảng hướng <c>sqkf.a</c> = {0, 0, −1, 1}, <c>sqkf.b</c> = {−1, 1, 0, 0}
    /// (clinit 0x1063e80; h = 2 trái, 3 phải), rồi xét ô trước mặt; ô bị chặn thì đảo hướng 2 ↔ 3 (<c>sqkf.c(0, h')</c>).
    /// Tốc độ <c>i = sqjp.a(sqtf.a(2, 4))</c> = d(2…4) = 3, 4 hay 6, hướng đầu <c>sqtf.a(2, 3)</c>, đặt lúc sinh
    /// (<c>sqir.a(x, y, sqkh, Texture, bool)</c> 0xf0fbf4; <c>sqtf.a(a, b)</c> = a + nextInt(b − a + 1)). [Đo code]
    /// Đơn vị client; <see cref="X"/> là giữa hitbox, <see cref="Feet"/> là đáy.
    /// </summary>
    public sealed class MobWalker
    {
        /// <summary>Bảng dx theo hướng (<c>sqkf.a</c>).</summary>
        public static readonly int[] DirX = { 0, 0, -1, 1 };
        public const int DirLeft = 2, DirRight = 3;
        /// <summary>Nửa rộng hitbox (rộng 25, như sqlp; game đặt bằng <c>sqkf.b(…, 20)</c>, cao 20). [Suy luận: rộng]</summary>
        public const int HalfWidth = 12;
        /// <summary>Ô trước mặt xét cách mép hitbox 5 đơn vị (hằng 5 ở 0x1067cb0). [Đo code; chỗ cộng: Suy luận]</summary>
        public const int Lookahead = 5;

        public float X, Feet;
        public int Row, Dir, Speed;
        public int Index;

        /// <summary>Tốc độ như game: d(k) với k ∈ [2, 4].</summary>
        public static int RollSpeed(Random rng) => NpcPlacement.Client(rng.Next(2, 5));

        public static int RollDir(Random rng) => rng.Next(DirLeft, DirRight + 1);

        public bool FacingRight => Dir == DirRight;

        /// <summary>Một tick: đi một bước, ô trước mặt bị chặn (hay ra khỏi bản đồ) thì lùi lại và đảo hướng.</summary>
        public void Step(MobLanes lanes)
        {
            int dx = DirX[Dir] * Speed;
            float next = X + dx;
            float front = next + DirX[Dir] * (HalfWidth + Lookahead);
            int col = (int)Math.Floor(front / MapData.ClientTile);
            if (!lanes.Open(Row, col))
            {
                Dir = Dir == DirLeft ? DirRight : DirLeft;
                return;
            }
            X = next;
        }

        /// <summary>
        /// Sinh <paramref name="count"/> quái trên các ô 2 của lớp 3, xáo theo <paramref name="seed"/>; ô 2 hết thì dùng lại từ đầu.
        /// Chân ở đỉnh hàng dưới ô, giữa ô. [Suy luận: game sinh theo danh sách s2c/43 lên chỗ nào chưa đọc hết]
        /// </summary>
        public static List<MobWalker> Spawn(MobLanes lanes, int count, int seed)
        {
            var rng = new Random(seed);
            List<(int row, int col)> cells = lanes.SpawnCells();
            var list = new List<MobWalker>();
            if (cells.Count == 0) return list;
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }
            for (int i = 0; i < count; i++)
            {
                (int row, int col) = cells[i % cells.Count];
                list.Add(new MobWalker
                {
                    Index = i,
                    Row = row,
                    X = col * MapData.ClientTile + MapData.ClientTile / 2,
                    Feet = (row + 1) * MapData.ClientTile,
                    Speed = RollSpeed(rng),
                    Dir = RollDir(rng),
                });
            }
            return list;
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
