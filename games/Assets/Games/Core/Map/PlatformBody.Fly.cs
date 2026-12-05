using System;
using Games.Core.Art;
using Games.Core.Common;

namespace Games.Core.Map
{
    public sealed partial class PlatformBody
    {
        public bool Flying;

        // docs/app/events/06-map-mobs.md#cánh-lúc-vào-bản-đồ
        public static bool Flies(CharacterRecord c) => c != null && (c.flies || c.wing != WingSpec.None);

        public void Apply(CharacterRecord c)
        {
            if (c == null) return;
            SetLevel(c.level);
            Flying = Flies(c);
        }

        public int FlyDir;

        bool GroundBelow()
        {
            int below = Row(Y + Server(PhysicsSpec.BelowProbe));
            return Is(below, Col(X), TileSpec.Ground) && !Is(below, Col(X), TileSpec.Ladder);
        }

        // docs/app/events/06-map-mobs.md#cánh-đi-sát-đất
        bool FeetOnGround()
        {
            int row = Row(Y), probe = Server(PhysicsSpec.GroundProbe);
            return Standable(TypeAt(row, Col(X - PhysicsSpec.Width / 2 + probe))) || Standable(TypeAt(row, Col(X + PhysicsSpec.Width / 2 - probe)));
        }

        static bool Standable(int t) =>
            (t & TileSpec.Ground) != 0 || (t & TileSpec.SlopeUp) == TileSpec.SlopeUp || (t & TileSpec.SlopeDown) == TileSpec.SlopeDown;

        // docs/app/events/06-map-mobs.md#cánh-đi-sát-đất
        bool SlopeAhead(int dir)
        {
            float left = X - PhysicsSpec.Width / 2, right = X + PhysicsSpec.Width / 2;
            return dir < 0
                ? Is(Row(Y), Col(right - RunSpeed), TileSpec.SlopeUp) || Is(Row(Y - RunSpeed), Col(left - RunSpeed), TileSpec.SlopeDown)
                : Is(Row(Y + RunSpeed), Col(left + RunSpeed), TileSpec.SlopeDown) || Is(Row(Y - RunSpeed), Col(right + RunSpeed), TileSpec.SlopeUp);
        }

        // docs/app/events/06-map-mobs.md#cánh-đi-sát-đất
        bool WalkOnGround(int dir)
        {
            if (!FeetOnGround()) return false;
            float? s = Ground();
            if (!s.HasValue) return false;
            if (Math.Abs(s.Value - Y) > PhysicsSpec.SurfaceEps && !SlopeAhead(dir)) return false;
            Y = s.Value;
            StepX(dir, true);
            s = Ground();
            if (s.HasValue) Y = s.Value;
            Set(MoveState.Run);
            return true;
        }

        // docs/app/events/06-map-mobs.md#cờ-lên-khi-bay
        void Fly(int dir, int vertical)
        {
            int k = (vertical < 0 ? PhysicsSpec.DirUp : vertical > 0 ? PhysicsSpec.DirDown : 0) | (dir < 0 ? PhysicsSpec.DirLeft : dir > 0 ? PhysicsSpec.DirRight : 0);
            if (k == 0)
            {
                FlyDir = 0;
                Set(MoveState.Stand);
                return;
            }
            if (dir != 0) FacingRight = dir > 0;
            if (State == MoveState.Stand)
            {
                int start = (k & PhysicsSpec.DirUp) != 0 ? PhysicsSpec.DirUp
                    : (k & PhysicsSpec.DirDown) != 0 && !GroundBelow() ? PhysicsSpec.DirDown
                    : k & (PhysicsSpec.DirLeft | PhysicsSpec.DirRight);
                FlyDir = start;
                if (start == 0) return;
                _dirBits = start;
                Set(MoveState.Run);
                return;
            }
            if ((k == PhysicsSpec.DirLeft || k == PhysicsSpec.DirRight) && (_dirBits & k) == 0)
            {
                _dirBits = FlyDir = k;
                return;
            }
            _dirBits = k;
            if ((k == PhysicsSpec.DirLeft || k == PhysicsSpec.DirRight) && WalkOnGround(dir))
            {
                FlyDir = k;
                return;
            }
            int dx = PhysicsSpec.FlyDirX[k], dy = PhysicsSpec.FlyDirY[k];
            if (dy > 0 && GroundBelow())
            {
                FlyDir = 0;
                Set(MoveState.Stand);
                return;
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
            X = Math.Max(PhysicsSpec.Width / 2, Math.Min(_width - PhysicsSpec.Width / 2, X));
            ClampTop();
            ClampBottom();
            Set(MoveState.Run);
        }
    }
}
