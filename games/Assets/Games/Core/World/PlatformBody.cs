using System;

namespace Games.Core.World
{
    /// <summary>Trạng thái di chuyển, đánh số như trường state của gói c2s/1169, s2c/1262 và sqlp.j của game.</summary>
    public enum MoveState
    {
        Stand = 0,
        Run = 1,
        /// <summary>Đang ở trên thang (leo lên, leo xuống hoặc đứng yên trên thang).</summary>
        Ladder = 2,
        /// <summary>Rời thang: trèo qua đỉnh thang lên nền, hoặc bước xuống đất ở chân thang (3 tick).</summary>
        LeaveLadder = 3,
        /// <summary>Chém (nút tấn công): đứng yên hết bảng tick rồi về đứng (<see cref="MapAttack"/>, PlatformBody.Attack.cs).</summary>
        Attack = 4,
        Jump = 5,
        Fall = 6,
        Land = 7,
        /// <summary>Vừa bám vào thang (3 tick) rồi sang <see cref="Ladder"/>.</summary>
        GrabLadder = 8,
    }

    /// <summary>
    /// Nhân vật đi trên lưới ô của bản đồ như game (docs/app/events/06-map-mobs.md#đi-lại): tick cố định <see cref="Tick"/>,
    /// chạy ngang, nhảy, rơi, chạm đất, leo thang, bay khi đeo cánh. Toạ độ là chỗ chân, đơn vị client (ô 48).
    /// <para>
    /// Máy trạng thái đọc trong code game 1.1.2: com.mh.sqcf.a(sqfk, sqt) ở 0x8da148 (switch theo sqlp.j ở 0x8dc0c4, bảng nhảy
    /// 0x5c7e30), đặt trạng thái là sqlp.f(int) ở 0x124b1e0, hết hoạt ảnh là sqlp.a_() ở 0x123c048. Hitbox sqlp.m (sqno a, b, c,
    /// d) rộng 25, cao 48; X ở đây là giữa hitbox (m.a = X − 12,5), Y là chân (m.b + m.d). Chiều dọc khi nhảy, rơi tính theo đơn
    /// vị server rồi đổi sang client bằng d(n) = floor(3n/2) (sqjp.a ở 0x101feb4).
    /// </para>
    /// <para>
    /// Loại ô (lớp 2 của gói Map) là trường bit, đọc các hàm tĩnh của com.mh.sqt: c(t) = bit 0x20 thang (0x7377fc), d(t) = bit
    /// 0x10 mặt đứng được (0x73794c), f(t) = (t &amp; 0x41) == 0x41 dốc lên bên phải (0x737d44), e(t) = (t &amp; 0x42) == 0x42 dốc
    /// xuống bên phải (0x737bec), a(t) = bit 0x08 đầu đi qua được (0x7376ac; không khí 15, 11, 72 và nền 27 đều có bit này).
    /// </para>
    /// </summary>
    public sealed partial class PlatformBody
    {
        /// <summary>Thời gian một tick (giây): 40 ms, đọc trong com.mh.sqes.</summary>
        public const float Tick = 0.04f;
        /// <summary>
        /// Lúc lên, vận tốc l giảm 1 mỗi tick (sqcf.a 0x8e6248); lúc rơi, l tăng 2 mỗi tick (0x8e1b7c) rồi kẹp ở lực nhảy sqlp.a
        /// (0x8e6098: l &gt; a thì l = a), nên tốc độ rơi tối đa bằng <see cref="JumpStrength"/>. Đơn vị server mỗi tick. [Đo code]
        /// </summary>
        public const int GravityUp = 1, GravityDown = 2;
        /// <summary>sqlp.f(6) đặt l = 1 khi vào trạng thái rơi từ trạng thái khác (0x1253bdc). [Đo code]</summary>
        public const int FallStart = 1;
        /// <summary>
        /// Chạm đất kéo dài 1 tick: sqlp.f(7) đặt hình rơi sqem chế độ 2 (bảng sqem.g[2] = {2, 2}, clinit 0xbc5ddc); sqlp.a_()
        /// chạy trước vật lý mỗi tick (sqir.e_ 0xf19ea8: 0xf2676c trước sqcf.a 0xf293ec), tăng bước rồi thấy hết hoạt ảnh và
        /// sqlp.f(0). [Đo code]
        /// </summary>
        public const int LandTicks = 1;
        /// <summary>
        /// Hai hàng của bảng tư thế thang sqcq.g (clinit 0x9a96bc): g[0] = {0, 0, 0} (rời thang, sqlp.f(3) đặt chế độ 0),
        /// g[1] = {1, 2, 3, 1, 2, 3} (bám thang và leo, sqlp.f(8), f(2) đặt chế độ 1). [Đo code]
        /// </summary>
        public const int LadderHoldFrames = 3, LadderClimbFrames = 6;
        /// <summary>Rời thang sang ngang: x ± 16 rồi rơi (sqlp.c_(m.a ∓ 16), sqlp.d(6, 4 hoặc 8), 0x903df8). [Đo code]</summary>
        public const float LadderStepOff = 16;

