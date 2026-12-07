using System;
using Games.Core.Art;
using Games.Core.Map;

namespace Games.Core.Pet
{
    public enum PetActKind
    {
        None = 0,
        Play = 1,
        Lunge = 2,
    }

    /// <summary>
    /// Remake-only map actions (docs/app/character-sprites.md#thú-cưng-làm-lại-thêm), not in 1.1.2: playing around an owner
    /// who stands still, and lunging when the owner slashes. While one runs it owns the pet's position and frames; the
    /// native follow/animator tick is skipped, and resumes the tick the action ends or the owner moves.
    /// </summary>
    public sealed class PetAct
    {
        readonly PetSheet _sheet;
        PetRandom _play;
        int _stillX = int.MinValue, _stillY = int.MinValue, _still, _playAt = -1;
        long _lastLunge = long.MinValue / 2;

        int _phase, _ticks, _loops;
        int _ownerX, _ownerY;
        int _ground, _home, _far, _jumpPass = -1;
        int _fromX, _fromY, _toX, _toY;
        int _centreX, _baseY, _radius, _rise, _dir, _loopTicks;
        double _angle0;
        bool _strike;

        public PetAct(PetSheet sheet)
        {
            _sheet = sheet;
            _play = Seed(0, 0);
        }

        public PetActKind Kind { get; private set; }
        public int Phase => _phase;

        /// <summary>Flying loop on its near half: draw in front of the owner.</summary>
        public bool InFront { get; private set; }

        /// <summary>Ticks the owner has stood still at the current spot, and the tick count a play starts at.</summary>
        public int StillTicks => _still;
        public int PlayAt => _playAt;

        // The play stream is seeded by the spot the owner rests at and the pet id only: the owner's own client seeds its
        // pet with owner id 0 (the server never tells a player its id), so the id cannot be part of a seed every viewer shares.
        PetRandom Seed(int x, int y) => PetRandom.Mix(unchecked(((long)x << 32) ^ (uint)y ^ PetSpec.Play.Salt), _sheet.Id);

        int MoveState => _sheet.MoveIndex;
        int JumpState => _sheet.JumpIndex >= 0 ? _sheet.JumpIndex : _sheet.MoveIndex;
        int LungeState => _sheet.Flies ? MoveState : JumpState;

        public void Stop(Pet pet)
        {
            if (Kind == PetActKind.None) return;
            Kind = PetActKind.None;
            InFront = false;
            pet.Follow.Moving = false;
            pet.Animator.Release();
        }

        /// <summary>One tick of the running action. False when none runs (or it just ended because the owner moved): the
        /// caller then runs the native tick.</summary>
        public bool Step(Pet pet, PetOwner owner, MapLayout map)
        {
            if (Kind == PetActKind.None) return false;
            bool calm = owner.State == PetSpec.Owner.Stand || (Kind == PetActKind.Lunge && owner.State == PetSpec.Owner.Slash);
            if (!calm || owner.X != _ownerX || owner.FeetY != _ownerY)
            {
                Stop(pet);
                return false;
            }
            bool going = Kind == PetActKind.Lunge ? StepLunge(pet, owner, map) : _sheet.Flies ? StepLoop(pet) : StepRun(pet, owner, map);
            if (going) return true;
            bool played = Kind == PetActKind.Play;
            Stop(pet);
            if (played && _playAt >= 0) _playAt = _still + _play.Range(PetSpec.Play.GapMin, PetSpec.Play.GapMax);
            return true;
        }

        /// <summary>After a native tick: counts how long the owner stands still and starts a play when due.</summary>
        public void Watch(Pet pet, PetOwner owner, MapLayout map)
        {
            bool still = owner.State == PetSpec.Owner.Stand && !owner.Airborne && owner.X == _stillX && owner.FeetY == _stillY;
            if (!still)
            {
                _stillX = owner.X;
                _stillY = owner.FeetY;
                _still = 0;
                _playAt = -1;
                return;
            }
            if (_playAt < 0)
            {
                _play = Seed(owner.X, owner.FeetY);
                _playAt = PetSpec.Play.After + _play.Range(0, PetSpec.Play.AfterJitter);
            }
            if (++_still < _playAt || Kind != PetActKind.None) return;
            if (pet.Animator.Mode != PetSpec.Mode.Base || pet.Follow.Moving || pet.Follow.Motion != PetSpec.Motion.Idle) return;
            if (!_sheet.Flies && !pet.Follow.Grounded) return;
            StartPlay(pet, owner, map);
        }

