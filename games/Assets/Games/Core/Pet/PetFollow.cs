using System;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Map;

namespace Games.Core.Pet
{
    public struct PetOwner
    {
        public int X, HalfWidth, FeetY, State, Speed, ReachX, ReachY;
        public bool FacingLeft, Flying, Airborne;
    }

    public sealed class PetFollow
    {
        readonly bool _flies;
        readonly PetRandom _random;
        bool _hovering;
        int _hover;
        int _ownerX, _ownerY;
        bool _placed;
        bool _wasAsleep;
        int _glide;

        public int X, Y, Motion;
        public bool Moving, FacingLeft, Grounded;
        public readonly int Bob;

        public PetFollow(bool flies, PetRandom random)
        {
            _flies = flies;
            _random = random;
            Bob = random.Range(PetSpec.Follow.BobMin, PetSpec.Follow.BobMax);
        }

        public int Distance(bool ownerFlying) => _flies
            ? ownerFlying ? PetSpec.Follow.FlyBehindFlying : PetSpec.Follow.FlyBehind
            : ownerFlying ? PetSpec.Follow.BehindFlying : PetSpec.Follow.Behind;

        public static int StepSpeed(int speed, int distance)
        {
            int s = Math.Max(1, speed);
            if (distance < PetSpec.Follow.CatchUpFrom) return s;
            return Math.Min(s + (distance - PetSpec.Follow.CatchUpFrom) / PetSpec.Follow.CatchUpDivisor, PetSpec.Follow.CatchUpCap * s);
        }

        public static int MotionFor(bool flies, int ownerState, bool flying, bool moved)
        {
            bool ladder = PetSpec.Owner.LadderStates.IndexOf(ownerState) >= 0;
            bool air = PetSpec.Owner.AirStates.IndexOf(ownerState) >= 0;
            if (flies) return ladder || air || flying || moved ? PetSpec.Motion.Move : PetSpec.Motion.Idle;
            if (ladder) return PetSpec.Motion.Hang;
            if (flying) return PetSpec.Motion.Fly;
            if (air) return PetSpec.Motion.Jump;
            return moved ? PetSpec.Motion.Move : PetSpec.Motion.Idle;
        }

        public static bool Calm(bool flies, PetOwner o) =>
            (o.State == PetSpec.Owner.Stand || o.State == PetSpec.Owner.Slash) && (!flies || !o.Airborne);

        public static int OwnerGround(MapLayout map, PetOwner o) => PetGround.Under(map, o.X, o.FeetY - PetSpec.Follow.ProbeUp, o.HalfWidth);

        public void Spawn(PetOwner o, MapLayout map)
        {
            int d = Distance(o.Flying);
            X = o.X + (o.FacingLeft ? d : -d);
            if (_flies)
            {
                Y = o.FeetY - PetSpec.Follow.Hover;
                Grounded = false;
            }
            else
            {
                int g = PetGround.Under(map, X, o.FeetY - PetSpec.Follow.ProbeUp, o.HalfWidth);
                Y = g != PetGround.None ? g : o.FeetY;
                Grounded = g != PetGround.None;
            }
            FacingLeft = o.FacingLeft;
            Moving = false;
            _hovering = false;
            _glide = 0;
            Motion = PetSpec.Motion.Idle;
            _ownerX = o.X;
            _ownerY = o.FeetY;
            _placed = true;
        }