        /// <summary>Tốc độ chạy, đơn vị client mỗi tick (sqlp.i; mặc định ứng với M ≥ 20: 13 = d(9)). Leo thang và bay cùng tốc độ.</summary>
        public int RunSpeed = Server(9);
        /// <summary>Lực nhảy sqlp.a, đơn vị server mỗi tick (mặc định ứng với M ≥ 20: 16). Cũng là tốc độ rơi tối đa.</summary>
        public int JumpStrength = 16;
        /// <summary>
        /// Bay bằng cánh: sqlp.t, chép từ sqcc.ak mỗi lần đổi trạng thái (sqlp.f 0x124b738); sqcc.b() (0x8ccd50) đặt ak = true khi
        /// một món đang mặc (sqcc.J) có loại sqr.d == 4, tức "Cánh Tiên", "Cánh Quỷ" (data/items.json loại 4). Khi bay: không rơi
        /// lúc đứng hay chạy, lên/xuống thành chạy theo hướng 1/2, đi 8 hướng theo bảng sqlp.b, sqlp.c. Client chưa có đồ mặc nên
        /// màn chơi để false.
        /// </summary>
        public bool Flying;

        /// <summary>d(n) của game: đơn vị server sang client, floor(3n / 2).</summary>
        public static int Server(int n) => (int)Math.Floor(3 * n / 2.0);

        /// <summary>Tốc độ và lực nhảy theo chỉ số di chuyển M của nhân vật, như sqlp.c(sqcc) (0x1233408): i = d(b(M)), a = e(M).</summary>
        public void SetMoveStat(int m)
        {
            RunSpeed = Server(Math.Min(Math.Max(0, m) / 10 + 7, 9));
            JumpStrength = Math.Min(Math.Max(0, m) / 10 + 14, 16);
        }

        const float Tile = MapData.ClientTile;
        /// <summary>Khoảng bám mặt đất khi đang đứng hoặc chạy: lớn hơn RunSpeed (13) vì dốc đi 1:1.</summary>
        const float Snap = 20f;
        /// <summary>Hitbox sqlp.m: rộng 25, cao 48 (đơn vị client).</summary>
        public const float Width = 25, Height = 48;
        /// <summary>sqlp.ai = −33: đầu dò trần ở m.b + ai + d(20) = đỉnh hitbox − 3 (sqlp.l() 0x125fe24).</summary>
        const int HeadProbe = -33 + 30;

        public const int Ground = 0x10, Ladder = 0x20, SlopeUp = 0x41, SlopeDown = 0x42, Passable = 0x08;

        /// <summary>Hướng như sqlp.k (1 lên, 2 xuống, 4 trái, 8 phải, cộng lại là chéo) và bảng sqlp.b (dx), sqlp.c (dy) ở clinit 0x1298f58.</summary>
        public static readonly int[] DirX = { 0, 0, 0, 0, -1, -1, -1, 0, 1, 1, 1 }, DirY = { 0, -1, 1, 0, 0, -1, 1, 0, 0, -1, 1 };

        readonly MapLayout layout;
        readonly float width, height;
        float pending;

