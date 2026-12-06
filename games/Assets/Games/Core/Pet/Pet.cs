using Games.Core.Art;
using Games.Core.Map;

namespace Games.Core.Pet
{
    public sealed class Pet
    {
        readonly PetSmoothing _smoothing = new PetSmoothing();
        MapLayout? _map;
        bool _hasMap;
        long _tick;

        public readonly PetSheet Sheet;
        public readonly PetFollow Follow;
        public readonly PetAnimator Animator;

        public Pet(PetSheet sheet, long ownerId)
        {
            Sheet = sheet;
            Animator = new PetAnimator(sheet, PetRandom.Mix(ownerId, sheet.Id), unchecked((int)ownerId));
            Follow = new PetFollow(sheet.Flies, PetRandom.Mix(~ownerId, sheet.Id));
        }

        public int X => Follow.X;
        public int Y => Follow.Y;
        public bool Mirrored => Follow.FacingLeft;
        public int Frame => Animator.Frame;
        public int DrawX(float alpha) => _smoothing.X(Follow.X, alpha, _tick);
        public int DrawY(float alpha) => _smoothing.Y(Follow.Y, alpha, _tick) - DrawLift;

        public int DrawLift => (!Sheet.Flies && Follow.Motion == PetSpec.Motion.Fly && (Animator.Step & 1) != 0 ? Follow.Bob : 0) + FrameLift;

        public int FrameLift => Sheet.Lifts ? (int)System.Math.Round(Sheet.Frames[Animator.Frame].Lift * PetSpec.UnitsPerPetPixel) : 0;

        public void Tick(PetOwner owner, MapLayout map)
        {
            _smoothing.Record(Follow.X, Follow.Y, ++_tick);
            if (!_hasMap || map != _map)
            {
                _map = map;
                _hasMap = true;
                Follow.Spawn(owner, map);
                _smoothing.Reset();
            }
            Follow.Step(ref owner, map, Animator.Resting);
            Animator.Tick(Follow.Motion, PetFollow.Calm(Sheet.Flies, owner), Follow.Grounded);
        }

        public static PetOwner Owner(float feetX, float feetY, int state, bool facingRight, bool wings, int stageHeight, int stageWidth) => new PetOwner
        {
            X = (int)System.Math.Round(feetX - PhysicsSpec.Width / 2) + (int)PhysicsSpec.Width / 2,
            HalfWidth = (int)PhysicsSpec.Width / 2,
            FeetY = (int)System.Math.Round(feetY),
            State = state,
            FacingLeft = !facingRight,
            Flying = wings,
            Speed = PetSpec.Owner.Speed,
            ReachX = stageHeight,
            ReachY = stageWidth,
        };
    }
}
