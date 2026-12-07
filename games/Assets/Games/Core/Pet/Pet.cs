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
        PetOwner _owner;

        public readonly PetSheet Sheet;
        public readonly PetFollow Follow;
        public readonly PetAnimator Animator;
        public readonly PetAct Act;

        /// <summary>
        /// Remake-only play around a still owner (docs/app/character-sprites.md#thú-cưng-làm-lại-thêm). Off by default so a bare
        /// <see cref="Pet"/> ticks exactly like 1.1.2; the map view turns it on.
        /// </summary>
        public bool Playful;

        public Pet(PetSheet sheet, long ownerId)
        {
            Sheet = sheet;
            Animator = new PetAnimator(sheet, PetRandom.Mix(ownerId, sheet.Id), unchecked((int)ownerId), PetRandom.Mix(ownerId ^ PetSpec.Cue.Salt, sheet.Id));
            Follow = new PetFollow(sheet.Flies, PetRandom.Mix(~ownerId, sheet.Id));
            Act = new PetAct(sheet);
        }

        public long Ticks => _tick;
        public bool InFront => Act.InFront;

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
                Act.Stop(this);
                Follow.Spawn(owner, map);
                _smoothing.Reset();
            }
            _owner = owner;
            if (Act.Step(this, owner, map)) return;
            Follow.Step(ref owner, map, Animator.Resting);
            Animator.Tick(Follow.Motion, PetFollow.Calm(Sheet.Flies, owner), Follow.Grounded);
            if (Playful) Act.Watch(this, owner, map);
        }

        /// <summary>Remake-only event emote (<see cref="PetSpec.Cue"/>); true when one started.</summary>
        public bool Cue(string cue) => Act.Kind == PetActKind.None && Animator.Cue(cue);

        /// <summary>Remake-only: the owner slashed at (<paramref name="x"/>, <paramref name="y"/>) on the map; the pet dashes there.</summary>
        public bool Lunge(int x, int y) => _hasMap && _map != null && Act.Lunge(this, _owner, _map, _tick, x, y);

        /// <summary>Remake-only: the owner slashed with no known target; the pet dashes ahead of the owner.</summary>
        public bool LungeAhead() =>
            Lunge(_owner.X + (_owner.FacingLeft ? -PetSpec.Lunge.Reach : PetSpec.Lunge.Reach), _owner.FeetY - PetSpec.Follow.Hover);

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