        /// <summary>X: giữa hitbox 25 × 48 của game (sqlp.m), Y: chân (mặt đất dưới chân), đơn vị client.</summary>
        public float X, Y;
        /// <summary>sqlp.q (độ cao đã lên, server) và sqlp.l (vận tốc dọc, server).</summary>
        int airH, airV;
        /// <summary>Hướng leo thang như sqlp.k: 1 lên, 2 xuống.</summary>
        public int LadderDir = 1;
        /// <summary>sqlp.o: đang bấm lên hoặc xuống trên thang (hoạt ảnh leo chỉ chạy khi true).</summary>
        public bool Climbing;
        /// <summary>
        /// Hoạt ảnh thang sqcq (lớp sqfa): <see cref="LadderMode"/> là hàng l (0 = g[0], 1 = g[1]), <see cref="LadderFrame"/> là
        /// bước o. Bước hiện ra là sqcq.g[l][o] (<see cref="LadderStep"/>). Hai giá trị giữ qua các trạng thái như đối tượng sqlp.g
        /// của game (bước ra khỏi thang sang ngang không đổi chúng).
        /// </summary>
        public int LadderMode, LadderFrame;
        /// <summary>Bước của động tác thang (động tác 5) đang hiện: g[0] luôn 0, g[1] = {1, 2, 3, 1, 2, 3}.</summary>
        public int LadderStep => LadderMode == 1 ? LadderFrame % 3 + 1 : 0;
        /// <summary>sqcf.g: quãng đi mỗi tick lúc trèo qua đỉnh thang.</summary>
        int leaveStep;
        public MoveState State = MoveState.Stand;
        public bool FacingRight = true;
        /// <summary>Số tick đã ở trạng thái hiện tại (để chọn tư thế).</summary>
        public int StateTicks;
        /// <summary>Hướng bay sqlp.k khi <see cref="Flying"/> (0 là đứng yên).</summary>
        public int FlyDir;

        public PlatformBody(MapLayout layout, float x, float y)
        {
            this.layout = layout;
            width = layout.cols * Tile;
            height = layout.rows * Tile;
            X = x;
            Y = y;
            float? s = Surface(X, Y - Snap, Y + Snap);
            if (s.HasValue) Y = s.Value;
            else
            {
                State = MoveState.Fall;
                airV = FallStart;
            }
        }

        public bool Grounded => State == MoveState.Stand || State == MoveState.Run || State == MoveState.Land;
        public bool OnLadder => State == MoveState.Ladder || State == MoveState.GrabLadder || State == MoveState.LeaveLadder;

        /// <summary>Chạy đủ số tick trong <paramref name="seconds"/> giây. <paramref name="dir"/>: −1 trái, 0 đứng, 1 phải.</summary>
        public void Update(float seconds, int dir, bool jump) => Update(seconds, dir, 0, jump);

        /// <summary>Như dưới, coi "lên" còn giữ khi vừa bấm hoặc đang đẩy lên.</summary>
        public void Update(float seconds, int dir, int vertical, bool jump) => Update(seconds, dir, vertical, jump, jump || vertical < 0);

        /// <summary>
        /// <paramref name="vertical"/>: −1 đang giữ lên, 1 đang giữ xuống (leo thang, bay); <paramref name="jump"/>: vừa bấm nhảy
        /// (nút nhảy hoặc vừa đẩy joystick lên); <paramref name="upHeld"/>: phím lên hay nút nhảy còn giữ.
        /// <para>
        /// Như sqcf.e[0] của game: bấm đặt cờ, nhả phím xoá cờ (sqcf.a(int) 0x93d550), nhảy hoặc bám thang xoá cờ (0x8f54fc). Cờ còn
        /// tới tick sau dù khung hình này không có tick nào: trước đây lần bấm rơi vào khung không có tick 40 ms (60 khung/s thì
        /// hơn nửa số khung) bị mất, nên nhảy (cả nhảy chéo) lúc được lúc không.
        /// </para>
        /// </summary>
        public void Update(float seconds, int dir, int vertical, bool jump, bool upHeld)
        {
            if (jump) upLatch = true;
            pending += seconds;
            while (pending >= Tick)
            {
                pending -= Tick;
                Step(dir, vertical, upLatch);
                if (upUsed || !upHeld) upLatch = false;
            }
        }

        /// <summary>sqcf.e[0] còn đặt (đã bấm lên/nhảy, chưa dùng, chưa nhả).</summary>
        bool upLatch;
        /// <summary>Tick vừa rồi đã dùng cờ lên (nhảy hoặc bám thang).</summary>
        bool upUsed;

        public void Step(int dir, bool jump) => Step(dir, 0, jump);

        public void Step(int dir, int vertical, bool jump)
        {
            MoveState before = State;
            upUsed = false;
            LadderAnim();
            if (Flying && (Grounded || State == MoveState.Jump || State == MoveState.Fall)) Fly(dir, vertical);
            else switch (State)
            {
                case MoveState.Ladder: OnLadderTick(dir, vertical); break;
                case MoveState.GrabLadder: break; // trạng thái 8: chờ hết hoạt ảnh bám (LadderAnim)
                case MoveState.LeaveLadder: LeaveLadderTick(); break;
                case MoveState.Attack: AttackTick(); break;
                default: Walk(dir, vertical, jump); break;
            }
            StateTicks = State == before ? StateTicks + 1 : 0;
        }

