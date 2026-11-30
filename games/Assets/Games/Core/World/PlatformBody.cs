using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    public enum MoveState
    {
        Stand = 0,
        Run = 1,
        Ladder = 2,
        LeaveLadder = 3,
        Attack = 4,
        Jump = 5,
        Fall = 6,
        Land = 7,
        GrabLadder = 8,
    }

    public sealed partial class PlatformBody
    {
        public int RunSpeed = Server(PhysicsSpec.RunMax);
        public int JumpStrength = PhysicsSpec.JumpMax;
        public bool Flying;

        public static int Server(int n) => (int)Math.Floor(n * (double)MapSpec.ClientPerServer);

        public void SetMoveStat(int m)
        {
            RunSpeed = Server(Math.Min(Math.Max(0, m) / PhysicsSpec.MoveStatStep + PhysicsSpec.RunBase, PhysicsSpec.RunMax));
            JumpStrength = Math.Min(Math.Max(0, m) / PhysicsSpec.MoveStatStep + PhysicsSpec.JumpBase, PhysicsSpec.JumpMax);
        }

        readonly MapLayout layout;
        readonly float width, height;
        float pending;

        public float X, Y;
        int airH, airV;
        public int LadderDir = PhysicsSpec.DirUp;
        public bool Climbing;
        public int LadderMode, LadderFrame;
        public int LadderStep => LadderMode == 1 ? LadderFrame % LadderSpec.ClimbPoses + 1 : 0;
        int leaveStep;
        public MoveState State = MoveState.Stand;
        public bool FacingRight = true;
        public int StateTicks;
        public int FlyDir;

        public PlatformBody(MapLayout layout, float x, float y)
        {
            this.layout = layout;
            width = layout.cols * MapSpec.ClientTile;
            height = layout.rows * MapSpec.ClientTile;
            X = x;
            Y = y;
            float? s = Surface(X, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap);
            if (s.HasValue) Y = s.Value;
            else
            {
                State = MoveState.Fall;
                airV = PhysicsSpec.FallStart;
            }
        }

        public bool Grounded => State == MoveState.Stand || State == MoveState.Run || State == MoveState.Land;
        public bool OnLadder => State == MoveState.Ladder || State == MoveState.GrabLadder || State == MoveState.LeaveLadder;

        public void Update(float seconds, int dir, bool jump) => Update(seconds, dir, 0, jump);

        public void Update(float seconds, int dir, int vertical, bool jump) => Update(seconds, dir, vertical, jump, jump || vertical < 0);

        public void Update(float seconds, int dir, int vertical, bool jump, bool upHeld)
        {
            if (jump) upLatch = true;
            pending += seconds;
            while (pending >= PhysicsSpec.Tick)
            {
                pending -= PhysicsSpec.Tick;
                Step(dir, vertical, upLatch);
                if (upUsed || !upHeld) upLatch = false;
            }
        }

        bool upLatch;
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
                case MoveState.GrabLadder: break;
                case MoveState.LeaveLadder: LeaveLadderTick(); break;
                case MoveState.Attack: AttackTick(); break;
                default: Walk(dir, vertical, jump); break;
            }
            StateTicks = State == before ? StateTicks + 1 : 0;
        }

        void LadderAnim()
        {
            switch (State)
            {
                case MoveState.GrabLadder:
                    if (LadderFrame == LadderSpec.ClimbFrames - 1) Set(MoveState.Ladder);
                    LadderFrame = (LadderFrame + 1) % LadderSpec.ClimbFrames;
                    break;
                case MoveState.Ladder:
                    if (Climbing) LadderFrame = (LadderFrame + 1) % LadderSpec.ClimbFrames;
                    break;
                case MoveState.LeaveLadder:
                    LadderFrame = (LadderFrame + 1) % LadderSpec.HoldFrames;
                    break;
            }
        }

        void Walk(int dir, int vertical, bool jump)
        {
            if (Grounded)
            {
                if ((jump || vertical < 0) && TryGrabUp()) { upUsed = true; return; }
                if (vertical > 0 && TryGrabDown()) return;
                if (jump && Is(HeadRow(), Col(X), TileSpec.Passable))
                {
                    airH = 0;
                    airV = JumpStrength;
                    Set(MoveState.Jump);
                    upUsed = true;
                }
            }

            if (dir != 0)
            {
                if (Grounded) FacingRight = dir > 0;
                if (!BlockedAhead(dir, Grounded))
                {
                    X = Math.Max(PhysicsSpec.Width / 2, Math.Min(width - PhysicsSpec.Width / 2, X + dir * RunSpeed));
                    if (Grounded) PushOutOfWall(dir);
                }
            }

            switch (State)
            {
                case MoveState.Stand:
                case MoveState.Run:
                case MoveState.Land:
                {
                    float? s = Surface(X, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap) ?? Surface(X - Inset, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap) ?? Surface(X + Inset, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap);
                    if (s.HasValue)
                    {
                        Y = s.Value;
                        if (State != MoveState.Land || StateTicks + 1 >= PhysicsSpec.LandTicks) Set(dir != 0 ? MoveState.Run : MoveState.Stand);
                    }
                    else StartFall();
                    break;
                }
                case MoveState.Jump:
                {
                    int old = airH;
                    airH += airV;
                    Y = Math.Max(PhysicsSpec.Height, Y - (Server(airH) - Server(old)));
                    airV -= PhysicsSpec.GravityUp;
                    if (airV <= 0 || !Is(HeadRow(), Col(X), TileSpec.Passable)) StartFall();
                    break;
                }
                case MoveState.Fall:
                {
                    Y += Server(airV);
                    airV = Math.Min(airV + PhysicsSpec.GravityDown, JumpStrength);
                    if (!TryLand()) ClampBottom();
                    break;
                }
            }
        }

        const float Inset = PhysicsSpec.Width / 2 - PhysicsSpec.GroundInset;

        void StartFall()
        {
            if (State != MoveState.Fall) airV = PhysicsSpec.FallStart;
            Set(MoveState.Fall);
        }

        bool TryLand()
        {
            float left = X - PhysicsSpec.Width / 2, right = X + PhysicsSpec.Width / 2;
            int rowF = Row(Y);
            int rowP = Row(Y - Server(JumpStrength));
            float? land = null;
            if (Is(rowF, Col(right), TileSpec.SlopeUp)) land = (rowF + 1) * MapSpec.ClientTile - Mod(right);
            else if (Is(rowF, Col(left), TileSpec.SlopeDown)) land = rowF * MapSpec.ClientTile + Mod(left);
            else if (rowP != rowF && (Is(rowF, Col(left + Server(PhysicsSpec.GroundProbe)), TileSpec.Ground) || Is(rowF, Col(right - Server(PhysicsSpec.GroundProbe)), TileSpec.Ground))) land = rowF * MapSpec.ClientTile;
            if (!land.HasValue) return false;
            Y = land.Value;
            Set(MoveState.Land);
            return true;
        }

        bool TryGrabUp()
        {
            int col = Col(X);
            if (!Is((int)Math.Floor((Y - PhysicsSpec.Height / 2) / MapSpec.ClientTile), col, TileSpec.Ladder)) return false;
            X = CenterOn(col);
            LadderDir = PhysicsSpec.DirUp;
            Set(MoveState.GrabLadder);
            return true;
        }

        bool TryGrabDown()
        {
            int col = Col(X), row = (int)Math.Floor((Y + Server(PhysicsSpec.BelowProbe)) / MapSpec.ClientTile);
            if (!Is(row, col, TileSpec.Ladder)) return false;
            X = CenterOn(col);
            Y = row * MapSpec.ClientTile + PhysicsSpec.Height;
            LadderDir = PhysicsSpec.DirDown;
            Set(MoveState.GrabLadder);
            return true;
        }

        static float CenterOn(int col) => col * MapSpec.ClientTile + (int)(MapSpec.ClientTile - PhysicsSpec.Width) / 2 + PhysicsSpec.Width / 2;

        void OnLadderTick(int dir, int vertical)
        {
            int col = Col(X);
            Climbing = vertical != 0;
            if (vertical < 0)
            {
                if (LadderDir == PhysicsSpec.DirDown) LadderFrame = (LadderFrame + 1) % LadderSpec.ClimbFrames;
                LadderDir = PhysicsSpec.DirUp;
                Y -= RunSpeed;
                int upper = Row(Y - PhysicsSpec.Height + Server(LadderSpec.TopProbe));
                if (!Is(upper, col, TileSpec.Ladder))
                {
                    leaveStep = (int)(Y - (upper + 1) * MapSpec.ClientTile) / LadderSpec.LeaveDivisor;
                    ClampTop();
                    Set(MoveState.LeaveLadder);
                    return;
                }
                int feet = Row(Y), top = Row(Y - PhysicsSpec.Height);
                if (Is(top, col, TileSpec.Ladder) && Is(feet, col, TileSpec.Ground))
                {
                    leaveStep = (int)(Y - (feet + 1) * MapSpec.ClientTile) / LadderSpec.LeaveDivisor;
                    Set(MoveState.LeaveLadder);
                    return;
                }
            }
            else if (vertical > 0)
            {
                if (LadderDir == PhysicsSpec.DirUp) LadderFrame = (LadderFrame + LadderSpec.ClimbFrames - 1) % LadderSpec.ClimbFrames;
                LadderDir = PhysicsSpec.DirDown;
                Y += RunSpeed;
                int feet = Row(Y);
                if (!Is(feet, col, TileSpec.Ladder) || Is(feet, col, TileSpec.Ground))
                {
                    Y = feet * MapSpec.ClientTile;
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
                X = Math.Max(PhysicsSpec.Width / 2, Math.Min(width - PhysicsSpec.Width / 2, X + dir * LadderSpec.StepOff));
                FacingRight = dir > 0;
                StartFall();
            }
        }

        void ClampTop() => Y = Math.Max(Y, PhysicsSpec.Height);
        void ClampBottom() => Y = Math.Min(Y, height);

        void LeaveLadderTick()
        {
            if (LadderDir == PhysicsSpec.DirUp) Y -= leaveStep;
            ClampTop();
            if (LadderFrame != LadderSpec.HoldFrames - 1) return;
            leaveStep = 0;
            float top = Row(Y - PhysicsSpec.Height) * MapSpec.ClientTile;
            Y = top + PhysicsSpec.Height;
            Set(MoveState.Stand);
            if (!Is(Row(Y), Col(X), TileSpec.Ground)) StartFall();
        }

        bool BlockedAhead(int dir, bool grounded)
        {
            int mid = Row(Y - PhysicsSpec.Height / 2);
            if (dir < 0)
            {
                int c = Row(X - PhysicsSpec.Width / 2 - RunSpeed);
                if (WallLeft(TypeAt(mid, c)))
                {
                    if (grounded) X = (c + 1) * MapSpec.ClientTile + PhysicsSpec.Width / 2;
                    return true;
                }
                return !grounded && WallLeft(TypeAt(Row(Y), c));
            }
            else
            {
                int c = Row(X + PhysicsSpec.Width / 2 + RunSpeed);
                if (WallRight(TypeAt(mid, c)))
                {
                    if (grounded) X = c * MapSpec.ClientTile - PhysicsSpec.Width / 2;
                    return true;
                }
                return !grounded && WallRight(TypeAt(Row(Y), c));
            }
        }

        void PushOutOfWall(int dir)
        {
            int row = Row(Y - 1);
            if (dir < 0)
            {
                int c = Row(X - PhysicsSpec.Width / 2 - 1);
                if (WallLeft(TypeAt(row, c))) X = (c + 1) * MapSpec.ClientTile + PhysicsSpec.Width / 2;
            }
            else
            {
                int c = Row(X + PhysicsSpec.Width / 2);
                if (WallLeft(TypeAt(row, c))) X = c * MapSpec.ClientTile - PhysicsSpec.Width / 2;
            }
        }

        public static bool WallLeft(int t) => (t & TileSpec.PassLeft) == 0 && (t & TileSpec.PassSides) == 0;
        public static bool WallRight(int t) => (t & TileSpec.PassRight) == 0 && (t & TileSpec.PassSides) == 0;

        void Fly(int dir, int vertical)
        {
            int k = (vertical < 0 ? PhysicsSpec.DirUp : vertical > 0 ? PhysicsSpec.DirDown : 0) | (dir < 0 ? PhysicsSpec.DirLeft : dir > 0 ? PhysicsSpec.DirRight : 0);
            if (k == (PhysicsSpec.DirUp | PhysicsSpec.DirDown) || k == (PhysicsSpec.DirLeft | PhysicsSpec.DirRight)
                || k == (PhysicsSpec.DirUp | PhysicsSpec.DirDown | PhysicsSpec.DirLeft | PhysicsSpec.DirRight)) k = 0;
            if (k == 0)
            {
                FlyDir = 0;
                Set(MoveState.Stand);
                return;
            }
            int dx = PhysicsSpec.FlyDirX[k], dy = PhysicsSpec.FlyDirY[k];
            if (dir != 0) FacingRight = dir > 0;
            if (dy > 0)
            {
                int below = Row(Y + Server(PhysicsSpec.BelowProbe));
                if (Is(below, Col(X), TileSpec.Ground) && !Is(below, Col(X), TileSpec.Ladder))
                {
                    FlyDir = 0;
                    Set(MoveState.Stand);
                    return;
                }
            }
            int mid = Row(Y - PhysicsSpec.Height / 2);
            if (dx < 0)
            {
                int c = Row(X - PhysicsSpec.Width / 2 - RunSpeed);
                if (WallLeft(TypeAt(mid, c)))
                {
                    X = (c + 1) * MapSpec.ClientTile + PhysicsSpec.Width / 2;
                    return;
                }
            }
            if (dx > 0)
            {
                int c = Row(X + PhysicsSpec.Width / 2 + RunSpeed);
                if (WallRight(TypeAt(mid, c)))
                {
                    X = c * MapSpec.ClientTile - PhysicsSpec.Width / 2;
                    return;
                }
            }
            FlyDir = k;
            X += dx * RunSpeed;
            Y += dy * RunSpeed;
            if (k == PhysicsSpec.DirLeft)
            {
                int c = Row(X - PhysicsSpec.Width / 2 - 1);
                if (WallLeft(TypeAt(Row(Y - 1), c))) X = (c + 1) * MapSpec.ClientTile + PhysicsSpec.Width / 2;
            }
            else if (k == PhysicsSpec.DirRight)
            {
                int c = Row(X + PhysicsSpec.Width / 2);
                if (WallLeft(TypeAt(Row(Y - 1), c))) X = c * MapSpec.ClientTile - PhysicsSpec.Width / 2;
            }
            X = Math.Max(PhysicsSpec.Width / 2, Math.Min(width - PhysicsSpec.Width / 2, X));
            ClampTop();
            ClampBottom();
            Set(MoveState.Run);
        }

        void Set(MoveState s)
        {
            if (s != State) StateTicks = -1;
            int mode = s == MoveState.GrabLadder || s == MoveState.Ladder ? 1 : s == MoveState.LeaveLadder ? 0 : -1;
            if (mode >= 0)
            {
                if (mode != LadderMode) LadderFrame = 0;
                LadderMode = mode;
                LadderFrame %= mode == 1 ? LadderSpec.ClimbFrames : LadderSpec.HoldFrames;
            }
            State = s;
        }

        int HeadRow() => Row(Y - PhysicsSpec.Height + PhysicsSpec.HeadProbe);
        static int Row(float v) => (int)(v / MapSpec.ClientTile);
        static int Col(float x) => (int)Math.Floor(x / MapSpec.ClientTile);
        static float Mod(float x) => x - (float)Math.Floor(x / MapSpec.ClientTile) * MapSpec.ClientTile;

        public bool Is(int row, int col, int bits) => (TypeAt(row, col) & bits) == bits;

        int TypeAt(int row, int col) => row < 0 || col < 0 || row >= layout.rows || col >= layout.cols ? 0 : layout.Type(row, col);

        public float? Surface(float x, float from, float to)
        {
            int col = (int)Math.Floor(x / MapSpec.ClientTile);
            if (col < 0 || col >= layout.cols) return null;
            int r0 = Math.Max(0, (int)Math.Floor(from / MapSpec.ClientTile));
            int r1 = Math.Min(layout.rows - 1, (int)Math.Floor(to / MapSpec.ClientTile));
            float inside = x - col * MapSpec.ClientTile;
            for (int r = r0; r <= r1; r++)
            {
                int v = layout.Type(r, col);
                float s;
                if ((v & TileSpec.SlopeUp) == TileSpec.SlopeUp) s = (r + 1) * MapSpec.ClientTile - inside;
                else if ((v & TileSpec.SlopeDown) == TileSpec.SlopeDown) s = r * MapSpec.ClientTile + inside;
                else if ((v & TileSpec.Ground) != 0) s = r * MapSpec.ClientTile;
                else continue;
                if (s >= from && s <= to) return s;
            }
            return null;
        }
    }
}
