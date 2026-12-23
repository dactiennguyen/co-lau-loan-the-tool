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
        /// Hàng đầu tiên dưới khối nền ở cột giữa (các hàng đất liền nhau, không tính thang; ô đặc chặn cả hai bên ngay dưới đất, như
        /// trụ đỡ dưới mép bục, cũng thuộc khối, khỏi dừng giữa tường), chỉ khi dưới đó còn nền để đáp: không xuyên xuống tận đáy bản
        /// đồ. Dùng cho mọi lối xuyên: đang bay giữ xuống hay chéo xuống chạm nền (xuyên ngay) và đứng trên nền giữ chỉ xuống
        /// <see cref="PhysicsSpec.FlyPassHoldTicks"/> tick.
        /// </summary>
        // docs/app/events/06-map-mobs.md#cánh-xuyên-nền
        int? PassUntil() => PassUntil(X, Y);

        bool FloorTile(int row, int col) => Is(row, col, TileSpec.Ground) && !Is(row, col, TileSpec.Ladder);

        /// <summary>Ô thuộc khối nền khi xuyên: đất, hoặc ô đặc (không đất, không thang) chặn cả hai bên.</summary>
        bool BlockTile(int row, int col)
        {
            if (FloorTile(row, col)) return true;
            if (row < 0 || col < 0 || row >= _layout.rows || col >= _layout.cols) return false;
            int t = TypeAt(row, col);
            return (t & TileSpec.Ladder) == 0 && WallLeft(t) && WallRight(t);
        }

        int? PassUntil(float x, float y)
        {
            int col = Col(x), rows = (int)(_height / MapSpec.ClientTile);
            int until = Row(y + Server(PhysicsSpec.BelowProbe));
            while (until < rows && BlockTile(until, col)) until++;
            for (int r = until + 1; r < rows; r++)
                if (FloorTile(r, col)) return until;
            return null;
        }

        /// <summary>
        /// Một tick xuyên nền: xuống đúng một bước chạy. Còn giữ chéo xuống thì đi kèm phần ngang (chặn tường như bay chéo,
        /// <see cref="DiagonalFlyX"/>). Phần ngang đưa giữa thân sang cột khác thì xét lại theo cột mới: ở đó không còn trong khối
        /// (hàng dò trống) là đã ra khỏi khối, hết xuyên; khối ở đó xuyên được thì xuyên hết khối đó; khối ở đó là khối nền đáy (dưới
        /// không còn nền để đáp) thì bỏ phần ngang, xuống thẳng trong cột cũ. Nhả cần hay đổi hướng giữa chừng: xuống thẳng tới hết khối.
        /// </summary>
        // docs/app/events/06-map-mobs.md#cánh-chéo-xuyên-nền
        void PassStep(int k)
        {
            int side = DiagonalDown(k) ? k : PhysicsSpec.DirDown;
            float nextY = Math.Min(Y + RunSpeed, _height);
            if (side != PhysicsSpec.DirDown)
            {
                float half = PhysicsSpec.Width / 2;
                float nextX = Math.Max(half, Math.Min(_width - half, DiagonalFlyX(PhysicsSpec.FlyDirX[side], nextY)));
                if (Col(nextX) == Col(X)) X = nextX;
                else if (!BlockTile(Row(nextY + Server(PhysicsSpec.BelowProbe)), Col(nextX)))
                {
                    X = nextX;
                    _passUntil = -1;
                }
                else if (PassUntil(nextX, nextY) is int deeper)
                {
                    X = nextX;
                    _passUntil = deeper;
                }
                else side = PhysicsSpec.DirDown;
            }
            _dirBits = FlyDir = side;
            Y = nextY;
            Set(MoveState.Run);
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

        /// <summary>
        /// X sau bước bay chéo. Game gốc xét tường chỉ ở hàng giữa thân trước bước, gặp tường thì dồn ra mép ô và bỏ cả tick; bước chéo
        /// đổi hàng nên thân lấn vào cạnh khối nền rồi tick sau bị kéo giật ngược tới 34 đơn vị và đứng khựng ở mép. Remake (người dùng
        /// chọn 06/12): xét cả hàng giữa thân lúc này, hàng giữa thân và hàng chân sau bước; có tường thì phần ngang dừng ở mép (không bao
        /// giờ lùi ngược hướng giữ), phần dọc vẫn đi, nên thân trượt dọc theo mép.
        /// </summary>
        // docs/app/events/06-map-mobs.md#cánh-trượt-mép
        float DiagonalFlyX(int dx, float nextY)
        {
            float to = X + dx * RunSpeed, half = PhysicsSpec.Width / 2;
            int now = Row(Y - PhysicsSpec.Height / 2), nextMid = Row(nextY - PhysicsSpec.Height / 2), nextFeet = Row(nextY - 1);
            // Hàng giữa thân: như chặn tường trước bước. Hàng chân: như PushOutOfWall sau bước ngang (sqt.h cho cả hai hướng), để đổi qua
            // lại ngang ↔ chéo không bị bước ngang kéo ngược.
            if (dx < 0)
            {
                int c = Row(to - half), feet = Row(to - half - 1);
                float edge = to;
                if (WallLeft(TypeAt(now, c)) || WallLeft(TypeAt(nextMid, c))) edge = Math.Max(edge, (c + 1) * MapSpec.ClientTile + half);
                if (WallLeft(TypeAt(nextFeet, feet))) edge = Math.Max(edge, (feet + 1) * MapSpec.ClientTile + half);
                return Math.Min(X, edge);
            }
            else
            {
                int c = Row(to + half);
                float edge = to;
                if (WallRight(TypeAt(now, c)) || WallRight(TypeAt(nextMid, c))) edge = Math.Min(edge, c * MapSpec.ClientTile - half);
                if (WallLeft(TypeAt(nextFeet, c))) edge = Math.Min(edge, c * MapSpec.ClientTile - half);
                return Math.Max(X, edge);
            }
        }

        /// <summary>
        /// Giữ chéo xuống (k = 6, 10) khi đã ở trên nền hay dốc. Game gốc: tick này chạm nền lại đáp, tick sau nhánh đứng lại bắt đầu bay
        /// ngang, nên hình đổi đứng ↔ bay mỗi tick, đứng tại chỗ; đứng trên dốc (ô dốc không có bit đất) thì bắt đầu bay xuống, cắm vào
        /// dốc. Remake (người dùng 07/12, video error-fly): bỏ phần xuống, đi như giữ ngang. Đang bay chéo xuống (tick trước có phần
        /// xuống) chạm nền thì xuyên như bay thẳng xuống (người dùng 09/12), chỉ đáp ở khối nền đáy.
        /// </summary>
        // docs/app/events/06-map-mobs.md#cánh-chéo-xuống-trên-nền
        static bool DiagonalDown(int k) =>
            (k & PhysicsSpec.DirDown) != 0 && (k & (PhysicsSpec.DirLeft | PhysicsSpec.DirRight)) != 0;

        bool OnFloor() => GroundBelow() || FeetOnGround();

        /// <summary>Bắt đầu đi trên nền thay cho bay chéo xuống: thân đang lún dưới mặt đất ở cột giữa (≤ Snap, đáp lún như game gốc) thì đặt lên mặt.</summary>
        // docs/app/events/06-map-mobs.md#cánh-chéo-xuống-trên-nền
        int SidewaysOnFloor(int k)
        {
            if (Surface(X, Y - PhysicsSpec.Snap, Y) is float s && s < Y) Y = s;
            return k & (PhysicsSpec.DirLeft | PhysicsSpec.DirRight);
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
                    if (DiagonalDown(k)) FacingRight = dir > 0;
                    PassStep(k);
                    return;
                }
                _passUntil = -1;
            }
            if (InPillar(X, Y) && ThroughPillar(k)) return;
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
                    : (k & PhysicsSpec.DirDown) != 0 && !GroundBelow() && !(DiagonalDown(k) && FeetOnGround()) ? PhysicsSpec.DirDown
                    : k & (PhysicsSpec.DirLeft | PhysicsSpec.DirRight);
                FlyDir = start;
                if (start == 0) return;
                _dirBits = start;
                Set(MoveState.Run);
                return;
            }
            if (DiagonalDown(k) && (_dirBits & PhysicsSpec.DirDown) == 0 && OnFloor()) k = SidewaysOnFloor(k);
            if ((k == PhysicsSpec.DirLeft || k == PhysicsSpec.DirRight) && (_dirBits & k) == 0)
            {
                _dirBits = FlyDir = k;
                return;
            }
            if (ThroughPillar(k)) return;
            _dirBits = k;
            if ((k == PhysicsSpec.DirLeft || k == PhysicsSpec.DirRight) && WalkOnGround(dir))
            {
                FlyDir = k;
                return;
            }
            int dx = PhysicsSpec.FlyDirX[k], dy = PhysicsSpec.FlyDirY[k];
            if (dy > 0 && GroundBelow())
            {
                // Game gốc: bay xuống chạm nền thì đáp. Remake (project đặt 06/12): đang bay mà giữ xuống thì xuyên luôn ngay tick này,
                // không đứng, không chậm lại; chỉ đáp ở khối nền chạm đáy bản đồ (PassUntil null). Chéo xuống cũng xuyên, vẫn đi chéo
                // (người dùng 09/12, #cánh-chéo-xuyên-nền); trước đó chéo xuống đáp như game gốc.
                if (PassUntil() is int through)
                {
                    _passUntil = through;
                    PassStep(k);
                    return;
                }
                FlyDir = 0;
                Set(MoveState.Stand);
                return;
            }
            bool diagonal = dx != 0 && dy != 0;
            int mid = Row(Y - PhysicsSpec.Height / 2);
            if (dx < 0 && !diagonal)
            {
                int c = Row(X - PhysicsSpec.Width / 2 - RunSpeed);
                if (WallLeft(TypeAt(mid, c)))
                {
                    // Dồn ra mép ô như game gốc, nhưng không lùi ngược hướng giữ khi thân đã lấn sẵn (sau bước chéo, #cánh-trượt-mép).
                    X = Math.Min(X, (c + 1) * MapSpec.ClientTile + PhysicsSpec.Width / 2);
                    return;
                }
            }
            if (dx > 0 && !diagonal)
            {
                int c = Row(X + PhysicsSpec.Width / 2 + RunSpeed);
                if (WallRight(TypeAt(mid, c)))
                {
                    X = Math.Max(X, c * MapSpec.ClientTile - PhysicsSpec.Width / 2);
                    return;
                }
            }
            FlyDir = k;
            float before = X;
            X = diagonal ? DiagonalFlyX(dx, Y + dy * RunSpeed) : X + dx * RunSpeed;
            Y += dy * RunSpeed;
            if (k == PhysicsSpec.DirLeft)
            {
                int c = Row(X - PhysicsSpec.Width / 2 - 1);
                if (WallLeft(TypeAt(Row(Y - 1), c))) X = Math.Min(before, (c + 1) * MapSpec.ClientTile + PhysicsSpec.Width / 2);
            }
            else if (k == PhysicsSpec.DirRight)
            {
                int c = Row(X + PhysicsSpec.Width / 2);
                if (WallLeft(TypeAt(Row(Y - 1), c))) X = Math.Max(before, c * MapSpec.ClientTile - PhysicsSpec.Width / 2);
            }
            X = Math.Max(PhysicsSpec.Width / 2, Math.Min(_width - PhysicsSpec.Width / 2, X));
            ClampTop();
            ClampBottom();
            Set(MoveState.Run);
        }
    }
}