        /// <summary>
        /// Phần thang của sqlp.a_() (0x123c048), chạy trước vật lý mỗi tick (sqir.e_ 0xf19ea8): trạng thái 8 xét sqci.c_() (bước
        /// cuối, 0xc350f4) trước, hết thì sqlp.f(2) (0x123e384; b_(1) cùng chế độ nên giữ bước), rồi luôn tăng bước; trạng thái 2
        /// tăng bước khi sqlp.o (tick trước có bấm lên/xuống); trạng thái 3 luôn tăng bước. Tăng bước = sqfa.a_() (0xc31af4):
        /// o = (o + 1) mod độ dài hàng. Vậy bám thang kéo dài 6 tick, hiện bước 1, 2, 3, 1, 2, 3 (không phải tư thế đứng yên).
        /// </summary>
        void LadderAnim()
        {
            switch (State)
            {
                case MoveState.GrabLadder:
                    if (LadderFrame == LadderClimbFrames - 1) Set(MoveState.Ladder);
                    LadderFrame = (LadderFrame + 1) % LadderClimbFrames;
                    break;
                case MoveState.Ladder:
                    if (Climbing) LadderFrame = (LadderFrame + 1) % LadderClimbFrames;
                    break;
                case MoveState.LeaveLadder:
                    LadderFrame = (LadderFrame + 1) % LadderHoldFrames;
                    break;
            }
        }

        void Walk(int dir, int vertical, bool jump)
        {
            if (Grounded)
            {
                // Đứng/chạy: lên (sqcf.e[0]) thì bám thang nếu giữa thân là thang, không thì nhảy nếu đầu đi qua được
                // (sqcf.a, nhánh trạng thái 0 ở 0x8e02a4 và 0x8ecb94); xuống (e[1]) thì bám thang nếu ô dưới chân là thang (0x8ecee0).
                if ((jump || vertical < 0) && TryGrabUp()) { upUsed = true; return; }
                if (vertical > 0 && TryGrabDown()) return;
                if (jump && Is(HeadRow(), Col(X), Passable))
                {
                    airH = 0;
                    airV = JumpStrength;   // sqlp.f(5): l = a (+ sqlp.O = 0), q = 0 (0x12553b8, 0x12558bc)
                    Set(MoveState.Jump);
                    upUsed = true;
                }
            }

            if (dir != 0)
            {
                // Trên không giữ hướng nhìn (gói chạm đất giữ hướng cũ); vẫn đi ngang theo phím.
                if (Grounded) FacingRight = dir > 0;
                if (!BlockedAhead(dir, Grounded))
                {
                    X = Math.Max(Width / 2, Math.Min(width - Width / 2, X + dir * RunSpeed));
                    if (Grounded) PushOutOfWall(dir);
                }
            }

            switch (State)
            {
                case MoveState.Stand:
                case MoveState.Run:
                case MoveState.Land:
                {
                    // Đứng được khi ô ở hàng chân, cột m.a + d(5) hoặc m.a + m.c − d(5), là đất hoặc dốc (đuôi trạng thái 0/1 của
                    // sqcf.a, 0x8fa38c…0x9063c4; nhánh chạy 0x90c2b4…0x918d08): thử cột giữa trước (bám dốc), rồi hai cột lùi vào 7.
                    float? s = Surface(X, Y - Snap, Y + Snap) ?? Surface(X - Inset, Y - Snap, Y + Snap) ?? Surface(X + Inset, Y - Snap, Y + Snap);
                    if (s.HasValue)
                    {
                        Y = s.Value;
                        // Tick chạm đất tính là tick đầu của Land: giữ đủ LandTicks tick rồi về đứng hoặc chạy.
                        if (State != MoveState.Land || StateTicks + 1 >= LandTicks) Set(dir != 0 ? MoveState.Run : MoveState.Stand);
                    }
                    else StartFall();
                    break;
                }
                case MoveState.Jump:
                {
                    // Trạng thái 5 (0x8dc6ec): q += l; m.b −= d(q) − d(q cũ); l −= 1; l = 0 thì rơi, đầu chạm ô không có bit 0x08 cũng rơi.
                    int old = airH;
                    airH += airV;
                    Y = Math.Max(Height, Y - (Server(airH) - Server(old)));
                    airV -= GravityUp;
                    if (airV <= 0 || !Is(HeadRow(), Col(X), Passable)) StartFall();
                    break;
                }
                case MoveState.Fall:
                {
                    // Trạng thái 6 (0x8dc864): m.b += d(l); l += 2; l = min(l, a); rồi xét chạm đất.
                    Y += Server(airV);
                    airV = Math.Min(airV + GravityDown, JumpStrength);
                    // Không chạm đất mà rơi quá đáy: sqt.b(sqno) (0x73a048) kẹp m.b + m.d ≤ D cuối tick, và sqss.c trả 0 ngoài lưới
                    // (0x194e098) nên không bao giờ chạm đất ở đáy: nhân vật vẫn ở trạng thái rơi, nằm ở đáy bản đồ.
                    if (!TryLand()) ClampBottom();
                    break;
                }
            }
        }

