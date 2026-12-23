using Games.Core.Art;
using Games.Core.Map;

namespace Games.Core.Pet
{
    public static class PetPlacement
    {
        public const int NoGround = PetGround.None;

        public static int SpawnX(float ownerCenterX, bool ownerFacingRight) =>
            (int)System.Math.Floor(ownerCenterX) + (ownerFacingRight ? -PetSpec.SpawnBehind : PetSpec.SpawnBehind);

        public static int GroundBelow(MapLayout layout, int x, int y) => PetGround.Column(layout, x, y);

        public static int Ground(MapLayout layout, int x, int y, int halfWidth) => PetGround.Under(layout, x, y, halfWidth);

        public static (int x, int y) Spawn(MapLayout layout, float ownerCenterX, float ownerFeetY, bool ownerFacingRight)
        {
            int x = SpawnX(ownerCenterX, ownerFacingRight);
            int ground = Ground(layout, x, (int)ownerFeetY - PetSpec.GroundProbeUp, (int)(PhysicsSpec.Width / 2));
            return (x, ground == NoGround ? (int)ownerFeetY : ground);
        }
    }
}
