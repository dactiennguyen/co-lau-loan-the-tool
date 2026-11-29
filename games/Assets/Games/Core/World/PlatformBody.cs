using System;

namespace Games.Core.World
{
    /// <summary>Trạng thái di chuyển, đánh số như trường state của gói c2s/1169 và s2c/1262 của game.</summary>
    public enum MoveState
    {
        Stand = 0,
        Run = 1,
        Jump = 5,
        Fall = 6,
        Land = 7,
    }

    /// <summary>
    /// Nhân vật đi trên lưới ô của bản đồ như game (tóm tắt trong docs/app/events/06-map-mobs.md#đi-lại): tick cố định
    /// <see cref="Tick"/>, chạy ngang, nhảy, rơi, chạm đất. Toạ độ là chỗ chân, đơn vị client (ô 48).
    /// <para>
    /// Loại ô (lớp 2 của gói Map) là trường bit, đọc trong com.mh.sqt (gọi từ gói di chuyển com.mh.b): bit 0x10 là mặt đứng được,
    /// 0x20 là thang, (v &amp; 0x41) == 0x41 là dốc lên bên phải, (v &amp; 0x42) == 0x42 là dốc xuống bên phải. Mặt đất chỉ chặn khi
    /// đang rơi xuống (nhảy từ dưới xuyên lên được: 323 lần trong dữ liệu người chơi). Chân đứng ở mép trên ô đất của lớp 2.
    /// </para>
    /// <para>
    /// Nhịp và tốc độ đọc trong code game 1.1.2 (docs/app/events/06-map-mobs.md#đi-lại): tick 40 ms (com.mh.sqes, float 0.04 ở
    /// 0xbdbbe0); vật lý của nhân vật mình là com.mh.sqcf.a (0x8da148). Tốc độ chạy mỗi tick = d(min(M/10 + 7, 9)) đơn vị client,
    /// lực nhảy = min(M/10 + 14, 16), M là chỉ số di chuyển của nhân vật (sqlp.c(sqcc) ở 0x1233408); d(n) = floor(3n / 2) đổi
    /// đơn vị server sang client. Chiều dọc tính theo đơn vị server rồi đổi mỗi tick (m.b = gốc + d(l), 0x8de020). Trọng lực
    /// lúc lên −1, lúc rơi +2, rơi tối đa 16 mỗi tick: suy ra từ code và khớp video (nhảy cao 136 server = 204 client, lên
    /// 0,64 s). Thang và cánh (bay) chưa làm.
    /// </para>
    /// </summary>
    public sealed class PlatformBody
    {
        /// <summary>Thời gian một tick (giây): 40 ms, đọc trong com.mh.sqes.</summary>
        public const float Tick = 0.04f;
        /// <summary>Trọng lực lúc lên, lúc rơi và tốc độ rơi tối đa, đơn vị server mỗi tick. [Suy luận từ code + video]</summary>
        public const int GravityUp = 1, GravityDown = 2, MaxFall = 16;
        /// <summary>Video: tư thế chạm đất hiện một khung rồi về đứng.</summary>
        public const int LandTicks = 1;
        /// <summary>Tốc độ chạy, đơn vị client mỗi tick (mặc định ứng với M ≥ 20: 13 = d(9)).</summary>
        public int RunSpeed = Server(9);
        /// <summary>Lực nhảy, đơn vị server mỗi tick (mặc định ứng với M ≥ 20: 16).</summary>
        public int JumpStrength = 16;

        /// <summary>d(n) của game: đơn vị server sang client, floor(3n / 2).</summary>
        public static int Server(int n) => (int)Math.Floor(3 * n / 2.0);

        /// <summary>Tốc độ và lực nhảy theo chỉ số di chuyển M của nhân vật, như sqlp.c(sqcc).</summary>
        public void SetMoveStat(int m)
        {
            RunSpeed = Server(Math.Min(m / 10 + 7, 9));
            JumpStrength = Math.Min(m / 10 + 14, 16);
        }
        const float Tile = MapData.ClientTile;
        /// <summary>Khoảng bám mặt đất khi đang đứng hoặc chạy: lớn hơn RunSpeed (13) vì dốc đi 1:1.</summary>
        const float Snap = 20f;