        /// <summary>Cột dò đất lùi vào trong hitbox d(5) = 7: m.a + 7 = X − 5,5 và m.a + m.c − 7 = X + 5,5.</summary>
        const float Inset = Width / 2 - 7;

        void StartFall()
        {
            if (State != MoveState.Fall) airV = FallStart;
            Set(MoveState.Fall);
        }

        /// <summary>
        /// Chạm đất lúc rơi (0x8e852c…0x8ff574): hàng chân rF = (m.b + m.d)/48, hàng trước rP = (m.b + m.d − d(a))/48. Ô dốc lên ở
        /// cột mép phải hoặc dốc xuống ở cột mép trái thì đặt chân lên mặt dốc; không thì ô đất ở cột m.a + d(5) hoặc
        /// m.a + m.c − d(5) và rP ≠ rF (chân vừa qua mép trên ô) thì đứng ở mép trên ô.
        /// </summary>
        bool TryLand()
        {
            float left = X - Width / 2, right = X + Width / 2;
            int rowF = Row(Y);
            int rowP = Row(Y - Server(JumpStrength));
            float? land = null;
            if (Is(rowF, Col(right), SlopeUp)) land = (rowF + 1) * Tile - Mod(right);
            else if (Is(rowF, Col(left), SlopeDown)) land = rowF * Tile + Mod(left);
            else if (rowP != rowF && (Is(rowF, Col(left + Server(5)), Ground) || Is(rowF, Col(right - Server(5)), Ground))) land = rowF * Tile;
            if (!land.HasValue) return false;
            Y = land.Value;
            Set(MoveState.Land);
            return true;
        }

        /// <summary>Lên ở ô thang giữa thân (m.b + m.d/2, m.a + m.c/2): canh giữa ô (m.a = cột·48 + (48 − 25)/2), sqlp.d(8, 1).</summary>
        bool TryGrabUp()
        {
            int col = Col(X);
            if (!Is((int)Math.Floor((Y - Height / 2) / Tile), col, Ladder)) return false;
            X = CenterOn(col);
            LadderDir = 1;
            Set(MoveState.GrabLadder);
            return true;
        }

        /// <summary>Xuống ở ô thang ngay dưới chân (hàng (m.b + m.d + d(8))/48): canh giữa ô, m.b = hàng·48 (thân vào ô thang), sqlp.d(8, 2).</summary>
        bool TryGrabDown()
        {
            int col = Col(X), row = (int)Math.Floor((Y + Server(8)) / Tile);
            if (!Is(row, col, Ladder)) return false;
            X = CenterOn(col);
            Y = row * Tile + Height;
            LadderDir = 2;
            Set(MoveState.GrabLadder);
            return true;
        }

        static float CenterOn(int col) => col * Tile + (int)(Tile - Width) / 2 + Width / 2;

