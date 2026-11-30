using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed partial class PlatformBody
    {
        public int RunSpeed = Server(PhysicsSpec.RunMax);
        public int JumpStrength = PhysicsSpec.JumpMax;

        public static int Server(int n) => (int)Math.Floor(n * (double)MapSpec.ClientPerServer);

        public void SetMoveStat(int m)
        {
            RunSpeed = Server(Math.Min(Math.Max(0, m) / PhysicsSpec.MoveStatStep + PhysicsSpec.RunBase, PhysicsSpec.RunMax));
            JumpStrength = Math.Min(Math.Max(0, m) / PhysicsSpec.MoveStatStep + PhysicsSpec.JumpBase, PhysicsSpec.JumpMax);
        }

        readonly MapLayout _layout;
        readonly float _width, _height;
        float _pending;

        public float X, Y;
        int _airH, _airV;

        public MoveState State = MoveState.Stand;
        public bool FacingRight = true;
        public int StateTicks;

        public PlatformBody(MapLayout layout, float x, float y)
        {
            _layout = layout;
            _width = layout.cols * MapSpec.ClientTile;
            _height = layout.rows * MapSpec.ClientTile;
            X = x;
            Y = y;
            float? s = Surface(X, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap);
            if (s.HasValue) Y = s.Value;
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
            if (jump) _upLatch = true;
            _pending += seconds;
            while (_pending >= PhysicsSpec.Tick)
            {
                _pending -= PhysicsSpec.Tick;
                Step(dir, vertical, _upLatch);
                if (_upUsed || !upHeld) _upLatch = false;
            }
        }

        bool _upLatch;
        bool _upUsed;

        public void Step(int dir, bool jump) => Step(dir, 0, jump);

        public void Step(int dir, int vertical, bool jump)
        {
            MoveState before = State;
            _upUsed = false;
            LadderAnim();
            if (Flying && (Grounded || State == MoveState.Jump || State == MoveState.Fall)) Fly(dir, vertical);
            else
            {
                switch (State)
                {
                    case MoveState.Ladder: OnLadderTick(dir, vertical); break;
                    case MoveState.GrabLadder: break;
                    case MoveState.LeaveLadder: LeaveLadderTick(); break;
                    case MoveState.Attack: AttackTick(); break;
                    default: Walk(dir, vertical, jump); break;
                }
            }
            StateTicks = State == before ? StateTicks + 1 : 0;
        }

        void ClampTop() => Y = Math.Max(Y, PhysicsSpec.Height);
        void ClampBottom() => Y = Math.Min(Y, _height);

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