        public const int Ground = 0x10, Ladder = 0x20, SlopeUp = 0x41, SlopeDown = 0x42;

        readonly MapLayout layout;
        readonly float width, height;
        float pending;

        /// <summary>X: giữa hitbox 25 × 48 của game (sqlp.m), Y: mặt đất dưới chân, đơn vị client.</summary>
        public float X, Y;
        /// <summary>Lúc trên không: gốc (y client lúc rời đất), độ cao và vận tốc lên, đơn vị server.</summary>
        float airBase;
        int airH, airV;
        public MoveState State = MoveState.Stand;
        public bool FacingRight = true;
        /// <summary>Số tick đã ở trạng thái hiện tại (để chọn tư thế).</summary>
        public int StateTicks;

        public PlatformBody(MapLayout layout, float x, float y)
        {
            this.layout = layout;
            width = layout.cols * Tile;
            height = layout.rows * Tile;
            X = x;
            Y = y;
            float? s = Surface(X, Y - Snap, Y + Snap);
            if (s.HasValue) Y = s.Value;
            else State = MoveState.Fall;
        }

        public bool Grounded => State == MoveState.Stand || State == MoveState.Run || State == MoveState.Land;

        /// <summary>Chạy đủ số tick trong <paramref name="seconds"/> giây. <paramref name="dir"/>: −1 trái, 0 đứng, 1 phải.</summary>
        public void Update(float seconds, int dir, bool jump)
        {
            pending += seconds;
            while (pending >= Tick)
            {
                pending -= Tick;
                Step(dir, jump);
                jump = false;   // một lần bấm chỉ nhảy một lần
            }
        }

        public void Step(int dir, bool jump)
        {
            MoveState before = State;
            if (Grounded && jump)
            {
                airBase = Y;
                airH = 0;
                airV = JumpStrength;
                Set(MoveState.Jump);
            }

            if (dir != 0)
            {
                // Trên không giữ hướng nhìn (gói chạm đất giữ hướng cũ); vẫn đi ngang theo phím.
                if (Grounded) FacingRight = dir > 0;
                X = Math.Max(0, Math.Min(width - 1, X + dir * RunSpeed));
            }

            switch (State)
            {
                case MoveState.Stand:
                case MoveState.Run:
                case MoveState.Land:
                {
                    float? s = Surface(X, Y - Snap, Y + Snap);
                    if (s.HasValue)
                    {
                        Y = s.Value;
                        // Tick chạm đất tính là tick đầu của Land: giữ đủ LandTicks tick rồi về đứng hoặc chạy.
                        if (State != MoveState.Land || StateTicks + 1 >= LandTicks) Set(dir != 0 ? MoveState.Run : MoveState.Stand);
                    }
                    else
                    {
                        airBase = Y;
                        airH = 0;
                        airV = 0;
                        Set(MoveState.Fall);
                    }
                    break;
                }
                case MoveState.Jump:
                    airH += airV;
                    airV -= GravityUp;
                    Y = Math.Max(0, airBase - Server(airH));
                    if (airV <= 0) { airV = 0; Set(MoveState.Fall); }
                    break;
                case MoveState.Fall:
                {
                    airV = Math.Max(airV - GravityDown, -MaxFall);
                    airH += airV;
                    float next = airBase - Server(airH);
                    float? s = Surface(X, Y, next);
                    if (s.HasValue)
                    {
                        Y = s.Value;
                        Set(MoveState.Land);
                    }
                    else if (next >= height)
                    {
                        Y = height;
                        Set(MoveState.Land);
                    }
                    else Y = next;
                    break;
                }
            }
            StateTicks = State == before ? StateTicks + 1 : 0;
        }

        void Set(MoveState s)
        {
            if (s != State) StateTicks = -1;
            State = s;
        }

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
