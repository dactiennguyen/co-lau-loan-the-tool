using Games.Core.Art;

namespace Games.Core.Pet
{
    // docs/app/battle-fighters.md#thú-cưng-trong-trận-commhzsqc
    public sealed class BattlePet
    {
        public readonly Pet Pet;
        public readonly bool FacingLeft, Wings;
        public int OwnerX { get; private set; }
        public int OwnerY { get; private set; }
        public bool Placed { get; private set; }

        public BattlePet(Pet pet, int side, bool wings)
        {
            Pet = pet;
            FacingLeft = side == 1;
            Wings = wings;
        }

        public static int OwnerPoint(int homeX, int width) => homeX + width / 2;

        public void Place(int ownerX, int feetY)
        {
            OwnerX = ownerX;
            OwnerY = feetY;
            Placed = true;
            PetFollow f = Pet.Follow;
            int d = f.Distance(Wings);
            bool flies = Pet.Sheet.Flies;
            f.X = ownerX + (FacingLeft ? d : -d);
            f.Y = flies ? feetY - PetSpec.Follow.Hover : feetY;
            f.FacingLeft = FacingLeft;
            f.Grounded = !flies;
            f.Moving = false;
            f.Motion = PetSpec.Motion.Idle;
        }

        public void Step()
        {
            if (!Placed) return;
            Pet.Follow.Settle(OwnerY, Pet.Animator.Resting);
            Pet.Animator.Tick(PetSpec.Motion.Idle, true, Pet.Follow.Grounded);
        }
    }
}
