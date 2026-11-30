using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed partial class PlatformBody
    {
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
    }
}