        /// <summary>
        /// Trạng thái 2 (0x8dc3ec): leo bằng tốc độ chạy sqlp.i, hết thang thì rời thang, sang ngang thì bước ra và rơi. Hàng tính
        /// bằng phép chia nguyên của Java (cắt về 0), và cuối mỗi tick sqt.b(sqno) (0x73a048) kẹp hitbox trong bản đồ (m.b ≥ 0):
        /// thang chạm hàng 0 thì m.b + d(10) &lt; 48 vẫn là hàng 0, nhân vật dừng ở mép trên bản đồ, vẫn trên thang.
        /// </summary>
        void OnLadderTick(int dir, int vertical)
        {
            int col = Col(X);
            Climbing = vertical != 0;
            if (vertical < 0)
            {
                // Đổi từ xuống sang lên: k = 1 và sqcq.j() (0x8e2dd8; 0x9a710c: o + 1, quá cuối hàng thì 0).
                if (LadderDir == 2) LadderFrame = (LadderFrame + 1) % LadderClimbFrames;
                LadderDir = 1;
                Y -= RunSpeed;
                int upper = Row(Y - Height + Server(10));
                if (!Is(upper, col, Ladder))
                {
                    // Thân trên ra khỏi thang: sqcf.f = chân − đáy ô đó, sqcf.g = f/3, sqlp.f(3).
                    leaveStep = (int)(Y - (upper + 1) * Tile) / 3;
                    ClampTop();
                    Set(MoveState.LeaveLadder);
                    return;
                }
                int feet = Row(Y), top = Row(Y - Height);
                if (Is(top, col, Ladder) && Is(feet, col, Ground))
                {
                    // Chân vào ô thang có mặt đứng (nền thang xuyên qua, ô 51) mà đầu vẫn ở thang (0x8f6c14): sqcf.f = chân − đáy
                    // ô chân (âm), sqcf.g = f/3, sqlp.f(3): lùi xuống |g| mỗi tick rồi m.b về bội 48, tức đứng lên mặt ô đó. Khi f chia
                    // hết cho 3 thì chân về đúng đáy ô và m.b/48·48 không kéo lên, nhân vật đứng trên ô thang bên dưới rồi rơi.
                    leaveStep = (int)(Y - (feet + 1) * Tile) / 3;
                    Set(MoveState.LeaveLadder);
                    return;
                }
            }
            else if (vertical > 0)
            {
                // Đổi từ lên sang xuống: k = 2 và sqcq.k() (0x8e64cc; 0x9a7d08: o − 1, âm thì bước cuối). Hoạt ảnh vẫn chạy xuôi
                // bảng g[1] khi leo xuống (sqlp.a_ chỉ tăng bước).
                if (LadderDir == 1) LadderFrame = (LadderFrame + LadderClimbFrames - 1) % LadderClimbFrames;
                LadderDir = 2;
                Y += RunSpeed;
                int feet = Row(Y);
                if (!Is(feet, col, Ladder) || Is(feet, col, Ground))
                {
                    // Chân vào ô không phải thang (hoặc ô thang có mặt đứng): chân lên mép trên ô, sqlp.f(3).
                    Y = feet * Tile;
                    leaveStep = 0;
                    ClampBottom();
                    Set(MoveState.LeaveLadder);
                    return;
                }
            }
            ClampTop();
            ClampBottom();
            if (dir != 0)
            {
                X = Math.Max(Width / 2, Math.Min(width - Width / 2, X + dir * LadderStepOff));
                FacingRight = dir > 0;
                StartFall();
            }
        }

        /// <summary>sqt.b(sqno): m.b &lt; 0 thì m.b = 0.</summary>
        void ClampTop() => Y = Math.Max(Y, Height);
        /// <summary>sqt.b(sqno): m.b + m.d &gt; D thì m.b = D − m.d.</summary>
        void ClampBottom() => Y = Math.Min(Y, height);

        /// <summary>
        /// Trạng thái 3 (0x8dc574): đi lên sqcf.g mỗi tick khi leo lên; hết hoạt ảnh (sqlp.d.c_(), bước 2 của g[0]) thì m.b về bội
        /// 48, đứng, không có đất thì rơi. Hoạt ảnh tăng bước trước vật lý nên trạng thái 3 đi đúng 2 tick: f/3 hai lần.
        /// </summary>
        void LeaveLadderTick()
        {
            if (LadderDir == 1) Y -= leaveStep;
            ClampTop();
            if (LadderFrame != LadderHoldFrames - 1) return;
            leaveStep = 0;
            float top = Row(Y - Height) * Tile;
            Y = top + Height;
            Set(MoveState.Stand);
            if (!Is(Row(Y), Col(X), Ground)) StartFall();
        }