        void Begin(PetActKind kind, PetOwner owner)
        {
            Kind = kind;
            _phase = 0;
            _ticks = 0;
            _ownerX = owner.X;
            _ownerY = owner.FeetY;
        }

        int Behind(Pet pet, PetOwner owner)
        {
            int side = Math.Sign(pet.X - owner.X);
            return side != 0 ? side : owner.FacingLeft ? 1 : -1;
        }

        void StartPlay(Pet pet, PetOwner owner, MapLayout map)
        {
            Begin(PetActKind.Play, owner);
            int side = Behind(pet, owner);
            if (_sheet.Flies)
            {
                _centreX = owner.X;
                _baseY = pet.Y;
                _radius = Math.Max(PetSpec.Play.RadiusMin, Math.Min(PetSpec.Play.RadiusMax, Math.Abs(pet.X - owner.X)));
                _rise = _play.Range(PetSpec.Play.RiseMin, PetSpec.Play.RiseMax);
                _dir = _play.Below(2) == 0 ? 1 : -1;
                _loopTicks = _play.Range(PetSpec.Play.LoopTicksMin, PetSpec.Play.LoopTicksMax);
                _angle0 = side > 0 ? 0 : Math.PI;
                return;
            }
            _home = pet.X;
            _far = owner.X - side * _play.Range(PetSpec.Play.RunMin, PetSpec.Play.RunMax);
            _ground = pet.Y;
            _jumpPass = _play.Unit() < PetSpec.Play.JumpChance ? _play.Below(2) * 2 : -1;
        }

        int GroundAt(PetOwner owner, MapLayout map, int x) => PetGround.Under(map, x, owner.FeetY - PetSpec.Follow.ProbeUp, owner.HalfWidth);

        bool Blocked(int ground) => ground == PetGround.None || Math.Abs(ground - _ground) > PetSpec.Play.StepLimit;

        static void Place(Pet pet, int x, int y, int motion, bool grounded)
        {
            PetFollow f = pet.Follow;
            if (x != f.X) f.FacingLeft = x < f.X;
            f.X = x;
            f.Y = y;
            f.Motion = motion;
            f.Grounded = grounded;
            f.Moving = false;
        }

        // Walking pet: run past the owner, turn, run back; maybe one jump over the owner on the way out (pass 0) or back (2).
        bool StepRun(Pet pet, PetOwner owner, MapLayout map)
        {
            if (_phase == 1)
            {
                pet.Animator.Act(_sheet.BaseIndex);
                pet.Follow.FacingLeft = _home < pet.X;
                if (++_ticks >= PetSpec.Play.TurnTicks) _phase = 2;
                return true;
            }
            if (_phase >= 3) return false;
            int target = _phase == 0 ? _far : _home;
            int dx = target - pet.X;
            int nx = pet.X + Math.Sign(dx) * Math.Min(PetSpec.Play.RunSpeed, Math.Abs(dx));
            int ground = GroundAt(owner, map, nx);
            if (dx == 0 || Blocked(ground))
            {
                NextLeg();
                pet.Animator.Act(_sheet.BaseIndex);
                return _phase < 3;
            }
            int off = nx - owner.X;
            bool arc = _phase == _jumpPass && Math.Abs(off) < PetSpec.Play.JumpHalf;
            int lift = arc ? PetSpec.Play.JumpHeight * (PetSpec.Play.JumpHalf * PetSpec.Play.JumpHalf - off * off) / (PetSpec.Play.JumpHalf * PetSpec.Play.JumpHalf) : 0;
            Place(pet, nx, ground - lift, arc ? PetSpec.Motion.Jump : PetSpec.Motion.Move, !arc);
            pet.Animator.Act(arc ? JumpState : MoveState);
            if (nx == target) NextLeg();
            return true;
        }