        public void Step(ref PetOwner o, MapLayout map, bool asleep)
        {
            int ownerGround = OwnerGround(map, o);
            o.Airborne = !(o.FeetY >= ownerGround - PetSpec.Follow.OwnerAirGap);
            bool flying = o.Flying && o.Airborne && o.State == PetSpec.Owner.Run;
            if (!_placed || Math.Abs(X - o.X) > o.ReachX || Math.Abs(Y - o.FeetY) > o.ReachY) Spawn(o, map);
            int lastX = _ownerX, lastY = _ownerY;
            _ownerX = o.X;
            _ownerY = o.FeetY;
            bool ladder = !_flies && PetSpec.Owner.LadderStates.IndexOf(o.State) >= 0;
            int targetX = ladder ? o.X : o.X + (o.FacingLeft ? 1 : -1) * Distance(o.Flying);
            int dx = targetX - X;
            if (!Moving && Math.Abs(dx) > PetSpec.Follow.StartGap) Moving = true;
            int ownerDx = o.X - lastX;
            bool towards = !ladder && ownerDx != 0 && Math.Sign(dx) == -Math.Sign(ownerDx);
            int move = 0;
            if (Moving && !towards)
            {
                int step = StepSpeed(o.Speed, Math.Abs(dx));
                if (Math.Abs(dx) > step) move = Math.Sign(dx) * step;
                else
                {
                    Moving = false;
                    move = dx;
                }
            }
            X += move;
            Motion = MotionFor(_flies, o.State, flying, move != 0);
            StepVertical(o, map, move, lastY, o.Flying && o.Airborne && !flying, asleep);
            if (move > 0) FacingLeft = false;
            else if (move < 0) FacingLeft = true;
            else if (o.X != X) FacingLeft = o.X < X;
        }

        void StepVertical(PetOwner o, MapLayout map, int move, int lastOwnerY, bool wingsIdle, bool asleep)
        {
            int probe = Y - Math.Abs(move) - PetSpec.Follow.ProbeDown;
            int fromPet = PetGround.Under(map, X, probe, o.HalfWidth);
            int fromOwner = PetGround.Under(map, X, Math.Min(probe, o.FeetY - PetSpec.Follow.ProbeUp), o.HalfWidth);
            int floor = fromOwner != PetGround.None ? fromOwner : o.FeetY;
            bool air;
            int target;
            if (!_flies && wingsIdle && Motion != PetSpec.Motion.Hang
                && (fromOwner == PetGround.None || fromOwner - o.FeetY > o.ReachY / 2)) Motion = PetSpec.Motion.Fly;
            if (_flies)
            {
                target = asleep ? floor : o.FeetY - PetSpec.Follow.Hover;
                air = false;
            }
            else if (Motion == PetSpec.Motion.Hang)
            {
                target = o.FeetY + PetSpec.Follow.HangBelow;
                air = true;
            }
            else if (Motion == PetSpec.Motion.Jump)
            {
                target = fromPet == PetGround.None ? o.FeetY : Math.Min(o.FeetY, fromPet);
                air = true;
            }
            else if (Motion == PetSpec.Motion.Fly)
            {
                if (!_hovering) _hover = _random.Range(PetSpec.Follow.HoverMin, PetSpec.Follow.HoverMax);
                target = o.FeetY - _hover;
                air = true;
            }
            else
            {
                target = floor;
                air = false;
            }
            _hovering = Motion == PetSpec.Motion.Fly;
            int limit = Math.Max(PetSpec.Follow.ClimbMin, PetSpec.Follow.ClimbPerSpeed * o.Speed);
            limit = Math.Max(limit, Math.Max(Math.Abs(lastOwnerY - o.FeetY), Math.Abs(move)) + PetSpec.Follow.ClimbExtra);
            if (!Glide(target, asleep))
            {
                int dy = target - Y;
                Y = Math.Abs(dy) <= limit ? target : Y + Math.Sign(dy) * limit;
            }
            if (!_flies && !air && Y < target) Motion = PetSpec.Motion.Jump;
            Grounded = _flies ? asleep && Y == floor : !air && Y == floor;
        }

        bool Glide(int target, bool asleep)
        {
            if (_flies && asleep != _wasAsleep)
                _glide = Math.Max(PetSpec.Follow.PerchMin, (Math.Abs(target - Y) + PetSpec.Follow.PerchRound) / PetSpec.Follow.PerchDivisor);
            if (Motion != PetSpec.Motion.Idle) _glide = 0;
            _wasAsleep = asleep;
            if (_glide < PetSpec.Follow.PerchMin) return false;
            int dy = target - Y;
            if (Math.Abs(dy) <= _glide)
            {
                Y = target;
                _glide = 0;
            }
            else Y += Math.Sign(dy) * _glide;
            return true;
        }

        public void Settle(int feetY, bool asleep)
        {
            if (!_flies) return;
            int target = asleep ? feetY : feetY - PetSpec.Follow.Hover;
            if (!Glide(target, asleep)) Y = target;
            Grounded = asleep && Y == feetY;
        }
    }
}
