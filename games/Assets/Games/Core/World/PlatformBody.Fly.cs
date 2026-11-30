using System;
using Games.Core.Auth;
using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed partial class PlatformBody
    {
        public bool Flying;

        public static bool Flies(CharacterRecord c) => c != null && c.wing != 0;

        public void Apply(CharacterRecord c)
        {
            if (c == null) return;
            SetLevel(c.level);
            Flying = Flies(c);
        }

        public int FlyDir;

        void Fly(int dir, int vertical, bool up)
        {
            int k = (vertical < 0 || up ? PhysicsSpec.DirUp : 0) | (vertical > 0 ? PhysicsSpec.DirDown : 0) | (dir < 0 ? PhysicsSpec.DirLeft : dir > 0 ? PhysicsSpec.DirRight : 0);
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
            X = Math.Max(PhysicsSpec.Width / 2, Math.Min(_width - PhysicsSpec.Width / 2, X));
            ClampTop();
            ClampBottom();
            Set(MoveState.Run);
        }
    }
}