        void NextLeg()
        {
            _phase++;
            _ticks = 0;
        }

        // Flying pet: one ellipse around the owner; the upper half is the far side (behind the owner), the lower the near side.
        bool StepLoop(Pet pet)
        {
            if (_ticks >= _loopTicks) return false;
            _ticks++;
            double angle = _angle0 + _dir * 2 * Math.PI * _ticks / _loopTicks;
            double sin = Math.Sin(angle);
            int x = _centreX + (int)Math.Round(_radius * Math.Cos(angle));
            int y = _baseY - (int)Math.Round(_rise * sin);
            InFront = _ticks < _loopTicks && sin < 0;
            Place(pet, x, y, PetSpec.Motion.Move, false);
            pet.Animator.Act(MoveState);
            return true;
        }

        /// <summary>
        /// Owner slashed: dash toward (<paramref name="targetX"/>, <paramref name="targetY"/>), at most
        /// <see cref="PetSpec.Lunge.Max"/> units, then play <c>attack</c> (or the fallback frame). False when cooling down or the
        /// attack state's chance/cooldown says no.
        /// </summary>
        public bool Lunge(Pet pet, PetOwner owner, MapLayout map, long tick, int targetX, int targetY)
        {
            if (tick - _lastLunge < PetSpec.Lunge.Cooldown || !pet.Animator.MayStrike()) return false;
            _lastLunge = tick;
            if (Kind != PetActKind.None) Stop(pet);
            Begin(PetActKind.Lunge, owner);
            _strike = _sheet.AttackIndex >= 0;
            _loops = pet.Animator.StrikeLoops();
            int dx = targetX - pet.X;
            if (Math.Abs(dx) > PetSpec.Lunge.Max) dx = Math.Sign(dx) * PetSpec.Lunge.Max;
            _fromX = pet.X;
            _fromY = pet.Y;
            _toX = pet.X + dx;
            _toY = Math.Max(owner.FeetY - PetSpec.Lunge.AirAbove, Math.Min(owner.FeetY - PetSpec.Lunge.AirBelow, targetY));
            _ground = GroundAt(owner, map, owner.X);
            if (_ground == PetGround.None) _ground = owner.FeetY;
            if (dx != 0) pet.Follow.FacingLeft = dx < 0;
            return true;
        }

        bool StepLunge(Pet pet, PetOwner owner, MapLayout map)
        {
            if (_phase == 0 && !Dash(pet, owner, map)) _phase = 1;
            if (_phase == 0) return true;
            if (_strike) return !(pet.Animator.Act(_sheet.AttackIndex) && --_loops <= 0);
            pet.Animator.Act(LungeState);
            return ++_ticks < PetSpec.Lunge.FallbackTicks;
        }

        // False when the dash cannot go on (arrived, or a hole/step in the way for a walking pet): the strike starts that tick.
        bool Dash(Pet pet, PetOwner owner, MapLayout map)
        {
            int dx = _toX - pet.X;
            if (dx == 0) return false;
            int nx = pet.X + Math.Sign(dx) * Math.Min(PetSpec.Lunge.Speed, Math.Abs(dx));
            int span = Math.Abs(_toX - _fromX), done = Math.Abs(nx - _fromX);
            if (_sheet.Flies) Place(pet, nx, _fromY + (_toY - _fromY) * done / span, PetSpec.Motion.Move, false);
            else
            {
                int ground = GroundAt(owner, map, nx);
                if (Blocked(ground)) return false;
                int lift = _strike ? 0 : 4 * PetSpec.Lunge.HopHeight * done * (span - done) / (span * span);
                Place(pet, nx, ground - lift, lift > 0 ? PetSpec.Motion.Jump : PetSpec.Motion.Move, lift == 0);
            }
            pet.Animator.Act(_strike ? MoveState : LungeState);
            return true;
        }
    }
}
