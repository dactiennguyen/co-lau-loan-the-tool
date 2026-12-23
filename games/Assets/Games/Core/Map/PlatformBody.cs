using System;

namespace Games.Core.Map
{
    public sealed partial class PlatformBody
    {
        public int RunSpeed = Server(PhysicsSpec.RunMax);
        public int JumpStrength = PhysicsSpec.JumpMax;

        public static int Server(int n) => (int)Math.Floor(n * (double)MapSpec.ClientPerServer);

        public void SetLevel(int level)
        {
            RunSpeed = Server(Math.Min(Math.Max(0, level) / PhysicsSpec.LevelStep + PhysicsSpec.RunBase, PhysicsSpec.RunMax));
            JumpStrength = Math.Min(Math.Max(0, level) / PhysicsSpec.LevelStep + PhysicsSpec.JumpBase, PhysicsSpec.JumpMax);
        }

        readonly MapLayout _layout;
        readonly float _width, _height;
        readonly FrameTicks _ticks = new FrameTicks();

        public float X, Y;
        public float PrevX, PrevY;
        int _airH, _airV;

        public MoveState State = MoveState.Stand;
        public bool FacingRight = true;
        public int StateTicks;
        public long Steps;
        public Action? BeforeStep, AfterStep;
        public int JumpBuffer { get; private set; }

        public Func<float>? AlphaSource;
        public float Alpha => AlphaSource?.Invoke() ?? _ticks.Alpha;

        PlatformBody(MapLayout layout, float x, float y, MoveState state)
        {
            _layout = layout;
            _width = layout.cols * MapSpec.ClientTile;
            _height = layout.rows * MapSpec.ClientTile;
            X = PrevX = x;
            Y = PrevY = y;
            State = state;
            if (state == MoveState.Fall) _airV = PhysicsSpec.FallStart;
        }

        // docs/app/events/06-map-mobs.md#vào-bản-đồ-và-cú-rơi
        public static PlatformBody Spawn(MapLayout layout, float feetX, float feetY, MoveState state) => new PlatformBody(layout, feetX, feetY, state);

        public PlatformBody(MapLayout layout, float x, float y) : this(layout, x, y, MoveState.Stand)
        {
            float? s = Surface(X, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap);
            if (s.HasValue) Y = PrevY = s.Value;
            else
            {
                State = MoveState.Fall;
                _airV = PhysicsSpec.FallStart;
            }
        }

        /// <summary>
        /// Đặt lại chân ở (x, y) như lúc dựng (server kéo về bằng gói Position): bỏ đà nhảy/rơi, thang, đánh đang chờ; có
        /// mặt đứng trong tầm <see cref="PhysicsSpec.Snap"/> thì đứng lên đó, không thì bắt đầu rơi. Đang bay thì đứng yên tại chỗ.
        /// </summary>
        public void Place(float x, float y)
        {
            X = PrevX = x;
            Y = PrevY = y;
            _airH = _airV = 0;
            AttackBuffer = 0;
            AttackElapsed = 0;
            LadderMode = LadderFrame = _leaveStep = 0;
            Climbing = false;
            JumpBuffer = 0;
            _fallCount = 0;
            StateTicks = 0;
            State = MoveState.Stand;
            _passUntil = -1;
            _downHold = 0;
            if (Flying) return;
            float? s = Surface(X, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap);
            if (s.HasValue) Y = PrevY = s.Value;
            else
            {
                State = MoveState.Fall;
                _airV = PhysicsSpec.FallStart;
            }
        }

        public bool Grounded => State == MoveState.Stand || State == MoveState.Run || State == MoveState.Land;
        public bool OnLadder => State == MoveState.Ladder || State == MoveState.GrabLadder || State == MoveState.LeaveLadder;

        public void Update(float seconds, int dir, bool jump) => Update(seconds, dir, 0, jump);

        public void Update(float seconds, int dir, int vertical, bool jump) => Update(seconds, dir, vertical, jump, jump || vertical < 0);

        public void Update(float seconds, int dir, int vertical, bool jump, bool upHeld)
        {
            Hold(dir, vertical, jump, upHeld);
            for (int n = _ticks.Advance(seconds); n > 0; n--) Step();
        }

        public void Step(int dir, bool jump) => Step(dir, 0, jump);

        public void Step(int dir, int vertical, bool jump)
        {
            Hold(dir, vertical, jump, jump || vertical < 0);
            Step();
        }

        // docs/app/events/06-map-mobs.md#cờ-phím
        public void Step()
        {
            MoveState before = State;
            PrevX = X;
            PrevY = Y;
            BeforeStep?.Invoke();
            LadderAnim();
            AttackAnim();
            if (JumpBuffer > 0) JumpBuffer--;
            CountFall();
            if (!BufferedAttack()) Physics(KeyDir, KeyVertical);
            if (State != before) _fallCount = 0;
            StateTicks = State == before ? StateTicks + 1 : 0;
            Steps++;
            AfterStep?.Invoke();
        }

        void Physics(int dir, int vertical)
        {
            if (WalkStopped()) return;
            if (Flying && (State == MoveState.Stand || State == MoveState.Run))
            {
                Fly(dir, vertical);
                return;
            }
            switch (State)
            {
                case MoveState.Ladder: OnLadderTick(dir, vertical); break;
                case MoveState.GrabLadder: break;
                case MoveState.LeaveLadder: LeaveLadderTick(); break;
                case MoveState.Attack: break;
                default: Walk(dir, vertical); break;
            }
        }

        void ClampTop() => Y = Math.Max(Y, PhysicsSpec.Height);
        void ClampBottom() => Y = Math.Min(Y, _height);

        // docs/app/events/06-map-mobs.md#chờ-qua-cổng
        public void Stand() => Set(MoveState.Stand);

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

        int TypeAt(int row, int col) => row < 0 || col < 0 || row >= _layout.rows || col >= _layout.cols ? 0 : _layout.Type(row, col);

        public float? Surface(float x, float from, float to)
        {
            int col = (int)Math.Floor(x / MapSpec.ClientTile);
            if (col < 0 || col >= _layout.cols) return null;
            int r0 = Math.Max(0, (int)Math.Floor(from / MapSpec.ClientTile));
            int r1 = Math.Min(_layout.rows - 1, (int)Math.Floor(to / MapSpec.ClientTile));
            float inside = x - col * MapSpec.ClientTile;
            for (int r = r0; r <= r1; r++)
            {
                int v = _layout.Type(r, col);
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