        /// <summary>
        /// Dò tường trước khi đi ngang, như nhánh chạy (sqcf.b ở 0x90ba34, sqcf.a ở 0x90b2dc, cờ đẩy = 1) và điều khiển trên không
        /// (sqcf.a(sqlp, sqno, sqss, sqt) 0x933078): ô (giữa thân, (m.a − i)/48) là tường khi đi trái, hoặc
        /// (giữa thân, (m.a + m.c + i)/48) là tường khi đi phải, thì không đi; lúc chạy (cờ đẩy 1) còn dồn hitbox sát mép tường.
        /// Trên không cờ đẩy = 0 (w7 = 0 ở 0x934758, 0x935eec): chỉ chặn, không dồn; rồi dò thêm ô ở hàng chân (m.b + m.d)/48,
        /// cùng cột phía trước, bằng sqt.h khi đi trái, sqt.g khi đi phải (0x9347bc, 0x935f50): là tường cũng chặn. [Đo code]
        /// </summary>
        bool BlockedAhead(int dir, bool grounded)
        {
            int mid = Row(Y - Height / 2);
            if (dir < 0)
            {
                int c = Row(X - Width / 2 - RunSpeed);
                if (WallLeft(TypeAt(mid, c)))
                {
                    if (grounded) X = (c + 1) * Tile + Width / 2;
                    return true;
                }
                return !grounded && WallLeft(TypeAt(Row(Y), c));
            }
            else
            {
                int c = Row(X + Width / 2 + RunSpeed);
                if (WallRight(TypeAt(mid, c)))
                {
                    if (grounded) X = c * Tile - Width / 2;
                    return true;
                }
                return !grounded && WallRight(TypeAt(Row(Y), c));
            }
        }

        /// <summary>Sau khi chạy ngang (hướng 4 hoặc 8): ô (chân − 1, (m.a − 1)/48) hoặc (chân − 1, (m.a + m.c)/48) là tường theo sqt.h thì dồn ra mép ô (0x926c0c…0x928fb0).</summary>
        void PushOutOfWall(int dir)
        {
            int row = Row(Y - 1);
            if (dir < 0)
            {
                int c = Row(X - Width / 2 - 1);
                if (WallLeft(TypeAt(row, c))) X = (c + 1) * Tile + Width / 2;
            }
            else
            {
                int c = Row(X + Width / 2);
                if (WallLeft(TypeAt(row, c))) X = c * Tile - Width / 2;
            }
        }

        /// <summary>
        /// Tường khi đi sang trái: sqt.h(t) (0x7381f0) = không có bit 0x02 và sqt.l(t) (bit 0x40) false. Ô có bit 0x02 (không khí
        /// 15, 11, nền 27, ô mép 26, thang) cho đi qua; ô có bit 0x40 (không khí hang 72, đất 80, dốc) cũng cho qua; ô mép phải 25
        /// (0x19), 20, 0 chặn.
        /// </summary>
        public static bool WallLeft(int t) => (t & 0x02) == 0 && (t & 0x40) == 0;
        /// <summary>Tường khi đi sang phải: sqt.g(t) (0x737e9c) = không có bit 0x01 và không có bit 0x40: ô mép trái 26 (0x1a), 22, 20, 0 chặn.</summary>
        public static bool WallRight(int t) => (t & 0x01) == 0 && (t & 0x40) == 0;

        /// <summary>
        /// Bay (sqlp.t), trạng thái 1 với hướng k từ phím (sqcf.a 0x8eab0c…0x8ff090): đứng bấm lên/xuống thành chạy hướng 1/2
        /// (sqlp.d(1, 1) ở 0x8df8ac). Mỗi tick, trước khi đi:
        /// có thành phần xuống mà ô (chân + d(8), cột giữa) là đất không phải thang thì sqlp.f(0), đứng (0x8fcb48, 0x8feeec);
        /// có thành phần trái thì sqcf.a(m, p, map, sqt, true) (0x92aad4): ô (giữa thân, (m.a − i)/48) là tường trái thì
        /// m.a = (cột + 1)·48 và bỏ tick; có thành phần phải thì sqcf.b (0x92bd08): ô (giữa thân, (m.a + m.c + i)/48) là tường
        /// phải thì m.a = cột·48 − m.c và bỏ tick. Rồi đi (b[k]·i, c[k]·i) (sqlp.e ở 0x926bc8); k là 4 hoặc 8 thì xét thêm ô
        /// (chân − 1, (m.a − 1)/48) hoặc (chân − 1, (m.a + m.c)/48) bằng sqt.h, chạm thì dồn ra mép ô (0x926c0c…0x928fb0). Cuối
        /// tick sqt.b kẹp hitbox trong bản đồ. Không có kiểm tra trần: bay lên chỉ dừng ở mép trên bản đồ.
        /// </summary>
        void Fly(int dir, int vertical)
        {
            int k = (vertical < 0 ? 1 : vertical > 0 ? 2 : 0) | (dir < 0 ? 4 : dir > 0 ? 8 : 0);
            if (k == 3 || k == 12 || k == 15) k = 0;
            if (k == 0)
            {
                FlyDir = 0;
                Set(MoveState.Stand);
                return;
            }
            int dx = DirX[k], dy = DirY[k];
            if (dir != 0) FacingRight = dir > 0;
            if (dy > 0)
            {
                int below = Row(Y + Server(8));
                if (Is(below, Col(X), Ground) && !Is(below, Col(X), Ladder))
                {
                    FlyDir = 0;
                    Set(MoveState.Stand);
                    return;
                }
            }
            int mid = Row(Y - Height / 2);
            if (dx < 0)
            {
                int c = Row(X - Width / 2 - RunSpeed);
                if (WallLeft(TypeAt(mid, c)))
                {
                    X = (c + 1) * Tile + Width / 2;
                    return;
                }
            }
            if (dx > 0)
            {
                int c = Row(X + Width / 2 + RunSpeed);
                if (WallRight(TypeAt(mid, c)))
                {
                    X = c * Tile - Width / 2;
                    return;
                }
            }
            FlyDir = k;
            X += dx * RunSpeed;
            Y += dy * RunSpeed;
            if (k == 4)
            {
                int c = Row(X - Width / 2 - 1);
                if (WallLeft(TypeAt(Row(Y - 1), c))) X = (c + 1) * Tile + Width / 2;
            }
            else if (k == 8)
            {
                int c = Row(X + Width / 2);
                if (WallLeft(TypeAt(Row(Y - 1), c))) X = c * Tile - Width / 2;
            }
            X = Math.Max(Width / 2, Math.Min(width - Width / 2, X));
            ClampTop();
            ClampBottom();
            Set(MoveState.Run);
        }

