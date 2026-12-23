using System;
using Games.Core.Art;
using Games.Core.Battle.Presentation;

namespace Games.Core.Pet
{
    public enum BattlePetStrike
    {
        None = 0,
        // Owner's normal hit queued (a rage/slash hit waits BattleFighterSpec.Delay ticks before the dash).
        Armed = 1,
        Out = 2,
        Hit = 3,
        Back = 4,
    }

    // docs/app/battle-fighters.md#thú-cưng-trong-trận-commhzsqc; Strike/OwnerState = docs/app/character-sprites.md#thú-cưng-làm-lại-thêm
    public sealed class BattlePet
    {
        public readonly Pet Pet;
        public readonly bool FacingLeft, Wings;
        public int OwnerX { get; private set; }
        public int OwnerY { get; private set; }
        public bool Placed { get; private set; }

        int _homeX, _homeY, _hopX, _ticks, _loops, _held;
        bool _hasAttack, _struck;
        // An event that came while the pet was in its strike (e.g. the win after a killing blow): played once it is home.
        string? _pending;

        public BattlePet(Pet pet, int side, bool wings)
        {
            Pet = pet;
            FacingLeft = side == 1;
            Wings = wings;
        }

        /// <summary>Remake-only hop with the owner's normal hit.</summary>
        public BattlePetStrike Strike { get; private set; }

        public static int OwnerPoint(int homeX, int width) => homeX + width / 2;

        public void Place(int ownerX, int feetY)
        {
            OwnerX = ownerX;
            OwnerY = feetY;
            Placed = true;
            Strike = BattlePetStrike.None;
            _pending = null;
            Pet.Animator.Release();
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

        /// <summary>
        /// Remake-only: the owner starts a normal hit that is not a miss (call before <see cref="FighterMotion.Attack"/>, whose
        /// dash raises <see cref="FighterMotion.StateSet"/> at once). The pet hops toward the enemy with the owner's dash, plays
        /// <c>attack</c> from the owner's swing (the hit lands on swing tick <c>length − ImpactFromEnd</c>), then hops back.
        /// </summary>
        public bool StrikeWith()
        {
            if (!Placed || Strike != BattlePetStrike.None || !Pet.Animator.MayStrike()) return false;
            Strike = BattlePetStrike.Armed;
            _ticks = 0;
            _held = 0;
            _struck = false;
            _hasAttack = Pet.Sheet.AttackIndex >= 0;
            _loops = Pet.Animator.StrikeLoops();
            return true;
        }

        /// <summary>Owner fighter state (<see cref="FighterMotion.StateSet"/>): drives the strike and the hit/dead emotes.</summary>
        public void OwnerState(int state)
        {
            switch (state)
            {
                case BattleFighterSpec.Lunge when Strike == BattlePetStrike.Armed:
                    Begin(BattlePetStrike.Out);
                    break;
                case BattleFighterSpec.Swing when Strike == BattlePetStrike.Armed || Strike == BattlePetStrike.Out:
                    if (Strike == BattlePetStrike.Armed) Begin(BattlePetStrike.Out);
                    Strike = BattlePetStrike.Hit;
                    break;
                case BattleFighterSpec.Hurt:
                case BattleFighterSpec.Hurt2:
                    Cancel();
                    Cue(PetSpec.Cue.Hit);
                    break;
                case BattleFighterSpec.Down:
                    Cancel();
                    Cue(PetSpec.Cue.Dead);
                    break;
                case BattleFighterSpec.Dodge:
                    Cancel();
                    break;
            }
        }

        /// <summary>Remake-only event emote; one that comes mid-strike waits until the pet has hopped home.</summary>
        public bool Cue(string cue)
        {
            if (Strike == BattlePetStrike.Out || Strike == BattlePetStrike.Hit || Strike == BattlePetStrike.Back)
            {
                _pending = cue;
                return false;
            }
            return Pet.Cue(cue);
        }

        void Begin(BattlePetStrike phase)
        {
            Strike = phase;
            _ticks = 0;
            _homeX = Pet.Follow.X;
            _homeY = Pet.Follow.Y;
            _hopX = FacingLeft ? -PetSpec.Strike.Hop : PetSpec.Strike.Hop;
        }

        // Only an armed strike that has not left home is dropped; one in the air finishes its hop.
        void Cancel()
        {
            if (Strike == BattlePetStrike.Armed) Strike = BattlePetStrike.None;
        }

        public void Step()
        {
            if (!Placed) return;
            if (Strike == BattlePetStrike.Armed && ++_ticks > PetSpec.Strike.ArmTicks) Strike = BattlePetStrike.None;
            if (Strike == BattlePetStrike.None || Strike == BattlePetStrike.Armed)
            {
                Pet.Follow.Settle(OwnerY, Pet.Animator.Resting);
                Pet.Animator.Tick(PetSpec.Motion.Idle, true, Pet.Follow.Grounded);
                return;
            }
            PetSheet sheet = Pet.Sheet;
            int jump = sheet.Flies || sheet.JumpIndex < 0 ? sheet.MoveIndex : sheet.JumpIndex;
            if (Strike == BattlePetStrike.Back)
            {
                _ticks++;
                Hop(PetSpec.Strike.HopTicks - _ticks);
                Pet.Animator.Act(jump);
                if (_ticks < PetSpec.Strike.HopTicks) return;
                Strike = BattlePetStrike.None;
                Pet.Follow.X = _homeX;
                Pet.Follow.Y = _homeY;
                Pet.Animator.Release();
                if (_pending != null) Pet.Cue(_pending);
                _pending = null;
                return;
            }
            if (_ticks < PetSpec.Strike.HopTicks) Hop(++_ticks);
            if (Strike == BattlePetStrike.Out)
            {
                Pet.Animator.Act(jump);
                return;
            }
            if (_hasAttack)
            {
                if (Pet.Animator.Act(sheet.AttackIndex) && --_loops <= 0) _struck = true;
            }
            else
            {
                Pet.Animator.Act(jump);
                if (++_held >= PetSpec.Strike.FallbackTicks) _struck = true;
            }
            if (!_struck || _ticks < PetSpec.Strike.HopTicks) return;
            Strike = BattlePetStrike.Back;
            _ticks = 0;
        }

        // Position <paramref name="step"/> ticks into the hop: straight along x, a parabola up of HopHeight.
        void Hop(int step)
        {
            int n = PetSpec.Strike.HopTicks;
            step = Math.Max(0, Math.Min(n, step));
            PetFollow f = Pet.Follow;
            f.X = _homeX + _hopX * step / n;
            f.Y = _homeY - 4 * PetSpec.Strike.HopHeight * step * (n - step) / (n * n);
            f.FacingLeft = FacingLeft;
        }
    }
}
