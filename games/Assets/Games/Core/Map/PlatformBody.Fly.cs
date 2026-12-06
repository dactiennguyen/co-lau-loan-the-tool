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

        /// <summary>Hàng đầu tiên dưới khối nền đang bay xuyên qua (−1: không xuyên); <see cref="_downHold"/> đếm tick giữ xuống trên nền.</summary>
        int _passUntil = -1, _downHold;

        /// <summary>
        /// Hàng đầu tiên dưới khối nền ở cột giữa (các hàng đất liền nhau, không tính thang), chỉ khi dưới đó còn nền để đáp: không xuyên
        /// xuống tận đáy bản đồ. Dùng cho cả hai lối xuyên: đang bay giữ chỉ xuống chạm nền (xuyên ngay) và đứng trên nền giữ chỉ xuống
        /// <see cref="PhysicsSpec.FlyPassHoldTicks"/> tick.
        /// </summary>
        // docs/app/events/06-map-mobs.md#cánh-xuyên-nền
        int? PassUntil()
        {
            int col = Col(X), rows = (int)(_height / MapSpec.ClientTile);
            bool Floor(int r) => Is(r, col, TileSpec.Ground) && !Is(r, col, TileSpec.Ladder);
            int until = Row(Y + Server(PhysicsSpec.BelowProbe));
            while (until < rows && Floor(until)) until++;
            for (int r = until + 1; r < rows; r++)
                if (Floor(r)) return until;
            return null;
        }

        /// <summary>Ô ngay dưới chân (chân + d(8), cột giữa) là đất không phải thang: bay xuống tới đây thì game gốc đáp.</summary>
        public bool GroundJustBelow => GroundBelow();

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
            if (_passUntil >= 0)
            {
                // Đã bắt đầu xuyên thì đi hết khối nền dù nhả cần, khỏi lơ lửng giữa đất.
                if (Row(Y + Server(PhysicsSpec.BelowProbe)) < _passUntil)
                {
                    FlyDir = PhysicsSpec.DirDown;
                    Y = Math.Min(Y + RunSpeed, _height);
                    Set(MoveState.Run);
                    return;
                }
                _passUntil = -1;
            }
            if (k != PhysicsSpec.DirDown || State != MoveState.Stand) _downHold = 0;
            if (k == 0)
            {
                FlyDir = 0;
                Set(MoveState.Stand);
                return;
            }
            if (dir != 0) FacingRight = dir > 0;
            if (State == MoveState.Stand)
            {
                if (k == PhysicsSpec.DirDown && GroundBelow())
                {
                    // Game gốc: chỉ bấm xuống trên đất thì đứng yên. Remake: giữ đủ lâu thì xuyên nền (khối nền chạm đáy bản đồ thì không).
                    FlyDir = 0;
                    if (++_downHold < PhysicsSpec.FlyPassHoldTicks || !(PassUntil() is int until)) return;
                    _downHold = 0;
                    _passUntil = until;
                    _dirBits = FlyDir = PhysicsSpec.DirDown;
                    Set(MoveState.Run);
                    return;
                }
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
                // Game gốc: bay xuống chạm nền thì đáp. Remake (project đặt 06/12): đang bay mà giữ chỉ xuống thì xuyên luôn ngay tick
                // này, không đứng, không chậm lại; chỉ đáp ở khối nền chạm đáy bản đồ (PassUntil null). Chéo xuống vẫn đáp như game gốc.
                if (k == PhysicsSpec.DirDown && PassUntil() is int through)
                {
                    _passUntil = through;
                    FlyDir = PhysicsSpec.DirDown;
                    Y = Math.Min(Y + RunSpeed, _height);
                    Set(MoveState.Run);
                    return;
                }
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
