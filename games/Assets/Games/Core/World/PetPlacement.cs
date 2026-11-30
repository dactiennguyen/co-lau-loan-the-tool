using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    public static class PetPlacement
    {
        public const int NoGround = int.MaxValue;

        public static int SpawnX(float ownerCenterX, bool ownerFacingRight) =>
            (int)Math.Floor(ownerCenterX) + (ownerFacingRight ? -PetSpec.SpawnBehind : PetSpec.SpawnBehind);

        public static int GroundBelow(MapLayout layout, int x, int y)
        {
            if (layout == null) return NoGround;
            int tile = (int)MapSpec.ClientTile;
            int col = (int)Math.Floor(x / (double)tile);
            if (col < 0 || col >= layout.cols) return NoGround;
            for (int row = Math.Max(0, (int)Math.Floor(y / (double)tile)); row < layout.rows; row++)
                if ((layout.Type(row, col) & PetSpec.StandBit) != 0) return row * tile;
            return NoGround;
        }

        public static int Ground(MapLayout layout, int x, int y, int halfWidth) =>
            Math.Min(GroundBelow(layout, x - halfWidth, y), GroundBelow(layout, x + halfWidth, y));

        public static (int x, int y) Spawn(MapLayout layout, float ownerCenterX, float ownerFeetY, bool ownerFacingRight)
        {
            int x = SpawnX(ownerCenterX, ownerFacingRight);
            int ground = Ground(layout, x, (int)ownerFeetY - PetSpec.GroundProbeUp, (int)(PhysicsSpec.Width / 2));
            return (x, ground == NoGround ? (int)ownerFeetY : ground);
        }
    }
}
