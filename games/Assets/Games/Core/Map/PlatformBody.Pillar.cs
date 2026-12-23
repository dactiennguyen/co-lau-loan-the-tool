using System;

namespace Games.Core.Map
{
    /// <summary>Đeo cánh bay ngang xuyên trụ đá đặc (người dùng 20/12, khác game gốc: game gốc chặn như tường).</summary>
    // docs/app/events/06-map-mobs.md#cánh-xuyên-trụ
    public sealed partial class PlatformBody
    {
        /// <summary>Ô đá đặc chặn cả hai bên, không phải đất hay thang. Mép bục (chặn một bên) và đất chặn hai bên không tính.</summary>
        bool SolidTile(int row, int col)
        {
            if (row < 0 || col < 0 || row >= _layout.rows || col >= _layout.cols) return false;
            int t = TypeAt(row, col);
            return (t & (TileSpec.Ground | TileSpec.Ladder)) == 0 && WallLeft(t) && WallRight(t);
        }

        /// <summary>Dãy ô đặc liền nhau quanh ô này có chỗ trống ở cả hai đầu, trong bản đồ: bay xuyên được. Cho biết hai ô đầu trống đó.</summary>
        bool Pillar(int row, int col, out int left, out int right)
        {
            left = right = col;
            if (!SolidTile(row, col)) return false;
            while (SolidTile(row, left)) left--;
            while (SolidTile(row, right)) right++;
            return left >= 0 && right < _layout.cols && Open(TypeAt(row, left)) && Open(TypeAt(row, right));
        }

        static bool Open(int t) => !WallLeft(t) && !WallRight(t);

        static (int From, int To) BodyCols(float x) =>
            (Col(x - PhysicsSpec.Width / 2), Col(x + PhysicsSpec.Width / 2 - PhysicsSpec.SurfaceEps));

        /// <summary>Hàng giữa thân và hàng chân: hai hàng mà luật bay xét tường.</summary>
        static (int Mid, int Feet) BodyRows(float y) => (Row(y - PhysicsSpec.Height / 2), Row(y - 1));

        bool InPillar(float x, float y)
        {
            (int from, int to) = BodyCols(x);
            (int mid, int feet) = BodyRows(y);
            for (int c = from; c <= to; c++)
                if (Pillar(mid, c, out _, out _) || Pillar(feet, c, out _, out _)) return true;
            return false;
        }

        /// <summary>Thân ở (x, y), đi về <paramref name="dir"/>: không chạm tường nào ngoài trụ xuyên được.</summary>
        bool ClearButPillars(float x, float y, int dir)
        {
            (int from, int to) = BodyCols(x);
            (int mid, int feet) = BodyRows(y);
            for (int c = from; c <= to; c++)
                if (Blocks(mid, c, dir) || Blocks(feet, c, dir)) return false;
            return true;
        }

        bool Blocks(int row, int col, int dir)
        {
            int t = TypeAt(row, col);
            return (dir < 0 ? WallLeft(t) : WallRight(t)) && !Pillar(row, col, out _, out _);
        }

        /// <summary>Chân ở y thì ngang nền hai bên trụ (hay nền dưới trụ): không xuống nữa, khỏi ra khỏi trụ trong lòng đất.</summary>
        bool FloorBesidePillar(float x, float y)
        {
            (int from, int to) = BodyCols(x);
            int feet = BodyRows(y).Feet;
            for (int c = from; c <= to; c++)
                if (FloorTile(feet, c) || Pillar(feet, c, out int left, out int right) && (FloorTile(feet, left) || FloorTile(feet, right)))
                    return true;
            return false;
        }

        /// <summary>
        /// Một tick bay xuyên trụ: đang ở trong trụ, hoặc bước ngang kế tiếp vào trụ. Đã vào thì đi ngang tới khi ra hẳn dù nhả cần (theo
        /// hướng mặt), đổi hướng thì quay ra; giữ lên hay xuống thì đi kèm phần dọc khi chỗ đó vẫn đi được. <c>false</c>: không phải trụ, bay như thường.
        /// </summary>
        bool ThroughPillar(int k)
        {
            bool inside = InPillar(X, Y);
            int dir = (k & PhysicsSpec.DirLeft) != 0 ? -1 : (k & PhysicsSpec.DirRight) != 0 ? 1 : !inside ? 0 : FacingRight ? 1 : -1;
            if (dir == 0) return false;
            float half = PhysicsSpec.Width / 2, nextX = Math.Max(half, Math.Min(_width - half, X + dir * RunSpeed));
            if (!inside && !InPillar(nextX, Y) || !ClearButPillars(nextX, Y, dir)) return false;
            X = nextX;
            FacingRight = dir > 0;
            int bits = dir < 0 ? PhysicsSpec.DirLeft : PhysicsSpec.DirRight;
            int dy = PhysicsSpec.FlyDirY[k];
            float nextY = Math.Max(PhysicsSpec.Height, Math.Min(_height, Y + dy * RunSpeed));
            if (dy != 0 && ClearButPillars(X, nextY, dir) && (dy < 0 || !FloorBesidePillar(X, nextY)))
            {
                Y = nextY;
                bits |= dy < 0 ? PhysicsSpec.DirUp : PhysicsSpec.DirDown;
            }
            _downHold = 0;
            _dirBits = FlyDir = bits;
            Set(MoveState.Run);
            return true;
        }
    }
}