        void Set(MoveState s)
        {
            if (s != State) StateTicks = -1;
            // sqlp.f: 8 và 2 gọi sqci.b_(1), 3 gọi b_(0) (0xc307d0: cùng chế độ thì o = o mod độ dài, khác thì o = 0, l = chế độ).
            int mode = s == MoveState.GrabLadder || s == MoveState.Ladder ? 1 : s == MoveState.LeaveLadder ? 0 : -1;
            if (mode >= 0)
            {
                if (mode != LadderMode) LadderFrame = 0;
                LadderMode = mode;
                LadderFrame %= mode == 1 ? LadderClimbFrames : LadderHoldFrames;
            }
            State = s;
        }

        int HeadRow() => Row(Y - Height + HeadProbe);
        /// <summary>Hàng (hoặc cột) như phép chia nguyên của Java: cắt về 0, nên −47…47 đều là 0.</summary>
        static int Row(float v) => (int)(v / Tile);
        static int Col(float x) => (int)Math.Floor(x / Tile);
        static float Mod(float x) => x - (float)Math.Floor(x / Tile) * Tile;

        /// <summary>Ô (hàng, cột) có đủ các bit <paramref name="bits"/> không (ngoài bản đồ là không khí).</summary>
        public bool Is(int row, int col, int bits) => (TypeAt(row, col) & bits) == bits;

        /// <summary>sqss.c(hàng, cột) (0x194e098): ngoài lưới trả 0 (không đứng được, không thang, đầu không qua được).</summary>
        int TypeAt(int row, int col) => row < 0 || col < 0 || row >= layout.rows || col >= layout.cols ? 0 : layout.Type(row, col);

        /// <summary>
        /// Mặt đứng cao nhất có y trong [<paramref name="from"/>, <paramref name="to"/>] ở cột x: mép trên ô đất, hoặc mặt dốc trong ô
        /// (dốc lên bên phải: đáy ô − (x − mép trái); dốc xuống bên phải: đỉnh ô + (x − mép trái)). Không có thì null.
        /// </summary>
        public float? Surface(float x, float from, float to)
        {
            int col = (int)Math.Floor(x / Tile);
            if (col < 0 || col >= layout.cols) return null;
            int r0 = Math.Max(0, (int)Math.Floor(from / Tile));
            int r1 = Math.Min(layout.rows - 1, (int)Math.Floor(to / Tile));
            float inside = x - col * Tile;
            for (int r = r0; r <= r1; r++)
            {
                int v = layout.Type(r, col);
                float s;
                if ((v & SlopeUp) == SlopeUp) s = (r + 1) * Tile - inside;
                else if ((v & SlopeDown) == SlopeDown) s = r * Tile + inside;
                else if ((v & Ground) != 0) s = r * Tile;
                else continue;
                if (s >= from && s <= to) return s;
            }
            return null;
        }
    }
}
